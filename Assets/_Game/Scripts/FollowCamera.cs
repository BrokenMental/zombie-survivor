using UnityEngine;

namespace ZombieSurvivor
{
    [RequireComponent(typeof(Camera))]
    public sealed class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public const float OrthographicSize = 17.6f;
        public static readonly Vector3 Offset = new Vector3(-60, 28.2f, -96);
        private static readonly Quaternion ViewRotation = Quaternion.LookRotation(-Offset);
        private const float MaxViewportAspect = 2.35f;
        private Camera view;
        private Vector3 velocity;

        private void Awake() => view = GetComponent<Camera>();

        public void SnapToTarget()
        {
            if (target == null) return;
            UpdateProjection();
            transform.SetPositionAndRotation(target.position + Offset, ViewRotation);
            velocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            UpdateProjection();
            Vector3 position = Vector3.SmoothDamp(transform.position, target.position + Offset, ref velocity, .12f);
            transform.SetPositionAndRotation(position, ViewRotation);
        }

        private void UpdateProjection()
        {
            // A wide Game view still leaves room beyond the visible board area for spawning.
            if (view == null) view = GetComponent<Camera>();
            float size = OrthographicSize * Mathf.Min(1f, MaxViewportAspect / view.aspect);
            if (!Mathf.Approximately(view.orthographicSize, size)) view.orthographicSize = size;
        }
    }
}
