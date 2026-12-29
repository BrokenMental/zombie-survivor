using System.Collections.Generic;
using UnityEngine;
using Bone = UnityEngine.HumanBodyBones;

namespace ZombieSurvivor
{
    // Opt-in skeleton study. Body-local coordinates, with the feet on y = -1.
    // The existing IK supplies joint targets, independent of renderer and gameplay.
    internal sealed class TravelerSkeleton : System.IDisposable
    {
        private readonly Transform root;
        private readonly List<Transform> bones = new();
        private readonly Dictionary<Bone,int> index = new();
        private readonly Mesh skin;
        private readonly Avatar avatar;
        private readonly SkinnedMeshRenderer renderer;

        internal TravelerSkeleton(Transform body, ArenaModels.WalkingBody model)
        {
            root = new GameObject("Traveler comparison").transform;
            root.SetParent(body,false);
            var human = new List<HumanBone>();
            var skeleton = new List<SkeletonBone>();
            SkeletonBone Describe(Transform t) => new()
            {
                name=t.name, position=t.localPosition, rotation=t.localRotation, scale=Vector3.one
            };
            skeleton.Add(Describe(root));
            void Add(Bone id, Bone parent, Vector3 point)
            {
                var t = new GameObject(id.ToString()).transform;
                t.SetParent(parent == Bone.LastBone ? root : bones[index[parent]],false);
                t.position = root.TransformPoint(point);
                index.Add(id,bones.Count);
                bones.Add(t);
                human.Add(new HumanBone { boneName=t.name, humanName=HumanTrait.BoneName[(int)id],
                    limit=new HumanLimit { useDefaultValues=true } });
                skeleton.Add(Describe(t));
            }
            Add(Bone.Hips,Bone.LastBone,TravelerRig.RestHip);
            Add(Bone.Spine,Bone.Hips,Vector3.zero);
            Add(Bone.Chest,Bone.Spine,Vector3.up*.21f);
            Add(Bone.Neck,Bone.Chest,Vector3.up*.34f);
            Add(Bone.Head,Bone.Neck,Vector3.up*.423f);
            for (int i=0; i<2; ++i)
            {
                int s=i*2-1;
                Vector3 x=Vector3.right*(s*.09f);
                Add(Bone.LeftUpperLeg+i,Bone.Hips,x+TravelerRig.RestHip);
                Add(Bone.LeftLowerLeg+i,Bone.LeftUpperLeg+i,x+TravelerRig.RestKnee);
                Add(Bone.LeftFoot+i,Bone.LeftLowerLeg+i,x+Vector3.down*.9f);
                Add(Bone.LeftToes+i,Bone.LeftFoot+i,x+new Vector3(0,-.96f,.105f));
                Add(Bone.LeftShoulder+i,Bone.Chest,new Vector3(s*.095f,.29f,0));
                Add(Bone.LeftUpperArm+i,Bone.LeftShoulder+i,new Vector3(s*.175f,.29f,0));
                Add(Bone.LeftLowerArm+i,Bone.LeftUpperArm+i,new Vector3(s*.44f,.29f,-.014f));
                Add(Bone.LeftHand+i,Bone.LeftLowerArm+i,new Vector3(s*.706f,.29f,0));
            }
            avatar=AvatarBuilder.BuildHumanAvatar(root.gameObject,new HumanDescription {
                skeleton=skeleton.ToArray(), human=human.ToArray(), armStretch=.05f,legStretch=.05f,
                upperArmTwist=.5f,lowerArmTwist=.5f,upperLegTwist=.5f,lowerLegTwist=.5f
            });
            if (!avatar || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogError("Traveler skeleton failed Humanoid validation");
                return;
            }
            var animator=root.gameObject.AddComponent<Animator>();
            animator.avatar=avatar;
            animator.Rebind();
            root.gameObject.AddComponent<CharacterAvatarRig>().Bind(root.gameObject);
            animator.enabled=false;
            skin=Object.Instantiate(model.Idle);
            var bind=new Matrix4x4[bones.Count];
            for(int i=0;i<bind.Length;++i) bind[i]=bones[i].worldToLocalMatrix*root.localToWorldMatrix;
            skin.bindposes=bind;
            var p=skin.vertices;
            var weights=new BoneWeight[p.Length];
            for(int i=0;i<p.Length;i++)
            {
                Bone a=Bone.Hips, b=Bone.Chest;
                float f=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.16f,.19f,p[i].y));
                if (p[i].y>.35f) { a=Bone.Chest; b=Bone.Head; f=1; }
                for(int side=0;side<2;side++)
                {
                    var leg=model.Legs[side];
                    if(i<leg.start || i>=leg.end) continue;
                    a=Bone.LeftUpperLeg+side;
                    b=Bone.LeftLowerLeg+side;
                    f=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.46f,-.615f,p[i].y));
                    if(i>=leg.boot || p[i].y<-.79f)
                    {
                        a=b; b=Bone.LeftFoot+side;
                        f=i>=leg.boot ? 1 : Mathf.InverseLerp(-.79f,-.90f,p[i].y);
                    }
                }
                weights[i]=new BoneWeight { boneIndex0=index[a],weight0=1-f,boneIndex1=index[b],weight1=f };
            }
            skin.boneWeights=weights;
            renderer=root.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.enabled=false;
            renderer.bones=bones.ToArray();
            renderer.rootBone=bones[0];
            renderer.sharedMesh=skin;
            Debug.Log($"Traveler Humanoid validated bones={bones.Count} vertices={p.Length}");
        }

        private void Set(Bone id, Vector3 p, Quaternion q) =>
            bones[index[id]].SetPositionAndRotation(root.TransformPoint(p),root.rotation*q);

        internal void Begin(Vector3 hip, Pose chest)
        {
            Set(Bone.Hips,TravelerRig.RestHip+hip,Quaternion.identity);
            Set(Bone.Chest,TravelerRig.Pivot+chest.position+chest.rotation*(Vector3.up*.21f-TravelerRig.Pivot),chest.rotation);
        }

        internal void Leg(int side, Vector3 hip, Quaternion upper, Vector3 knee, Quaternion lower,
            Vector3 ankle, Quaternion foot)
        {
            Set(Bone.LeftUpperLeg+side,hip,upper);
            Set(Bone.LeftLowerLeg+side,knee,lower);
            Set(Bone.LeftFoot+side,ankle,foot);
        }

        internal bool Bake(Mesh output)
        {
            if(!renderer) return false;
            renderer.BakeMesh(output,false);
            return true;
        }

        public void Dispose()
        {
            if(root) Object.Destroy(root.gameObject);
            if(avatar) Object.Destroy(avatar);
            if(skin) Object.Destroy(skin);
        }
    }
}
