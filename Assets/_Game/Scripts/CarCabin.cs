using UnityEngine;

namespace ZombieSurvivor
{
    // Only visual children move. The hull, ground contact and usable trunk remain on the parent.
    internal sealed class CarCabin : MonoBehaviour
    {
        private MeshFilter shell;
        private Mesh pristine, dented, doorMesh, cracks;
        private bool seated;
        private Vector3[] original, deformed;
        private Transform door, otherDoor, fracture;
        private float frontWear, rearWear;
        private readonly Transform[] people = new Transform[2];
        private readonly TravelerArms[] arms = new TravelerArms[2];
        private readonly Material[] faces = new Material[2];
        private readonly Vector3[] approach = new Vector3[2];
        private Light headlamp, stop, rightStop;
        private const float SeatedScale = .84f;
        private static readonly Vector3 DriverSeat = new(-.35f,1.012f,-.12f);
        internal static readonly Vector3 Hub = new(-.35f,1.018f,.24f);
        internal const float RimRadius = .015f;
        private static readonly Vector3 WheelAxis = new Vector3(0,-.06f,.14f).normalized;
        internal static Vector3 Rim(float degrees) =>
            Hub + Quaternion.AngleAxis(degrees,WheelAxis) * (Vector3.right*.152f);
        private Mesh steeringMesh;
        private Transform spokes;

        // Project hand vertices in the seated frame onto the outside of the tubular rim.
        internal static Vector3 FitGrip(Vector3 hand)
        {
            var p = DriverSeat + hand * SeatedScale - Hub;
            var radial = Vector3.ProjectOnPlane(p, WheelAxis);
            var away = p - radial.normalized * .152f;
            const float clearance = RimRadius + .0014f;
            if (away.sqrMagnitude >= clearance * clearance) return hand;
            var normal = away.sqrMagnitude < .0000001f ? -WheelAxis : away.normalized;
            return hand + (normal * clearance - away) / SeatedScale;
        }
        private bool passenger;
        private float transition;
        private Vector3 exit;
        internal bool InUse { get; private set; }
        internal void Prepare(bool electric)
        {
            shell=GetComponent<MeshFilter>();
            pristine=shell.sharedMesh;
            var mat=GetComponent<MeshRenderer>().sharedMaterial;
            Transform Part(string name,Mesh mesh)
            {
                var part=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
                part.transform.SetParent(transform,false);
                part.GetComponent<MeshFilter>().sharedMesh=mesh;
                part.GetComponent<MeshRenderer>().sharedMaterial=mat;
                return part.transform;
            }
            door=Part("Driver door",doorMesh=ArenaModels.DriverDoor(electric));
            door.localPosition=new Vector3(-.925f,.69f,.65f);
            otherDoor = Part("Passenger door", doorMesh);
            otherDoor.localPosition = new Vector3(.925f,.69f,.65f);
            otherDoor.localScale = new Vector3(-1,1,1);
            spokes = Part("Steering spokes",steeringMesh = ArenaModels.SteeringSpokes());
            spokes.localPosition = Hub;
            fracture=Part("Cracked windshield",cracks=ArenaModels.Cracks());
            fracture.localPosition=new Vector3(.26f,1.1f,electric ? 1.073f : .937f);
            fracture.gameObject.SetActive(false);
        }

        internal void SetFinish(MaterialPropertyBlock props)
        {
            door.GetComponent<Renderer>().SetPropertyBlock(props);
            otherDoor.GetComponent<Renderer>().SetPropertyBlock(props);
        }

        private Light Lamp(string label,Vector3 at,Color color,bool beam)
        {
            var l=new GameObject(label,typeof(Light)).GetComponent<Light>();
            l.transform.SetParent(transform,false);
            l.transform.localPosition=at;
            l.type=beam ? LightType.Spot : LightType.Point;
            l.transform.localRotation=Quaternion.Euler(8,0,0);
            l.range=beam ? 12f : 2.1f;
            l.spotAngle=68;
            l.intensity=beam ? 5f : .54f;
            l.color=color;
            l.shadows=LightShadows.None;
            l.enabled=false;
            return l;
        }

        internal void Enter(PlayerController player,bool withWorker,Vector3 worker)
        {
            InUse=true;
            seated=false;
            passenger=withWorker;
            transition=0;
            var material=player.BodyVisual.GetComponent<MeshRenderer>().sharedMaterial;
            if (!headlamp)
            {
                headlamp=Lamp("Headlights",new Vector3(0,.68f,2.03f),new Color(1,.91f,.76f),true);
                stop=Lamp("Left brake",new Vector3(-.63f,.59f,-2.05f),Color.red,false);
                rightStop=Lamp("Right brake",new Vector3(.63f,.59f,-2.05f),Color.red,false);
            }
            headlamp.enabled=true;
            for(int i=0;i<2;i++)
            {
                if(i==1 && !passenger)
                {
                    if(people[i]) people[i].gameObject.SetActive(false);
                    break;
                }
                if(!people[i])
                {
                    var obj=new GameObject(i==0 ? "Driver" : "Volunteer",typeof(MeshFilter),typeof(MeshRenderer));
                    people[i]=obj.transform;
                    people[i].SetParent(transform,false);
                    obj.GetComponent<MeshRenderer>().sharedMaterial=material;
                    arms[i]=new TravelerArms(people[i],material,i==1,driving:i==0);
                    var face=ArenaModels.AddTravelerFace(people[i],material,
                        i==0 ? ArenaModels.TravelerFaceNormal : ArenaModels.DockWorker.Face,"Face");
                    face.transform.localPosition = TravelerRig.SeatOffset;
                    faces[i]=face.sharedMaterial;
                }
                var t=people[i];
                t.gameObject.SetActive(true);
                t.GetComponent<MeshFilter>().sharedMesh=i==0 ? ArenaModels.Outfit(player.Wardrobe,false).SitPose(1) : ArenaModels.DockWorker.Seated;
                if(i==0) arms[i].SetSleepwear((player.Wardrobe & Clothing.Jacket)==0);
                if (i == 0) Steer(0);
                else arms[i].Pose(new Vector3(.135f,-.278f,.256f),new Vector3(-.135f,-.278f,.256f),
                    0,true,torsoOffset:TravelerRig.SeatOffset);
                approach[i]=transform.InverseTransformPoint(i==0 ? player.transform.position : worker);
                approach[i].x=i==0 ? -1.32f : 1.32f;
                approach[i].z=Mathf.Clamp(approach[i].z,-.25f,.27f);
                t.localPosition=approach[i];
            }
        }

        internal void Steer(float angle)
        {
            if (!InUse || arms[0] == null) return;
            float turn = -angle * 1.8f;
            spokes.localRotation = Quaternion.AngleAxis(turn,WheelAxis);
            Vector3 Wrist(float a) => (Rim(a) - DriverSeat) / SeatedScale
                - Vector3.forward*.047f + (Rim(a)-Hub).normalized*.012f;
            arms[0].Pose(Wrist(turn), Wrist(turn+180f), 0, true,
                torsoOffset: TravelerRig.SeatOffset, grasp: Vector2.one);
        }

        internal void Brake(bool on)
        {
            if(stop) stop.enabled=rightStop.enabled=InUse && on;
        }

        internal void Leave(Vector3 point)
        {
            exit=transform.InverseTransformPoint(point);
            InUse=false;
            transition=.36f;
            if(headlamp) headlamp.enabled=stop.enabled=rightStop.enabled=false;
            foreach(var person in people) if(person) person.gameObject.SetActive(false);
        }

        internal void ResetCabin()
        {
            Leave(transform.position);
            transition=0;
            frontWear = rearWear = 0f;
            spokes.localRotation = Quaternion.identity;
            door.localRotation = otherDoor.localRotation = Quaternion.identity;
        }

        private void LateUpdate()
        {
            if(Time.deltaTime<=0 || (!InUse && transition<=0)) return;
            transition=InUse ? Mathf.Min(.36f,transition+Time.deltaTime) : Mathf.Max(0,transition-Time.deltaTime);
            float t=transition/.36f;
            // Leave the door open while the hips cross the sill, then ease it shut.
            float open = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .27f, t))
                * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.70f, 1, t));
            door.localRotation = Quaternion.Euler(0, !InUse && exit.x > 0 ? 0 : open*58f, 0);
            otherDoor.localRotation = Quaternion.Euler(0, passenger || (!InUse && exit.x>0) ? -open*58f : 0, 0);
            if(!InUse || seated) return;
            seated=t>=1;
            for(int i=0;i<(passenger?2:1);i++)
            {
                var seat = i==0 ? DriverSeat : DriverSeat + Vector3.right*.70f;
                float s = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.21f,.87f,t));
                var path = Vector3.Lerp(approach[i],seat,s);
                path.y += .072f * Mathf.Sin(Mathf.PI * s);
                path.z -= .16f * open;
                people[i].localPosition = path;
                people[i].localRotation=Quaternion.Euler(16f*open,(i==0?70f:-70f)*(1-s),0);
                people[i].localScale=Vector3.one*Mathf.Lerp(.95f,SeatedScale,s);
            }
        }

        internal void Damage(float wear,int end)
        {
            // Repairs relax both dents. A second impact cannot move the first dent to the opposite end.
            frontWear = Mathf.Min(frontWear, wear);
            rearWear = Mathf.Min(rearWear, wear);
            if (end > 0) frontWear = wear;
            else if (end < 0) rearWear = wear;
            fracture.gameObject.SetActive(frontWear>.36f);
            if (wear<=0) { shell.sharedMesh=pristine; return; }
            if(!dented)
            {
                dented=Instantiate(pristine);
                original=pristine.vertices;
                deformed=new Vector3[original.Length];
            }
            for(int i=0;i<original.Length;i++)
            {
                var p=original[i];
                end = p.z >= 0 ? 1 : -1;
                float crush = (end > 0 ? frontWear : rearWear) * Mathf.InverseLerp(1.2f,1.94f,Mathf.Abs(p.z));
                deformed[i]=p+new Vector3(.031f*Mathf.Cos(19*p.y),.082f*Mathf.Sin(p.x*9f),-.27f*end)*crush;
            }
            dented.vertices=deformed;
            dented.RecalculateNormals();
            dented.RecalculateBounds();
            shell.sharedMesh=dented;
        }

        private void OnDestroy()
        {
            foreach(var mat in faces) if(mat) Destroy(mat);
            foreach(var arm in arms) arm?.Dispose();
            if(dented) Destroy(dented);
            if(cracks) Destroy(cracks);
            if(doorMesh) Destroy(doorMesh);
            if(steeringMesh) Destroy(steeringMesh);
        }
    }

    internal static partial class ArenaModels
    {
        internal static Mesh SteeringSpokes()
        {
            var m = new ModelBuilder();
            for (int i=0;i<3;i++)
                m.Pipe(Vector3.zero,CarCabin.Rim(i==2 ? -90f : i*180f)-CarCabin.Hub,.012f,Paint.Steel);
            return m.Build("Steering spokes");
        }

        internal static Mesh DriverDoor(bool electric)
        {
            var m=new ModelBuilder();
            m.RoundedBox(0,0,-.41f,.058f,.41f,.86f,electric ? Paint.Cyan : Paint.Amber,.019f);
            m.RoundedBox(-.039f,.073f,-.65f,.045f,.049f,.19f,Paint.Silver,.012f);
            m.Pipe(new Vector3(.043f,.18f,-.78f),new Vector3(.135f,.72f,-.78f),.024f,Paint.Boots);
            return m.Build("Driver door");
        }

        internal static Mesh Cracks()
        {
            var m=new ModelBuilder();
            for(int i=0;i<7;i++)
            {
                Vector3 ray=new Vector3(Mathf.Cos(i*2.4f),Mathf.Sin(i*2.4f),0);
                Vector3 bend=ray*.077f+Vector3.right*.012f;
                m.Pipe(Vector3.zero,bend,.005f,Paint.Ivory);
                m.Pipe(bend,ray*(.105f+i*.012f),.003f,Paint.Silver);
            }
            return m.Build("Fracture");
        }
    }
}
