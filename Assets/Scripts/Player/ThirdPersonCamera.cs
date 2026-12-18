using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// Mouse-orbit follow camera that pulls in when walls or the ceiling get in the way. C (D-pad left) switches to
    /// first person, where this still turns the view and <see cref="FirstPersonView"/> places it.
    /// </summary>
    [DefaultExecutionOrder(-10)]         // before the body is posed, so that it follows the view without lagging behind
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public float distance = 3.2f;
        public float minDistance = 1.2f;
        public float maxDistance = 6f;
        public float pivotHeight = 1.6f;
        public float sensitivity = 2.5f;
        public float stickSpeed = 200f;     // degrees a second with the right stick pushed right over
        public float minPitch = -30f, maxPitch = 70f;
        public float collisionRadius = 0.2f;
        public LayerMask collisionMask = Shapes.SolidLayers; // everything except Ignore Raycast (player, glass)

        /// <summary>0 normal, 1 gun drawn (over the right shoulder), 2 aiming in.</summary>
        public int aiming;
        /// <summary>How many degrees aiming in narrows the view.</summary>
        public float aimZoom = 20f;
        public float Pitch => pitch;

        const string ViewKey = "FirstPerson";
        /// <summary>Seeing through the player's eyes.</summary>
        [System.NonSerialized] public bool firstPerson;
        /// <summary>Which way the view points, leaning with whatever is being ridden.</summary>
        public Quaternion Looking { get; private set; } = Quaternion.identity;

        VehicleControl control;
        PlayerController walker;
        WalkAnimator man;
        Transform carrying;                 // the vehicle the view is turning with
        Quaternion tilt = Quaternion.identity;
        float heading, turning;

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

            control = GetComponent<VehicleControl>();
            if (control == null || control.player == null) return;
            walker = control.player.GetComponent<PlayerController>();
            man = control.player.GetComponent<WalkAnimator>();
            gameObject.AddComponent<FirstPersonView>();
            SetFirstPerson(PlayerPrefs.GetInt(ViewKey, 0) == 1);
        }

        /// <summary>Turns the view to look along a compass direction.</summary>
        public void Face(float towards)
        {
            yaw = towards;
            pitch = firstPerson ? 0f : 12f;
            currentDistance = 0.3f;
        }

        void SetFirstPerson(bool on)
        {
            firstPerson = walker != null && on;
            if (walker != null) walker.firstPerson = firstPerson;
            carrying = null;
            tilt = Quaternion.identity;
            currentDistance = 0.3f;             // back out from the head when leaving
        }

        /// <summary>On or in a vehicle, the view turns and leans with it; looking around is on top of that.</summary>
        void RideAlong(float dt)
        {
            var vehicle = VehicleControl.Current;
            if (vehicle == null) { carrying = null; tilt = Quaternion.identity; return; }
            var t = vehicle.transform;
            var lean = Quaternion.FromToRotation(Vector3.up, t.up);
            float now = (Quaternion.Inverse(lean) * t.rotation).eulerAngles.y;
            if (carrying != t)
            {
                carrying = t;                   // just got on: look where it's pointing
                yaw = now;
                pitch = 5f;
                turning = 0f;
                tilt = lean;
            }
            else turning += Mathf.DeltaAngle(heading, now);
            heading = now;
            // Eased, so that landings and bumps don't jerk the view
            float turn = turning * (1f - Mathf.Exp(-20f * dt));
            turning -= turn;
            yaw += turn;
            tilt = Quaternion.Slerp(tilt, lean, 1f - Mathf.Exp(-10f * dt));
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

            if (GameInput.ViewPressed && walker != null)
            {
                SetFirstPerson(!firstPerson);
                PlayerPrefs.SetInt(ViewKey, firstPerson ? 1 : 0);
            }
            if (firstPerson) RideAlong(Time.deltaTime);
            float lowest = firstPerson ? -80f : minPitch, highest = firstPerson ? 80f : maxPitch;

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 look = GameInput.Look;
                if (cam != null && baseFov > 0f) look *= cam.fieldOfView / baseFov;     // steadier when zoomed in
                yaw += look.x * sensitivity;
                pitch = Mathf.Clamp(pitch - look.y * sensitivity, lowest, highest);
            }
            // The right stick turns at a steady rate, whether or not the mouse is captured
            Vector2 stick = GameInput.LookStick * (stickSpeed * Time.deltaTime * (cam != null && baseFov > 0f ? cam.fieldOfView / baseFov : 1f));
            yaw += stick.x;
            pitch = Mathf.Clamp(pitch - stick.y * 0.65f, lowest, highest);
            if (!firstPerson) distance = Mathf.Clamp(distance - GameInput.Zoom * 0.5f, minDistance, maxDistance);

            // Recoil pushes the aim up and decays away
            float kick = recoil * Mathf.Min(1f, 30f * Time.deltaTime);
            recoil -= kick;
            pitch = Mathf.Clamp(pitch - kick, lowest, highest);

            float dt = Time.deltaTime;
            aimBlend = Mathf.MoveTowards(aimBlend, aiming > 0 ? 1f : 0f, dt * 5f);
            zoomBlend = Mathf.MoveTowards(zoomBlend, aiming > 1 ? 1f : 0f, dt * 6f);
            if (cam != null && baseFov > 0f) cam.fieldOfView = Mathf.Lerp(baseFov, baseFov - aimZoom, zoomBlend);

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Looking = tilt * rot;
            if (firstPerson)
            {
                // Turn the body and raise the gun now, before they're posed. FirstPersonView then finds the eyes
                if (walker.isActiveAndEnabled) walker.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                man.aimPitch = pitch;
                return;
            }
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
