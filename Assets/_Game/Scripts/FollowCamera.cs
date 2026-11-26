using UnityEngine;

namespace ZombieSurvivor
{
    public sealed class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public static readonly Vector3 Offset = new Vector3(-10, 10.9f, -16);
        private Vector3 velocity;

        public void SnapToTarget()
        {
            if (target == null) return;
            transform.SetPositionAndRotation(target.position + Offset, Quaternion.LookRotation(-Offset));
            velocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            transform.position = Vector3.SmoothDamp(transform.position, target.position + Offset, ref velocity, .12f);
        }
    }
}
