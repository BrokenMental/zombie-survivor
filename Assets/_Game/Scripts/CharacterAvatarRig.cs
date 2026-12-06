using UnityEngine;

namespace ZombieSurvivor
{
    /// <summary>
    /// Standard Unity Humanoid Animator + bone socket adapter.
    /// When a Humanoid prefab (Mixamo, Quaternius, Blender, VRoid, etc.) is assigned to PlayerController,
    /// this component drives standard Animator parameters and exposes real bone sockets for weapons and flashlight mounts.
    /// </summary>
    public sealed class CharacterAvatarRig : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int SprintingHash = Animator.StringToHash("IsSprinting");
        private static readonly int CrouchingHash = Animator.StringToHash("IsCrouching");
        private static readonly int GroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int RollingHash = Animator.StringToHash("IsRolling");
        private static readonly int RestingHash = Animator.StringToHash("IsResting");
        private static readonly int SurprisedHash = Animator.StringToHash("Surprised");
        private static readonly int HitTriggerHash = Animator.StringToHash("Hit");

        private Animator animator;
        private bool hasSpeed, hasSprinting, hasCrouching, hasGrounded, hasRolling, hasResting, hasSurprised, hasHit;

        public Transform RightHandSocket { get; private set; }
        public Transform LeftHandSocket { get; private set; }
        public Transform HeadSocket { get; private set; }
        public Transform ShoulderSocket { get; private set; }
        public bool IsValid => animator != null;

        public void Bind(GameObject avatarInstance)
        {
            if (avatarInstance == null) return;
            animator = avatarInstance.GetComponentInChildren<Animator>();
            if (animator == null) return;
            CacheParameters();
            RightHandSocket = animator.GetBoneTransform(HumanBodyBones.RightHand);
            LeftHandSocket = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            HeadSocket = animator.GetBoneTransform(HumanBodyBones.Head);
            ShoulderSocket = animator.GetBoneTransform(HumanBodyBones.LeftShoulder)
                ?? animator.GetBoneTransform(HumanBodyBones.UpperChest)
                ?? animator.GetBoneTransform(HumanBodyBones.Chest);
        }

        private void CacheParameters()
        {
            hasSpeed = hasSprinting = hasCrouching = hasGrounded = hasRolling = hasResting = hasSurprised = hasHit = false;
            if (animator == null || animator.runtimeAnimatorController == null) return;
            foreach (var param in animator.parameters)
            {
                if (param.nameHash == SpeedHash) hasSpeed = true;
                else if (param.nameHash == SprintingHash) hasSprinting = true;
                else if (param.nameHash == CrouchingHash) hasCrouching = true;
                else if (param.nameHash == GroundedHash) hasGrounded = true;
                else if (param.nameHash == RollingHash) hasRolling = true;
                else if (param.nameHash == RestingHash) hasResting = true;
                else if (param.nameHash == SurprisedHash) hasSurprised = true;
                else if (param.nameHash == HitTriggerHash) hasHit = true;
            }
        }

        public void SyncState(float planarSpeed, bool sprinting, bool crouching, bool grounded,
            bool rolling, bool resting, bool surprised)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            if (hasSpeed) animator.SetFloat(SpeedHash, planarSpeed, .08f, Time.deltaTime);
            if (hasSprinting) animator.SetBool(SprintingHash, sprinting);
            if (hasCrouching) animator.SetBool(CrouchingHash, crouching);
            if (hasGrounded) animator.SetBool(GroundedHash, grounded);
            if (hasRolling) animator.SetBool(RollingHash, rolling);
            if (hasResting) animator.SetBool(RestingHash, resting);
            if (hasSurprised) animator.SetBool(SurprisedHash, surprised);
        }

        public void TriggerHit()
        {
            if (animator != null && hasHit) animator.SetTrigger(HitTriggerHash);
        }
    }
}
