using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// A car the player can get into (E), drive (W/S throttle and reverse, A/D steer, Space handbrake) and get out of (E).
    /// Arcade handling: the car keeps to the ground with a downward ray (so it rides kerbs and ramps), turns about its
    /// own axis and is stopped by walls, fences and roadblocks through its body colliders, which sit clear of the ground.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class DrivableCar : MonoBehaviour
    {
        public GameObject player;
        public ThirdPersonCamera followCamera;
        public float maxSpeed = 18f, maxReverse = 6f, acceleration = 6f, braking = 14f, drag = 1.5f;
        public float steerRate = 70f;           // degrees a second at speed
        public float enterDistance = 3.5f;

        public bool Driving { get; private set; }

        Rigidbody rb;
        float speed;
        Transform[] wheels;
        Light[] headlights;
        float savedDistance, savedPivot;
        GUIStyle style;

        /// <summary>Builds a drivable car (nose along +Z at <paramref name="yaw"/>) beside the given player and camera.</summary>
        public static DrivableCar Spawn(Vector3 pos, float yaw, Color colour, GameObject player, ThirdPersonCamera cam)
        {
            var root = new GameObject("Drivable Car");
            root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            Props.Car(root.transform, Vector3.zero, 0f, colour);
            Shapes.SetLayerRecursive(root, 2);   // the camera and ground rays look past it

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1200f;
            rb.useGravity = false;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            foreach (int s in new[] { -1, 1 })
            {
                var lightGo = new GameObject("Headlight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0.6f * s, 0.7f, 2.2f);
                lightGo.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Spot;
                l.range = 30f;
                l.spotAngle = 55f;
                l.intensity = 1.6f;
                l.color = new Color(1f, 0.95f, 0.82f);
                l.enabled = false;
            }

            var car = root.AddComponent<DrivableCar>();
            car.player = player;
            car.followCamera = cam;
            return car;
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            var list = new System.Collections.Generic.List<Transform>();
            foreach (var t in GetComponentsInChildren<Transform>())
                if (t.name == "Tyre" || t.name == "Hub") list.Add(t);
            wheels = list.ToArray();
            headlights = GetComponentsInChildren<Light>(true);
        }

        void Update()
        {
            if (player == null) return;
            if (GameInput.InteractPressed)
            {
                if (Driving) GetOut();
                else if (player.activeSelf && Vector3.Distance(player.transform.position, transform.position) < enterDistance) GetIn();
            }
            // Spin the wheels with the car's speed
            if (wheels != null && Mathf.Abs(speed) > 0.01f)
            {
                float deg = speed / 0.33f * Mathf.Rad2Deg * Time.deltaTime;
                foreach (var w in wheels) w.RotateAround(w.position, transform.right, deg);
            }
        }

        void FixedUpdate()
        {
            if (!Driving) return;
            float dt = Time.fixedDeltaTime;
            Vector2 input = GameInput.Move;
            bool handbrake = GameInput.Brake;

            // Speed along the nose, after whatever the last physics step (and any crash) did to it
            speed = Vector3.Dot(rb.linearVelocity, transform.forward);
            if (handbrake) speed = Mathf.MoveTowards(speed, 0f, braking * 1.5f * dt);
            else if (input.y > 0.1f) speed += (speed < -0.1f ? braking : acceleration) * input.y * dt;
            else if (input.y < -0.1f) speed += (speed > 0.1f ? braking : acceleration * 0.7f) * input.y * dt;
            else speed = Mathf.MoveTowards(speed, 0f, drag * dt);
            speed = Mathf.Clamp(speed, -maxReverse, maxSpeed);

            // Steering grows with speed and flips in reverse
            float grip = Mathf.Clamp01(Mathf.Abs(speed) / 4f) * Mathf.Sign(speed);
            float turn = input.x * steerRate * grip * dt;
            rb.MoveRotation(Quaternion.Euler(0f, rb.rotation.eulerAngles.y + turn, 0f));

            // Keep the wheels on the ground (or ramp) under the car
            float vy = 0f;
            Vector3 origin = rb.position + Vector3.up * 1.0f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 4f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                vy = Mathf.Clamp((hit.point.y - rb.position.y) / dt, -8f, 8f);
            else
                vy = -9.8f;                       // off the edge of the world: fall
            Vector3 forward = Quaternion.Euler(0f, rb.rotation.eulerAngles.y, 0f) * Vector3.forward;
            rb.linearVelocity = forward * speed + Vector3.up * vy;
            rb.angularVelocity = Vector3.zero;
        }

        void GetIn()
        {
            Driving = true;
            player.SetActive(false);
            rb.isKinematic = false;
            speed = 0f;
            foreach (var l in headlights) l.enabled = true;
            if (followCamera != null)
            {
                savedDistance = followCamera.distance;
                savedPivot = followCamera.pivotHeight;
                followCamera.target = transform;
                followCamera.maxDistance = Mathf.Max(followCamera.maxDistance, 12f);
                followCamera.distance = 7.5f;
                followCamera.pivotHeight = 1.4f;
            }
        }

        void GetOut()
        {
            // Step out on the driver's side (right), or the left if that's blocked
            Vector3 exit = transform.position + transform.right * 1.7f;
            if (Physics.CheckCapsule(exit + Vector3.up * 0.4f, exit + Vector3.up * 1.6f, 0.35f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                exit = transform.position - transform.right * 1.7f;
            if (Physics.Raycast(exit + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 5f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                exit.y = hit.point.y;

            Driving = false;
            speed = 0f;
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
            foreach (var l in headlights) l.enabled = false;

            player.transform.SetPositionAndRotation(exit + Vector3.up * 0.05f, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            player.SetActive(true);
            if (followCamera != null)
            {
                followCamera.target = player.transform;
                followCamera.distance = savedDistance;
                followCamera.pivotHeight = savedPivot;
            }
        }

        void OnGUI()
        {
            string text = null;
            if (Driving) text = $"{Mathf.Abs(speed) * 3.6f:0} km/h    W/S drive · A/D steer · Space brake · E get out";
            else if (player != null && player.activeSelf && Vector3.Distance(player.transform.position, transform.position) < enterDistance)
                text = "Press E to drive";
            if (text == null) return;
            if (style == null)
                style = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(12, 12, 8, 8) };
            var size = style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect((Screen.width - size.x) / 2f, Screen.height - size.y - 24f, size.x, size.y), text, style);
        }
    }
}
