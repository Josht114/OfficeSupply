using UnityEngine;

namespace OfficeSupply
{
    /// <summary>Mouse-orbit follow camera that pulls in when walls or the ceiling get in the way.</summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public float distance = 3.2f;
        public float minDistance = 1.2f;
        public float maxDistance = 6f;
        public float pivotHeight = 1.6f;
        public float sensitivity = 2.5f;
        public float minPitch = -30f, maxPitch = 70f;
        public float collisionRadius = 0.2f;
        public LayerMask collisionMask = ~(1 << 2); // everything except Ignore Raycast (player, glass)

        float yaw, pitch = 12f, currentDistance;

        void Start()
        {
            if (target != null) yaw = target.eulerAngles.y;
            currentDistance = distance;
            LockCursor(true);
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void LateUpdate()
        {
            if (target == null) return;

            if (GameInput.ReleaseCursorPressed) LockCursor(false);
            else if (GameInput.ClickPressed && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 look = GameInput.Look;
                yaw += look.x * sensitivity;
                pitch = Mathf.Clamp(pitch - look.y * sensitivity, minPitch, maxPitch);
            }
            distance = Mathf.Clamp(distance - GameInput.Zoom * 0.5f, minDistance, maxDistance);

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + Vector3.up * pivotHeight;
            Vector3 dir = rot * Vector3.back;

            float wanted = distance;
            if (Physics.SphereCast(pivot, collisionRadius, dir, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
                wanted = Mathf.Max(hit.distance, 0.3f);

            // Snap in instantly, ease back out.
            currentDistance = wanted < currentDistance ? wanted : Mathf.Lerp(currentDistance, wanted, 1f - Mathf.Exp(-5f * Time.deltaTime));

            transform.SetPositionAndRotation(pivot + dir * currentDistance, rot);
        }
    }
}
