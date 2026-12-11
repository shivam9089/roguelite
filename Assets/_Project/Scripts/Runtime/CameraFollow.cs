using UnityEngine;

namespace Roguelite
{
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] Vector3 offset = new(0f, 18f, -10f);
        [SerializeField] float smoothTime = 0.12f;

        Vector3 currentVelocity;

        void LateUpdate()
        {
            if (target == null) return;
            transform.position = Vector3.SmoothDamp(transform.position, target.position + offset, ref currentVelocity, smoothTime);
        }
    }
}
