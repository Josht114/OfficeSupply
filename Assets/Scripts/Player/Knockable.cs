using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// A prop that stands still until something hits it hard enough (a car, another knocked prop, the player for light
    /// things, a bullet), then turns into a free physics object: cars get shunted, street lights topple, bins and
    /// benches go flying. Until then its rigidbody is kinematic, so hundreds of them cost next to nothing.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Knockable : MonoBehaviour
    {
        /// <summary>Impact speed (m/s) needed to knock it loose.</summary>
        public float breakSpeed = 2f;
        /// <summary>True for cars: anyone can get in and drive them.</summary>
        public bool isCar;

        public bool Released { get; private set; }
        public float Mass => rb != null ? rb.mass : GetComponent<Rigidbody>().mass;

        Rigidbody rb;
        BoxCollider footprint;

        /// <summary>Makes <paramref name="go"/> knockable (kinematic until hit) with the given mass.</summary>
        public static Knockable Attach(GameObject go, float mass, float breakSpeed, bool isCar = false)
        {
            var body = go.AddComponent<Rigidbody>();
            body.mass = mass;
            body.isKinematic = true;
            body.useGravity = true;
            body.linearDamping = isCar ? 0.6f : 0.2f;
            body.angularDamping = isCar ? 1.5f : 0.4f;
            var k = go.AddComponent<Knockable>();
            k.breakSpeed = breakSpeed;
            k.isCar = isCar;
            return k;
        }

        void Awake() => rb = GetComponent<Rigidbody>();

        /// <summary>By this player or another one.</summary>
        public bool BeingDriven
        {
            get
            {
                var vehicle = GetComponent<Vehicle>();
                return vehicle != null && (vehicle.Driving || vehicle.Puppeted);
            }
        }

        /// <summary>Frees it and gives it an impulse (N·s) at a point.</summary>
        public void Release(Vector3 impulse, Vector3 point)
        {
            if (BeingDriven) return;                         // the player's vehicle isn't knocked about by what it hits
            if (!Released)
            {
                Released = true;
                AddFootprint();
                rb.isKinematic = false;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.WakeUp();
            }
            rb.AddForceAtPosition(impulse, point, ForceMode.Impulse);
        }

        /// <summary>Puts it back to standing still (a car that has just been parked by the player).</summary>
        public void Settle()
        {
            Released = false;
            if (footprint != null) { Destroy(footprint); footprint = null; }
        }

        /// <summary>
        /// Props whose colliders stop short of the ground (car bodies sit above their wheels, bench seats above their
        /// legs) get a box round everything they draw, so once loose they rest on the ground instead of sinking.
        /// </summary>
        void AddFootprint()
        {
            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            bool any = false;
            Bounds local = default;
            foreach (var r in renderers)
            {
                var b = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = transform.InverseTransformPoint(r.transform.TransformPoint(corner));
                    if (!any) { local = new Bounds(p, Vector3.zero); any = true; }
                    else local.Encapsulate(p);
                }
            }
            float lowest = float.MaxValue;
            foreach (var c in GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || !c.enabled) continue;
                var b = c.bounds;
                lowest = Mathf.Min(lowest, transform.InverseTransformPoint(b.min).y);
            }
            if (lowest < local.min.y + 0.1f) return;          // it already stands on its own colliders
            footprint = gameObject.AddComponent<BoxCollider>();
            footprint.center = local.center;
            footprint.size = local.size;
        }

        void OnCollisionEnter(Collision c)
        {
            if (Released || BeingDriven || c.rigidbody == null || c.rigidbody.isKinematic) return;
            var driven = c.rigidbody.GetComponent<Vehicle>();
            if (driven != null && driven.Driving) return;    // the vehicle being driven handles its own impacts
            Vector3 v = c.rigidbody.linearVelocity;
            if (c.relativeVelocity.magnitude > v.magnitude) v = c.relativeVelocity;
            if (Vector3.Dot(v, transform.position - c.rigidbody.position) < 0f) v = -v;
            if (v.magnitude < breakSpeed) return;
            float share = c.rigidbody.mass / (c.rigidbody.mass + Mass);
            Release(v * share * Mass * 0.8f, c.GetContact(0).point);
        }
    }
}
