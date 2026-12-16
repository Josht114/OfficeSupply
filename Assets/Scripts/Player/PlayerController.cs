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
            float targetSpeed = Running ? runSpeed : walkSpeed;
            planarVelocity = Vector3.MoveTowards(planarVelocity, wish * targetSpeed, acceleration * dt);

            if (wish.sqrMagnitude > 0.001f)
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
    }
}
