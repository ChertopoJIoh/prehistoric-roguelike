using UnityEngine;

namespace PrehistoricRoguelike.Core
{
    /// <summary>Камера плавно следует за целью.</summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private float smoothTime = 0.15f;
        [SerializeField] private Vector2 offset = new Vector2(0f, 1.5f);

        private Transform target;
        private Vector3 velocity;

        /// <summary>Задает цель; при snap = true камера сразу переносится к ней.</summary>
        public void SetTarget(Transform newTarget, bool snap)
        {
            target = newTarget;
            if (snap && target != null)
                transform.position = DesiredPosition();
        }

        private void LateUpdate()
        {
            if (target == null)
                return;
            transform.position = Vector3.SmoothDamp(transform.position, DesiredPosition(), ref velocity, smoothTime);
        }

        private Vector3 DesiredPosition()
        {
            Vector3 p = target.position;
            return new Vector3(p.x + offset.x, p.y + offset.y, transform.position.z);
        }
    }
}
