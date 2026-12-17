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

        /// <summary>0 normal, 1 gun drawn (over the right shoulder), 2 aiming in.</summary>
        public int aiming;
        public float Pitch => pitch;

        float yaw, pitch = 12f, currentDistance, aimBlend, zoomBlend, recoil;
        Camera cam;
        float baseFov;

        /// <summary>Kicks the view up (recoil); it settles back by itself.</summary>
        public void Kick(float degrees) => recoil += degrees;

        void Start()
        {
            if (target != null) yaw = target.eulerAngles.y;
            currentDistance = distance;
            cam = GetComponent<Camera>();
            if (cam != null) baseFov = cam.fieldOfView;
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

            // Recoil pushes the aim up and decays away
            float kick = recoil * Mathf.Min(1f, 30f * Time.deltaTime);
            recoil -= kick;
            pitch = Mathf.Clamp(pitch - kick, minPitch, maxPitch);

            float dt = Time.deltaTime;
            aimBlend = Mathf.MoveTowards(aimBlend, aiming > 0 ? 1f : 0f, dt * 5f);
            zoomBlend = Mathf.MoveTowards(zoomBlend, aiming > 1 ? 1f : 0f, dt * 6f);
            if (cam != null && baseFov > 0f) cam.fieldOfView = Mathf.Lerp(baseFov, baseFov - 20f, zoomBlend);

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + Vector3.up * pivotHeight;
            // Over the right shoulder with the gun out (kept clear of walls by the same sphere cast)
            Vector3 shoulder = rot * new Vector3(0.6f, 0f, 0f) * aimBlend;
            if (aimBlend > 0f && Physics.SphereCast(pivot, collisionRadius, shoulder.normalized, out RaycastHit side, shoulder.magnitude + 0.05f, collisionMask, QueryTriggerInteraction.Ignore))
                shoulder = shoulder.normalized * Mathf.Max(0f, side.distance - 0.05f);
            pivot += shoulder;
            Vector3 dir = rot * Vector3.back;

            float wanted = Mathf.Lerp(distance, Mathf.Min(distance, 2.2f), aimBlend);
            if (Physics.SphereCast(pivot, collisionRadius, dir, out RaycastHit hit, wanted, collisionMask, QueryTriggerInteraction.Ignore))
                wanted = Mathf.Max(hit.distance, 0.3f);

            // Snap in instantly, ease back out.
            currentDistance = wanted < currentDistance ? wanted : Mathf.Lerp(currentDistance, wanted, 1f - Mathf.Exp(-5f * Time.deltaTime));

            transform.SetPositionAndRotation(pivot + dir * currentDistance, rot);
        }
    }
}
