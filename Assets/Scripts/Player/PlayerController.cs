using UnityEngine;

namespace OfficeSupply
{
    /// <summary>Camera-relative third-person movement: walk, run, jump, and fly with the <see cref="Jetpack"/>.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Transform cameraTransform;
        public float walkSpeed = 2.2f;
        public float runSpeed = 5f;
        public float acceleration = 12f;
        public float turnSpeed = 12f;
        public float jumpHeight = 0.9f;
        public float gravity = -20f;
        public float flySpeed = 9f, climbSpeed = 7f;
        /// <summary>Face where the camera looks and walk sideways (while the gun is out).</summary>
        public bool faceCamera;
        /// <summary>Seeing through the player's eyes: always turned exactly the way the camera looks.</summary>
        [System.NonSerialized] public bool firstPerson;
        public float pushPower = 2.5f;

        public float CurrentSpeed { get; private set; }
        public bool Grounded { get; private set; }
        public bool Running { get; private set; }

        CharacterController cc;
        Vector3 planarVelocity;
        float verticalVelocity;
        Vector3 groundNormal = Vector3.up;
        Jetpack jetpack;
        float airTime;

        public Jetpack Pack => jetpack;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            jetpack = GetComponent<Jetpack>();
            if (jetpack == null) jetpack = gameObject.AddComponent<Jetpack>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        void OnDisable()
        {
            planarVelocity = Vector3.zero;      // getting into a vehicle: no leftover motion when we step out
            verticalVelocity = CurrentSpeed = 0f;
            if (jetpack != null) jetpack.Stop();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector2 input = Vector2.ClampMagnitude(GameInput.Move, 1f);

            Vector3 forward = Vector3.forward, right = Vector3.right;
            if (cameraTransform != null)
            {
                forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            }
            Vector3 wish = forward * input.y + right * input.x;

            Running = GameInput.Run && wish.sqrMagnitude > 0.01f && !(faceCamera && GameInput.AimHeld);      // aiming in slows to a walk
            float targetSpeed = jetpack.Worn && airTime > 0.25f ? flySpeed : Running ? runSpeed : walkSpeed;
            planarVelocity = Vector3.MoveTowards(planarVelocity, wish * targetSpeed, acceleration * dt);

            if (firstPerson) transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            else if (faceCamera)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward, Vector3.up), 1f - Mathf.Exp(-20f * dt));
            else if (wish.sqrMagnitude > 0.001f)
            {
                var targetRot = Quaternion.LookRotation(wish, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-turnSpeed * dt));
            }

            Grounded = cc.isGrounded;
            if (Grounded && verticalVelocity < -3f && airTime > 0.1f && Health.Instance != null)
            {
                Health.Instance.Landed(-verticalVelocity);
                if (!enabled) return;                   // that was the end of them
            }
            // Pressed down harder on slopes, so walking down the snow doesn't turn into a string of little falls
            if (Grounded && verticalVelocity < 0f)
                verticalVelocity = -2f - planarVelocity.magnitude * Mathf.Min(1.2f, Mathf.Sqrt(1f - groundNormal.y * groundNormal.y) / Mathf.Max(0.3f, groundNormal.y));
            if (Grounded && GameInput.JumpPressed) verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            airTime = Grounded ? 0f : airTime + dt;
            // The first moment of a jump is just a jump; keep holding and the jetpack takes over
            if (jetpack.Tick(Grounded, airTime > 0.25f && GameInput.Brake, dt)) verticalVelocity = Mathf.MoveTowards(verticalVelocity, climbSpeed, 34f * dt);
            else verticalVelocity += gravity * dt;

            var touched = cc.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);
            if ((touched & CollisionFlags.Above) != 0) verticalVelocity = Mathf.Min(verticalVelocity, 0f);

            Vector3 v = cc.velocity;
            v.y = 0f;
            CurrentSpeed = v.magnitude;

            // Safety net: if we ever fall out of the level, pop back to spawn.
            if (transform.position.y < -10f)
            {
                cc.enabled = false;
                transform.position = OfficeBuilder.SpawnPoint;
                cc.enabled = true;
                verticalVelocity = 0f;
            }
        }

        /// <summary>Knocked by something: adds to the speed we're moving at.</summary>
        public void Shove(Vector3 speed)
        {
            if (!isActiveAndEnabled) return;
            planarVelocity += new Vector3(speed.x, 0f, speed.z);
            if (speed.y > 0f) verticalVelocity = Mathf.Max(verticalVelocity, speed.y);
        }

        /// <summary>Walking into things: light props get knocked loose, loose things get pushed.</summary>
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y > 0.5f) groundNormal = hit.normal;
            if (hit.moveDirection.y < -0.3f || CurrentSpeed < 0.5f) return;   // standing on it, or barely moving
            Vector3 push = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z) * CurrentSpeed;
            var k = hit.collider.GetComponentInParent<Knockable>();
            if (k != null && !k.Released)
            {
                if (k.Mass <= 60f && CurrentSpeed >= k.breakSpeed) k.Release(push * k.Mass * 0.4f, hit.point);
                return;
            }
            var body = hit.collider.attachedRigidbody;
            if (body != null && !body.isKinematic)
                body.AddForceAtPosition(push * pushPower * Mathf.Min(body.mass, 80f) * Time.deltaTime * 10f, hit.point, ForceMode.Force);
        }
    }
}
