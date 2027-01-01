using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Suite501
{
    public sealed class SuiteViewer : MonoBehaviour
    {
        public Transform actor,room;
        public SkinnedMeshRenderer skin;
        Camera lens;
        readonly Dictionary<string,Transform> joints=new();
        readonly Dictionary<string,Quaternion> bind=new();
        Vector3 across,forward;
        float age,phase,amount,yaw,pitch=11,distance=2.65f;
        int view;
        static readonly string[] Sides={"Left","Right"};
        bool audit;
        Vector3 At(float x,float y,float z)=>across*x+forward*y+Vector3.up*z;

        void Awake()
        {
            AudioListener.volume=0;
            Application.targetFrameRate=60;
            lens=GetComponent<Camera>();
            foreach(var t in actor.GetComponentsInChildren<Transform>())
            {
                joints[t.name]=t;
                bind[t.name]=t.localRotation;
            }
            var items=room.GetComponentsInChildren<Renderer>();
            across=Vector3.ProjectOnPlane(items.First(r=>r.name=="Desk top").bounds.center,Vector3.up).normalized;
            forward=Vector3.ProjectOnPlane(items.First(r=>r.name=="Balustrade").bounds.center,Vector3.up).normalized;
            across=Vector3.ProjectOnPlane(across,forward).normalized;
            var face=joints["LeftToes"].position-joints["LeftFoot"].position;
            actor.rotation=Quaternion.FromToRotation(Vector3.ProjectOnPlane(face,Vector3.up).normalized,-forward)*actor.rotation;
            actor.position=At(.36f,.60f,.023f);
            actor.rotation=Quaternion.AngleAxis(-18f,Vector3.up)*actor.rotation;
            Debug.Log($"501 basis {across} {forward} pose={skin.bounds}");
            var args=Environment.GetCommandLineArgs();
            Compose();
            int flag=Array.IndexOf(args,"-studyCheck");
            if(flag>0 && flag+1<args.Length && File.Exists(Path.Combine(args[flag+1],"Study","review-project")))
            {
                audit=true;
                Application.runInBackground=true;
                StartCoroutine(Check(args[flag+1]));
            }
        }

        void Update()
        {
            var k=Keyboard.current;
            var m=Mouse.current;
            float dt=Mathf.Min(.05f,Time.deltaTime);
            age+=dt;
            Vector3 input=Vector3.zero;
            if(!audit && k!=null)
            {
                if(k.escapeKey.wasPressedThisFrame) Application.Quit();
                if(k.digit1Key.wasPressedThisFrame) view=0;
                if(k.digit2Key.wasPressedThisFrame) view=1;
                if(k.digit3Key.wasPressedThisFrame) view=2;
                if(k.digit4Key.wasPressedThisFrame) view=3;
                if(m!=null && m.rightButton.isPressed)
                {
                    var delta=m.delta.ReadValue()*.2f;
                    yaw+=delta.x;
                    pitch=Mathf.Clamp(pitch-delta.y,-12f,49f);
                    view=1;
                }
                if(m!=null && m.scroll.ReadValue().y!=0)
                {
                    distance=Mathf.Clamp(distance-m.scroll.ReadValue().y*.0017f,.57f,3.5f);
                    view=1;
                }
                var dir=view==1?Quaternion.AngleAxis(yaw,Vector3.up)*forward:Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;
                input=(k.wKey.isPressed?1:k.sKey.isPressed?-1:0)*dir+
                      (k.dKey.isPressed?1:k.aKey.isPressed?-1:0)*Vector3.Cross(Vector3.up,dir);
            }
            Walk(input,dt);
            Compose();
        }

        void Walk(Vector3 direction,float dt)
        {
            var delta=direction.normalized*(1.42f*dt);
            var next=actor.position+delta;
            // Keep both feet in the clear central aisle of the study.
            next=At(Mathf.Clamp(Vector3.Dot(next,across),-.29f,1.34f),
                Mathf.Clamp(Vector3.Dot(next,forward),-2.27f,2.70f),0);
            float travel=Vector3.ProjectOnPlane(next-actor.position,Vector3.up).magnitude;
            if(travel>.0001f && direction.sqrMagnitude>0f)
            {
                var facing=Vector3.ProjectOnPlane(joints["LeftToes"].position-joints["LeftFoot"].position,Vector3.up);
                actor.rotation=Quaternion.AngleAxis(Mathf.Clamp(Vector3.SignedAngle(facing,direction,Vector3.up),
                    -dt*300,dt*300),Vector3.up)*actor.rotation;
            }
            amount=Mathf.MoveTowards(amount,travel>.0001f?1:0,dt*7);
            phase+=travel*4.65f;
            bool rug=Vector3.Dot(next,across)<1.12f && Mathf.Abs(Vector3.Dot(next,forward)-.12f)<2f;
            actor.position=next+Vector3.up*((rug?.021f:0)+.018f*amount*Mathf.Abs(Mathf.Sin(phase)));
            void Bend(string bone,float angle)
            {
                joints[bone].localRotation=bind[bone]*Quaternion.AngleAxis(angle,Vector3.right);
            }
            Bend("Chest",1.4f*Mathf.Sin(age*2.4f));
            foreach(var side in Sides)
            {
                float t=phase+(side=="Left"?0:Mathf.PI);
                float swing=Mathf.Cos(t)*amount;
                Bend(side+"UpperLeg",24*swing);
                Bend(side+"LowerLeg",Mathf.Max(0,Mathf.Sin(t))*32*amount);
                Bend(side+"UpperArm",-17*swing);
                Bend(side+"LowerArm",8+Mathf.Max(0,-swing)*17);
            }
        }

        void Compose()
        {
            Vector3 target=actor.position+Vector3.up*1.06f;
            Vector3 eye=At(1.91f,-3.18f,1.44f);
            Vector3 aim=At(-.46f,.72f,1.26f);
            lens.fieldOfView=54;
            if(view==1)
            {
                float v=pitch*Mathf.Deg2Rad;
                aim=target+Vector3.up*Mathf.InverseLerp(1.78f,.55f,distance)*.49f;
                eye=aim+(Vector3.up*Mathf.Sin(v)-Quaternion.AngleAxis(yaw,Vector3.up)*forward*Mathf.Cos(v))*distance;
                eye=At(Mathf.Clamp(Vector3.Dot(eye,across),-2.76f,2.35f),
                    Mathf.Clamp(Vector3.Dot(eye,forward),-2.72f,3.06f),Mathf.Clamp(eye.y,.78f,2.75f));
                lens.fieldOfView=48;
            }
            if(view==2)
            {
                eye=At(-2.09f,-2.74f,1.18f);
                aim=At(1.18f,1.36f,1.17f);
            }
            if(view==3)
            {
                eye=At(.96f,-3.01f,1.28f);
                aim=target-Vector3.up*.14f;
                lens.fieldOfView=33;
            }
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
        }

        IEnumerator Check(string folder)
        {
            var buffer=new RenderTexture(960,576,24,RenderTextureFormat.ARGB32);
            yield return new WaitForSecondsRealtime(.4f);
            var request=new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination=buffer };
            for(int i=0;i<6;i++)
            {
                view=i<4?i:1;
                if(i==4){yaw=164;distance=1.87f;}
                if(i==5){yaw=85;distance=2.1f;for(int j=0;j<24;j++)Walk(forward,1f/60);}
                yield return null;
                Compose();
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(lens,request);
                var previous=RenderTexture.active;
                RenderTexture.active=buffer;
                var tex=new Texture2D(buffer.width,buffer.height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,buffer.width,buffer.height),0,0);
                RenderTexture.active=previous;
                tex.Apply();
                var frame=tex.EncodeToJPG(91);
                if(frame.Length<12000) Debug.LogError("Exception: empty frame "+i);
                File.WriteAllBytes(Path.Combine(folder,"angle"+i+".jpg"),frame);
                Destroy(tex);
            }
            buffer.Release();
            Application.Quit();
        }
    }
}
