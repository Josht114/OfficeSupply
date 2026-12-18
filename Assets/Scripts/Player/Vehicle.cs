using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// Anything the player can get on or into with E (see <see cref="VehicleControl"/>): cars, and the skateboards,
    /// scooters, bikes and snowboards of <see cref="Rideable"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public abstract class Vehicle : MonoBehaviour
    {
        public bool Driving { get; protected set; }
        /// <summary>Metres a second along the nose; negative in reverse.</summary>
        public float Speed => speed;
        /// <summary>-1 to 1, for showing it turning.</summary>
        public virtual float Steering => 0f;
        /// <summary>Another player is using it, so it just goes where they say.</summary>
        public bool Puppeted { get; private set; }

        protected Rigidbody rb;
        protected Knockable knockable;
        protected float speed;
        protected bool carry;           // keep `speed` as it is for the next step, whatever the crash did to the body
        protected float lastSpeed;
        protected Vector3 lastVelocity;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody>();
            knockable = GetComponent<Knockable>();
        }

        public abstract void StartDriving();
        public abstract void StopDriving();

        public virtual void StartPuppet()
        {
            if (knockable != null) knockable.Settle();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.None;         // it's placed every frame instead
            Puppeted = true;
        }

        public virtual void Puppet(Vector3 position, Quaternion rotation, float atSpeed, float steering)
        {
            transform.SetPositionAndRotation(position, rotation);
            speed = atSpeed;
        }

        public virtual void StopPuppet()
        {
            Puppeted = false;
            speed = 0f;
        }

        /// <summary>Stands it upright on whatever is below it (it may have been knocked about).</summary>
        protected void StandUp()
        {
            if (knockable != null) knockable.Settle();
            float yaw = transform.eulerAngles.y;
            Vector3 pos = transform.position;
            if (Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 6f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore)
                && !hit.collider.transform.IsChildOf(transform))
                pos.y = hit.point.y;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        }

        /// <summary>
        /// What happens when we run into a prop: things up to <paramref name="heaviest"/> kg are knocked loose and take a
        /// share of our momentum, loose things are shoved along, and we keep the rest of our speed.
        /// </summary>
        protected void Shunt(Collision c, float heaviest)
        {
            var k = c.collider.GetComponentInParent<Knockable>();
            if (k == null)
            {
                // Walls, windows, fences and furniture: go through them if we're fast and heavy enough
                if (Destruction.Instance != null && Destruction.Instance.Ram(c, lastVelocity, transform.position, heaviest > 1000f))
                {
                    speed = lastSpeed * 0.75f;
                    carry = true;
                }
                return;
            }
            if (k.gameObject == gameObject || k.BeingDriven) return;
            Vector3 v = lastVelocity;
            v.y = 0f;
            Vector3 point = c.GetContact(0).point;
            float share = rb.mass / (rb.mass + k.Mass);
            if (k.Released)
            {
                // Already loose: shove it along and lose a little speed
                c.collider.attachedRigidbody.AddForceAtPosition(v * share * k.Mass * 0.5f, point, ForceMode.Impulse);
                speed = lastSpeed * Mathf.Lerp(1f, share, 0.5f);
                carry = true;
                return;
            }
            if (v.magnitude < k.breakSpeed || k.Mass > heaviest) return;      // it stays put and stops us
            // Push at bumper height so tall things (street lights) topple rather than slide
            k.Release(v * share * k.Mass * 0.9f, new Vector3(point.x, transform.position.y + 0.6f, point.z));
            speed = lastSpeed * Mathf.Lerp(1f, share, 0.7f);
            carry = true;
        }
    }
}
