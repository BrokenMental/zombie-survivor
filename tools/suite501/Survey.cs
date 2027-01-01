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
            Advance(181f);
            yield return Frame("result");
            Application.Quit();
        }
    }
}
