using UnityEngine;

namespace ArcticPenguin2D
{
    /// <summary>
    /// Smoothly follows the player across the large 2D snow map while clamping
    /// the camera viewport inside the map boundaries.
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float smoothTime = 0.16f;
        [SerializeField] private Vector2 mapHalfExtents = new Vector2(21f, 21f);

        private Camera _cam;
        private Vector3 _velocity;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                SnapToTarget();
            }
        }

        public void SetMapSize(float width, float height)
        {
            mapHalfExtents = new Vector2(width * 0.5f, height * 0.5f);
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            Vector3 desired = ClampPosition(new Vector3(target.position.x, target.position.y, transform.position.z));
            transform.position = desired;
            _velocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired = new Vector3(target.position.x, target.position.y, transform.position.z);
            desired = ClampPosition(desired);
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime);
        }

        private Vector3 ClampPosition(Vector3 pos)
        {
            if (_cam == null || !_cam.orthographic) return pos;

            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;

            float minX = -mapHalfExtents.x + halfW;
            float maxX = mapHalfExtents.x - halfW;
            float minY = -mapHalfExtents.y + halfH;
            float maxY = mapHalfExtents.y - halfH;

            pos.x = (minX > maxX) ? 0f : Mathf.Clamp(pos.x, minX, maxX);
            pos.y = (minY > maxY) ? 0f : Mathf.Clamp(pos.y, minY, maxY);
            return pos;
        }
    }
}
