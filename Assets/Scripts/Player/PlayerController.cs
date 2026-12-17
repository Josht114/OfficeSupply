using UnityEngine;

namespace OfficeSupply
{
    /// <summary>Camera-relative third-person movement: walk, run, jump.</summary>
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
        /// <summary>Face where the camera looks and walk sideways (while the gun is out).</summary>
        public bool faceCamera;
        public float pushPower = 2.5f;

        public float CurrentSpeed { get; private set; }
        public bool Grounded { get; private set; }
        public bool Running { get; private set; }

        CharacterController cc;
        Vector3 planarVelocity;
        float verticalVelocity;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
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

            Running = GameInput.Run && wish.sqrMagnitude > 0.01f;
            float targetSpeed = Running && !faceCamera ? runSpeed : walkSpeed;
            planarVelocity = Vector3.MoveTowards(planarVelocity, wish * targetSpeed, acceleration * dt);

            if (faceCamera)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward, Vector3.up), 1f - Mathf.Exp(-20f * dt));
            else if (wish.sqrMagnitude > 0.001f)
            {
                var targetRot = Quaternion.LookRotation(wish, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-turnSpeed * dt));
            }

            Grounded = cc.isGrounded;
            if (Grounded && verticalVelocity < 0f) verticalVelocity = -2f;
            if (Grounded && GameInput.JumpPressed) verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            verticalVelocity += gravity * dt;

            cc.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);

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

        /// <summary>Walking into things: light props get knocked loose, loose things get pushed.</summary>
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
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
