using UnityEngine;

namespace ZombieSurvivor
{
    public sealed class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public static readonly Vector3 Offset = new Vector3(-10, 4.7f, -16);
        private static readonly Quaternion ViewRotation = Quaternion.LookRotation(-Offset);
        private Vector3 velocity;

        public void SnapToTarget()
        {
            if (target == null) return;
            transform.SetPositionAndRotation(target.position + Offset, ViewRotation);
            velocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 position = Vector3.SmoothDamp(transform.position, target.position + Offset, ref velocity, .12f);
            transform.SetPositionAndRotation(position, ViewRotation);
        }
    }
}
