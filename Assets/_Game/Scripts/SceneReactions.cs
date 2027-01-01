using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        internal bool RainAt(Vector3 p) => district != null && district.RainExposed(p);
        internal SceneReactions Effects { get; private set; }
        internal void ShotKick(float strength) => followCamera?.ShotKick(strength);
        internal void Incoming(Vector3 source)
        {
            if (!VisualTrial.CameraWork || followCamera == null) return;
            Vector3 dir = (source-Player.transform.position).normalized;
            followCamera.Kick(.55f, Vector3.Dot(ArenaCamera.transform.right,dir)*.95f);
        }
    }

    // Bounded, cosmetic only. Effects never register as colliders, targets or sound sources.
    internal sealed class SceneReactions : System.IDisposable
    {
        private enum Kind { Dust, Splash, Print, Chip, Mark, Body, Smoke, Ring }
        private struct Fx
        {
            internal Kind kind;
            internal float age, duration;
            internal Vector3 point, velocity;
            internal Color tint;
            internal Quaternion rotation;
            internal Mesh mesh;
            internal Material surface;
            internal Transform parent;
            internal bool local;
        }
        private readonly Fx[] slots = new Fx[96];
        private readonly EncounterSession session;
        private readonly Material ink = new(Resources.Load<Shader>("Response"));
        private readonly MaterialPropertyBlock properties = new();
        private readonly Mesh quad = new()
        {
            name="Local response",
            vertices=new[]{new Vector3(-1,-1,0),new Vector3(-1,1,0),new Vector3(1,1,0),new Vector3(1,-1,0)},
            triangles=new[]{0,1,2,2,3,0}
        };
        private static readonly int Style=Shader.PropertyToID("_Style"), Tint=Shader.PropertyToID("_Tint");
        private int cursor, foot, live;
        private readonly System.Collections.Generic.Dictionary<Mesh,Mesh> flexed = new();
        private static readonly int SolidMask=LayerMask.GetMask("ArenaCover");
        private float timer, smoke, spray, dust;
        private Vector3 previous;
        private readonly (MeshFilter panel, Mesh original, Mesh offset)[] doors = new (MeshFilter,Mesh,Mesh)[4];
        private readonly float[] restore = new float[4];
        internal void Rattle(Component panel)
        {
            if (!panel || !panel.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) return;
            for(int i=0;i<doors.Length;i++)
            {
                if (doors[i].panel==filter)
                {
                    if (filter.sharedMesh==doors[i].offset) { restore[i]=timer+.084f; return; }
                    doors[i]=default;
                }
                if (doors[i].panel) continue;
                if(!flexed.TryGetValue(filter.sharedMesh,out var mesh))
                {
                    mesh=Object.Instantiate(filter.sharedMesh);
                    var points=mesh.vertices;
                    for (int j=0;j<points.Length;j++)
                        points[j].z += .021f*Mathf.Sin(points[j].y*1.5f);
                    mesh.vertices=points;
                    flexed.Add(filter.sharedMesh,mesh);
                }
                doors[i]=(filter,filter.sharedMesh,mesh);
                filter.sharedMesh=mesh;
                restore[i]=timer+.084f;
                break;
            }
        }

        private void ResetDoors(bool all)
        {
            for(int i=0;i<doors.Length;i++)
            {
                var d=doors[i];
                if(!d.offset || (!all && timer<restore[i])) continue;
                if(d.panel && d.panel.sharedMesh==d.offset) d.panel.sharedMesh=d.original;
                doors[i]=default;
            }
        }
        internal int Occupied => live;
        internal SceneReactions(EncounterSession owner) => session=owner;
        internal void Clear()
        {
            ResetDoors(true);
            System.Array.Clear(slots,0,slots.Length);
            foreach(var mesh in flexed.Values) if(mesh) Object.Destroy(mesh);
            flexed.Clear();
            cursor=foot=live=0;
            timer=smoke=spray=dust=0;
            previous=Vector3.zero;
        }

        private ref Fx Add(Kind kind, Vector3 p, float duration, Color tint)
        {
            ref var fx = ref slots[cursor];
            cursor=(cursor+1)%slots.Length;
            if(fx.duration<=0) live++;
            fx = new Fx { kind=kind, point=p, duration=duration, tint=tint, rotation=Quaternion.identity };
            return ref fx;
        }

        internal void Fall(Transform body, Mesh mesh, Material surface, Vector3 direction)
        {
            if (!surface || !mesh || !session.IsRunning) return;
            ref var fx=ref Add(Kind.Body,body.position,.66f,Color.white);
            fx.mesh=mesh;
            fx.surface=surface;
            fx.velocity=direction.sqrMagnitude>.01f ? direction : -body.forward;
            fx.rotation=body.rotation;
        }

        internal void Impact(Vector3 point, Vector3 direction)
        {
            if (!Physics.Raycast(point-direction*.13f,direction,out var hit,.25f,
                SolidMask,QueryTriggerInteraction.Ignore)) return;
            bool metal=hit.collider.name.Contains("Car")
                || hit.collider.name.Contains("Door") || hit.collider.name.Contains("Metal");
            ref var mark=ref Add(Kind.Mark,hit.transform.InverseTransformPoint(hit.point+hit.normal*.005f),
                6f,new Color(.06f,.045f,.03f,.86f));
            mark.local=true;
            mark.parent=hit.transform;
            mark.rotation=Quaternion.Inverse(hit.transform.rotation)*Quaternion.LookRotation(hit.normal);
            Burst(hit.point,hit.normal,metal);
        }

        internal void Burst(Vector3 point, Vector3 normal, bool metal)
        {
            for(int i=0;i<6;i++)
            {
                ref var fx=ref Add(Kind.Chip,point,.24f+.026f*i,
                    metal ? new Color(1,.65f,.15f,.96f) : new Color(.56f,.42f,.28f,.87f));
                fx.velocity=normal*(.34f+i*.13f)+new Vector3(Mathf.Sin(i*2.4f),1+i*.19f,Mathf.Cos(i*2.4f));
            }
        }

        internal void Wheels(RoadVehicle car)
        {
            if(!VisualTrial.Atmosphere || !session.IsRunning) return;
            if(!car.Electric && car.Powered && timer>=smoke)
            {
                smoke=timer+.14f;
                ref var f=ref Add(Kind.Smoke,car.Body.TransformPoint(.61f,.26f,-2.02f),.76f,new Color(.53f,.55f,.55f,.22f));
                f.velocity=Vector3.up*.45f-car.Body.forward*.72f;
            }
            if(timer<spray || Mathf.Abs(car.Speed)<2f || session.CurrentTheme!=ArenaDistrict.Theme.BotanicalGarden) return;
            spray=timer+.055f;
            for(int i=-1;i<=1;i+=2)
            {
                float rear = car.Speed > 0 ? -1.36f : 1.36f;
                var origin = car.Body.TransformPoint(i*.84f,.12f,rear);
                if (!session.RainAt(origin)) continue;
                origin.y = session.StreetHeight(origin) + .11f;
                ref var f=ref Add(Kind.Splash,origin,.33f,new Color(.64f,.78f,.88f,.62f));
                f.velocity=car.Body.right*i*.62f+Vector3.up*1.54f-car.Body.forward*car.Speed*.24f;
            }
        }

        private void Emit()
        {
            var player=session.Player;
            var t=player.transform;
            if (session.Driving || session.IsCinematicPlaying) { previous=t.position; return; }
            if (session.Vision.FlashlightOn && timer>=dust)
            {
                dust = timer + .066f;
                var beam = session.Vision.BeamTransform;
                var p = beam.TransformPoint(.23f*Mathf.Cos(timer*17), .19f*Mathf.Sin(timer*31),
                    1.65f + .64f*Mathf.Sin(timer*4));
                if (!ArenaCover.Blocks(beam.position,p))
                {
                    ref var dustFx = ref Add(Kind.Dust,p,.79f,new Color(1,.94f,.79f,.76f));
                    dustFx.velocity = new Vector3(.054f*Mathf.Sin(timer*13),-.09f,.03f);
                }
            }
            if(!VisualTrial.Atmosphere || !player.IsGrounded || !player.IsMoving) { previous=t.position; return; }
            if ((t.position-previous).sqrMagnitude < (player.IsSprinting ? .64f : .31f)) return;
            previous=t.position;
            Vector3 origin=previous + t.right * ((foot++%2==0) ? .095f : -.095f);
            if (!session.Ground.Raycast(new Ray(origin,Vector3.down),out var ground,1.18f) ||
                ground.distance<.84f || session.CurrentBuilding!=null) return;
            Vector3 pos=ground.point+Vector3.up*.012f;
            if(session.CurrentTheme==ArenaDistrict.Theme.BotanicalGarden)
            {
                if (!session.RainAt(pos)) return;
                ref var print=ref Add(Kind.Print,pos,2.1f,new Color(.015f,.023f,.035f,.55f));
                print.rotation=Quaternion.LookRotation(ground.normal,Vector3.ProjectOnPlane(t.forward,ground.normal));
                ref var ring=ref Add(Kind.Ring,pos+Vector3.up*.003f,.38f,new Color(.7f,.83f,.94f,.5f));
                ring.rotation=print.rotation;
            }
            else if(player.IsSprinting || player.IsRolling)
            {
                ref var puff=ref Add(Kind.Smoke,pos,.42f,new Color(.65f,.53f,.37f,.37f));
                puff.velocity=Vector3.up*.49f-player.TravelFacing*.32f;
            }
        }

        internal void Render()
        {
            var cam=session.ArenaCamera;
            if(!cam || !session.Player || !session.Vision) return;
            float dt=session.IsRunning ? Time.deltaTime : 0;
            timer+=dt;
            ResetDoors(false);
            if(dt>0 && VisualTrial.Breeze) Emit();
            if(live==0) return;
            for(int i=0;i<slots.Length;i++)
            {
                ref var f=ref slots[i];
                if(f.duration<=0) continue;
                f.age+=dt;
                if(f.age>=f.duration || (f.local && (!f.parent || !f.parent.gameObject.activeInHierarchy)))
                { f=default; live--; continue; }
                float t=f.age/f.duration;
                Vector3 p=f.local ? f.parent.TransformPoint(f.point) : f.point+f.velocity*f.age;
                if((p-session.Player.transform.position).sqrMagnitude>625f || !session.Vision.CanSee(p)) continue;
                Quaternion q=f.local ? f.parent.rotation*f.rotation : f.rotation;
                if(f.kind==Kind.Body)
                {
                    if(!f.mesh || !f.surface) continue;
                    float fall = Mathf.Clamp01(t / .73f);
                    float a = 82f * fall * fall;
                    if (t > .73f) a -= 4f*Mathf.Sin((t-.73f)*Mathf.PI/.27f);
                    var tip=Quaternion.AngleAxis(a,Vector3.Cross(Vector3.up,f.velocity));
                    Vector3 basePoint=f.point-Vector3.up;
                    Vector3 offset=tip*Vector3.up;
                    if (ArenaCover.Blocks(f.point, f.point+offset*1.5f))
                    {
                        tip = Quaternion.AngleAxis(a * .20f,Vector3.Cross(Vector3.up,f.velocity));
                        offset = tip * Vector3.up;
                        if (ArenaCover.Blocks(f.point, f.point+offset*1.5f)) continue;
                    }
                    p=basePoint+offset+Vector3.up*(.105f*t);
                    Graphics.DrawMesh(f.mesh,Matrix4x4.TRS(p,tip*q,Vector3.one),f.surface,0,cam,0,null,ShadowCastingMode.Off,false);
                    continue;
                }
                float size=f.kind switch { Kind.Ring=>.26f*t,Kind.Print=>.061f,Kind.Chip=>.024f,
                    Kind.Mark=>.041f,Kind.Dust=>.012f,Kind.Splash=>.06f+.12f*t,_=>.05f+.16f*t };
                if (f.kind==Kind.Chip || f.kind==Kind.Splash) p.y-=4.9f*f.age*f.age;
                if(f.kind!=Kind.Mark && f.kind!=Kind.Ring && f.kind!=Kind.Print) q=cam.transform.rotation;
                var tint=f.tint;
                tint.a*=1-t*t;
                if(f.kind==Kind.Dust)
                {
                    if (!session.Vision.FlashlightOn) continue;
                    var beam = session.Vision.BeamTransform;
                    float alignment = Vector3.Dot(beam.forward,(p-beam.position).normalized);
                    tint.a *= Mathf.InverseLerp(.92f,.985f,alignment)*Mathf.SmoothStep(0,1,t*6);
                }
                properties.SetColor(Tint,tint);
                properties.SetFloat(Style,f.kind==Kind.Ring ? 1 : f.kind==Kind.Mark ? 2 : f.kind==Kind.Print ? 3 : 0);
                var scale=new Vector3(size,f.kind==Kind.Print ? .125f : size,1);
                Graphics.DrawMesh(quad,Matrix4x4.TRS(p,q,scale),ink,0,cam,0,properties,ShadowCastingMode.Off,false);
            }
        }

        public void Dispose()
        {
            Clear();
            Object.Destroy(quad);
            Object.Destroy(ink);
        }
    }
}
