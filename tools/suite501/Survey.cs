using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void SurveyCoast()
        {
            if(Application.isEditor || !File.Exists("review-project"))return;
            AudioListener.volume=0;
            Application.runInBackground=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var session=FindAnyObjectByType<EncounterSession>();
            session.checkpoints=null;
            session.StartCoroutine(session.CoastFrames());
        }

        // Signed distances from rendered digit vertices to simplified prop surfaces in prop space.
        // A negative sample flags possible penetration, not a mesh collision verdict.
        void Contact(string key,Transform prop,int side,System.Func<Vector3,float> distance)
        {
            var arms=Player.Arms.Filter;
            var v=arms.sharedMesh.vertices;
            int end=(side+1)*v.Length/2;
            const int digit=8*9+2;
            float nearest=float.PositiveInfinity;
            int finger=-1;
            for(int i=end-5*digit;i<end;i++)
            {
                if(key.StartsWith("trigger") && i>=end-4*digit)break;
                var p=prop.InverseTransformPoint(arms.transform.TransformPoint(v[i]));
                float d=distance(p);
                if(d<nearest){nearest=d;finger=5-(end-i+digit-1)/digit;}
            }
            Debug.Log($"Contact {key} mm={nearest*1000:F2} digit={finger}");
        }

        static float BoxGap(Vector3 p,Vector3 half)
        {
            var q=new Vector3(Mathf.Abs(p.x),Mathf.Abs(p.y),Mathf.Abs(p.z))-half;
            return Vector3.Max(q,Vector3.zero).magnitude+Mathf.Min(0,Mathf.Max(q.x,Mathf.Max(q.y,q.z)));
        }

        IEnumerator CoastFrames()
        {
            IEnumerator Frame(string key)
            {
                if(!key.StartsWith("eye"))yield return null;
                yield return new WaitForEndOfFrame();
                var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
                tex.Apply();
                var b=tex.GetRawTextureData();
                for(int i=0;i<b.Length;i+=3)(b[i],b[i+2])=(b[i+2],b[i]);
                using var f=new BinaryWriter(File.Create(key+".bmp"));
                f.Write((ushort)0x4d42); f.Write(54+b.Length); f.Write(0); f.Write(54); f.Write(40);
                f.Write(Screen.width); f.Write(Screen.height); f.Write((ushort)1); f.Write((ushort)24);
                f.Write(0); f.Write(b.Length); f.Write(new byte[16]); f.Write(b);
                Destroy(tex);
            }
            yield return new WaitForSecondsRealtime(.7f);
            yield return Frame("dark");
            StartNewEscape();
            lightsOnRemaining=1.72f;
            yield return new WaitForSeconds(.28f);
            yield return Frame("light");
            lightsOnRemaining=0;
            introStepElapsed=SeatTime;
            roomScan=3;
            yield return new WaitForSeconds(1f);
            yield return Frame("intro");
            SkipIntro();
            yield return new WaitForSecondsRealtime(.55f);
            if(SettingsOpen)CloseSettings();
            followCamera.SetMode(FollowCamera.CameraMode.FollowFacing,false);
            yield return Frame("hud");
            OpenSettings();yield return Frame("settings");CloseSettings();
            ReceiveRoute();OpenMap();yield return Frame("map");CloseMap();
            OpenInventory();yield return Frame("items");CloseInventory();
            biteVignetteTriggered=biteVignetteCompleted=true;
            dialogueUntil=0;
            var kb=InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.W));
            yield return new WaitForSeconds(.34f);
            yield return Frame("moving");
            InputSystem.RemoveDevice(kb);
            yield return new WaitForSeconds(1.4f);
            yield return Frame("stop");
            followCamera.enabled=false;
            var roomCam=ArenaCamera.transform;
            foreach(var closet in district.WeaponContainers)
            {
                if(closet.OpenPrompt!="옷장 열기")continue;
                var grip=closet.Grip;
                var front=grip.right;
                Player.transform.position=closet.Target-front*.53f-grip.up*.055f+grip.forward*.095f;
                Player.FaceTravel(front);
                Physics.SyncTransforms();
                yield return new WaitForSeconds(.25f);
                Debug.Log($"Closet anchor {closet.Target} actor {Player.transform.position} facing {Player.BodyVisual.forward}");
                Player.FollowHandle(closet.Target,grip,closet.SlidingGrip);
                closet.SetOpen(true);
                for(int i=0;i<8;i++)
                {
                    yield return new WaitForSeconds(.02f);
                    roomCam.position=closet.Target-front*.16f+grip.forward*(i%2==1?.27f:-.27f)+grip.up*.16f;
                    roomCam.LookAt(closet.Target);
                    yield return Frame("closet"+i);
                    Player.HasReach(out var wanted,out var influence);
                    Debug.Log($"Reach {wanted} blend={influence} actor {Player.transform.position} facing {Player.BodyVisual.forward}");
                    Contact("closet"+i,grip,0,p=>
                    {
                        var radial=new Vector2(p.x+.1103f,p.z-1.23f);
                        var edge=radial.normalized*.016f;
                        var gap=Vector2.Scale(radial-edge,new Vector2(.68f,1)).magnitude;
                        return radial.magnitude<.016f?-gap:gap;
                    });
                }
                break;
            }
            followCamera.enabled=true;
            Restart();
            nextSpawn=9999;
            leftStartingHotel=biteVignetteCompleted=biteVignetteTriggered=true;
            Player.SetOutfit(true,Clothing.Jacket|Clothing.Trousers|Clothing.Shoes);
            var loc=new Vector3(17.2f,1.025f,-3.5f);
            Player.transform.position=loc;
            Player.FaceTravel(Vector3.forward);
            followCamera.SnapToTarget();
            Physics.SyncTransforms();
            var z=Instantiate(EnemyPrefab);
            z.Spawn(this,Settings,loc+Vector3.forward*3,true);
            z.transform.forward=Vector3.back;
            z.enabled=false;
            foreach(var mode in new[]{FollowCamera.CameraMode.FollowFacing,FollowCamera.CameraMode.Overview,FollowCamera.CameraMode.FirstPerson})
            {
                followCamera.SetMode(mode,false);
                followCamera.SnapToTarget();
                yield return new WaitForSeconds(.19f);
                z.transform.position=loc+followCamera.Heading*1.55f;
                z.transform.forward=-followCamera.Heading;
                yield return Frame(mode.ToString());
            }
            Debug.Log("Coast dressed vertices "+ArenaModels.Outfit(Clothing.Jacket|Clothing.Trousers|Clothing.Shoes,true).Idle.vertexCount);
            followCamera.SetMode(FollowCamera.CameraMode.FollowFacing,false);
            followCamera.SnapToTarget();
            yield return null;
            z.transform.position=loc+new Vector3(1.87f,0,2.61f);
            followCamera.enabled=false;
            var cam=ArenaCamera.transform;
            var center=Player.transform.position+Vector3.up*.27f;
            for(int i=0;i<4;i++)
            {
                var from=Quaternion.Euler(0,65*i,0)*Player.BodyVisual.forward;
                cam.position=center+from*1.5f+Vector3.up*.21f;
                cam.LookAt(center);
                yield return Frame("turn"+i);
            }
            var features=Player.BodyVisual.Find("Traveler Face").GetComponent<MeshFilter>();
            var saved=features.sharedMesh;
            Player.enabled=false;
            var target=features.transform.TransformPoint(Vector3.up*.47f+Vector3.forward*.072f);
            cam.position=target+features.transform.forward*.33f;
            cam.LookAt(target);
            foreach(int step in new[]{0,4,8,9,10,11})
            {
                yield return null;
                features.sharedMesh=ArenaModels.CoastFeatures(ArenaModels.FaceExpression.Normal,
                    step>8?0:step,0,step>8?step-8:0);
                yield return Frame("eye"+step);
            }
            features.sharedMesh=saved;
            Player.enabled=true;
            var sample=new GameObject("Hand review",typeof(MeshFilter),typeof(MeshRenderer));
            sample.GetComponent<MeshRenderer>().sharedMaterial=Player.BodyVisual.GetComponent<MeshRenderer>().sharedMaterial;
            sample.transform.position=target+Vector3.up*6;
            cam.position=sample.transform.position+new Vector3(.165f,.041f,.118f);
            cam.LookAt(sample.transform.position+Vector3.up*.022f);
            foreach(int k in new[]{0,4,8})
            {
                var mesh=ArenaModels.TravelerHand(amount:k/8f);
                sample.GetComponent<MeshFilter>().sharedMesh=mesh;
                yield return Frame("hand"+k);
                Destroy(mesh);
            }
            Destroy(sample);
            Weapons.TryAcquire(Weapons.Pistol);
            Weapons.SwitchWeapon();
            yield return new WaitForSeconds(.7f);
            var gun=Weapons.GunVisual;
            Debug.Log("Grip pistol active "+gun.gameObject.activeInHierarchy);
            cam.position=gun.position+Player.BodyVisual.right*.56f+Vector3.up*.19f;
            cam.LookAt(gun.position);
            yield return Frame("pistol");
            IEnumerator ClosePair(string key,Transform prop,Vector3 offset)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    var focus=prop.TransformPoint(offset);
                    cam.position=focus+prop.right*(side*.27f)+prop.up*.073f+prop.forward*.079f;
                    cam.LookAt(focus);
                    yield return Frame(key+(side<0?"L":"R"));
                }
            }
            var weapon=gun.GetComponentInChildren<MeshFilter>().transform;
            var trigger=new Vector3(0,-.047f,.098f);
            yield return ClosePair("trigger",weapon,trigger);
            Contact("trigger",weapon,0,p=>((p-trigger).magnitude-.009f)*.62f);
            Weapons.Supply.SpendUse();
            Weapons.Supply.ReadyToFire(0,true);
            float timeout=Time.time+4;
            var magazine=System.Array.Find(gun.GetComponentsInChildren<MeshFilter>(true),
                m=>m.name=="Loading ammunition");
            for(int i=0;i<3;i++)
            {
                float at=.41f+.11f*i;
                while(Time.time<timeout && Weapons.Supply.ReloadProgress<at)yield return null;
                if(!magazine || !magazine.GetComponent<MeshRenderer>().enabled)continue;
                yield return ClosePair("reload"+i,magazine.transform,Vector3.zero);
                Contact("reload"+i,magazine.transform,1,p=>BoxGap(p,new Vector3(.0245f,.07f,.036f)));
            }
            while(Time.time<timeout && Weapons.Supply.Reloading)yield return null;
            Weapons.SwitchWeapon();
            yield return new WaitForSeconds(.5f);
            Player.SetPhonePose(PlayerController.PhonePoseMode.LookAtScreen);
            var phone=Player.BodyVisual.Find("Intro Smartphone");
            yield return new WaitForSeconds(.76f);
            for(int i=0;i<2;i++)
            {
                yield return ClosePair("phone"+i,phone,Vector3.zero);
                Contact("phone"+i,phone,0,p=>BoxGap(p,new Vector3(.037f,.0725f,.007f)));
            }
            Player.SetPhonePose(PlayerController.PhonePoseMode.None);
            var eye=z.transform.position+Vector3.up*.34f;
            cam.position=eye+z.transform.forward*1.14f+Vector3.up*.15f;
            cam.LookAt(eye);
            yield return Frame("infected");
            followCamera.enabled=true;
            yield return null;
            followCamera.enabled=false;
            var boots=Player.transform.position+Vector3.down*.61f;
            cam.position=boots+Player.BodyVisual.forward*1.34f+Vector3.right*.42f;
            cam.LookAt(boots);
            yield return Frame("boots");
            followCamera.enabled=true;
            followCamera.SnapToTarget();
            yield return null;
            var start=Time.realtimeSinceStartupAsDouble;
            for(int i=0;i<90;i++)yield return null;
            Debug.Log("Coast street ms per frame "+(Time.realtimeSinceStartupAsDouble-start)*1000/90);
            var walk=InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(walk,new KeyboardState(Key.W));
            var outfit=ArenaModels.Outfit(Clothing.Jacket|Clothing.Trousers|Clothing.Shoes,true);
            var body=Player.BodyVisual.GetComponent<MeshFilter>();
            followCamera.enabled=false;
            var origin=Player.transform.position;
            var heading=Player.BodyVisual.forward;
            for(int i=0;i<12;i++)
            {
                yield return new WaitForSeconds(.04f);
                var aim=Player.transform.position-Vector3.up*.79f;
                cam.position=aim+Player.BodyVisual.right*.94f+Player.BodyVisual.forward*.29f;
                cam.LookAt(aim);
                yield return Frame("stride"+i);
                var points=body.sharedMesh.vertices;
                if(points.Length!=outfit.Idle.vertexCount){Debug.LogError("Check gait outfit");break;}
                float support=float.PositiveInfinity;
                foreach(var leg in outfit.Legs)
                {
                    float low=float.PositiveInfinity;
                    for(int j=leg.boot;j<leg.end;j++)
                        low=Mathf.Min(low,body.transform.TransformPoint(points[j]).y);
                    support=Mathf.Min(low,support);
                    Debug.Log($"Sole {i} mm={(low-Player.transform.position.y+1)*1000:F2} {body.sharedMesh.name}");
                }
                if(Mathf.Abs(support-Player.transform.position.y+1)>.004f)
                    Debug.LogError("Check gait support "+i);
            }
            var travel=Player.transform.position-origin;
            Debug.Log($"Walk axis {Vector3.Dot(heading,travel.normalized):F3} travel={travel.magnitude:F3}");
            InputSystem.RemoveDevice(walk);
            yield return new WaitForSeconds(.5f);
            followCamera.enabled=true;
            Advance(181f);
            yield return Frame("result");
            Application.Quit();
        }
    }
}
