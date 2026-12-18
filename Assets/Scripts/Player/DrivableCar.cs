using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// Driving for any car (added by <see cref="VehicleControl"/> when the player gets in): W/S throttle and reverse,
    /// A/D steer, Space handbrake. Arcade handling: the car keeps to the ground with a downward ray (so it rides kerbs
    /// and ramps), turns about its own axis, and is stopped by walls, fences and roadblocks through its body colliders.
    /// Knockable things it hits (parked cars, street lights, benches, bins) are knocked loose and take a share of its
    /// momentum; the car keeps the rest.
    /// </summary>
    public class DrivableCar : Vehicle
    {
        public float maxSpeed = 18f, maxReverse = 6f, acceleration = 6f, braking = 14f, drag = 1.5f;
        public float steerRate = 70f;           // degrees a second at speed

        Transform[] wheels;
        Light[] headlights;

        protected override void Awake()
        {
            base.Awake();
            var list = new System.Collections.Generic.List<Transform>();
            foreach (var t in GetComponentsInChildren<Transform>())
                if (t.name == "Tyre" || t.name == "Hub") list.Add(t);
            wheels = list.ToArray();

            headlights = new Light[2];
            for (int i = 0; i < 2; i++)
            {
                var lightGo = new GameObject("Headlight");
                lightGo.transform.SetParent(transform, false);
                lightGo.transform.localPosition = new Vector3(i == 0 ? -0.6f : 0.6f, 0.7f, 2.2f);
                lightGo.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Spot;
                l.range = 30f;
                l.spotAngle = 55f;
                l.intensity = 1.6f;
                l.color = new Color(1f, 0.95f, 0.82f);
                l.enabled = false;
                headlights[i] = l;
            }
        }

        /// <summary>Takes control: stands the car upright on the ground (it may have been knocked about) and frees it.</summary>
        public override void StartDriving()
        {
            Driving = true;
            Shapes.SetLayerRecursive(gameObject, 2);    // its own ground ray and the camera look past it
            StandUp();

            rb.isKinematic = false;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            speed = 0f;
            foreach (var l in headlights) l.enabled = true;
        }

        /// <summary>Parks it where it is: still again, and knockable by other cars.</summary>
        public override void StopDriving()
        {
            Driving = false;
            speed = 0f;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
            rb.useGravity = true;
            rb.constraints = RigidbodyConstraints.None;
            Shapes.SetLayerRecursive(gameObject, 0);
            foreach (var l in headlights) l.enabled = false;
        }

        public override void StartPuppet()
        {
            base.StartPuppet();
            foreach (var l in headlights) l.enabled = true;
        }

        public override void StopPuppet()
        {
            base.StopPuppet();
            foreach (var l in headlights) l.enabled = false;
        }

        void Update()
        {
            // Spin the wheels with the car's speed
            if ((Driving || Puppeted) && Mathf.Abs(speed) > 0.01f)
            {
                float deg = speed / 0.33f * Mathf.Rad2Deg * Time.deltaTime;
                foreach (var w in wheels) w.RotateAround(w.position, transform.right, deg);
            }
        }

        void FixedUpdate()
        {
            if (!Driving) return;
            float dt = Time.fixedDeltaTime;
            Vector2 input = GameInput.Drive;
            bool handbrake = GameInput.Brake;

            // Speed along the nose, after whatever the last physics step (and any crash) did to it; when we have just
            // knocked something loose, carry on with what the impact left us instead
            speed = carry ? speed : Vector3.Dot(rb.linearVelocity, transform.forward);
            carry = false;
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
            float vy;
            Vector3 origin = rb.position + Vector3.up * 1.0f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 4f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore))
                vy = Mathf.Clamp((hit.point.y - rb.position.y) / dt, -8f, 8f);
            else
                vy = -9.8f;                       // off the edge of the world: fall
            Vector3 forward = Quaternion.Euler(0f, rb.rotation.eulerAngles.y, 0f) * Vector3.forward;
            rb.linearVelocity = forward * speed + Vector3.up * vy;
            rb.angularVelocity = Vector3.zero;
            lastSpeed = speed;
            lastVelocity = rb.linearVelocity;
        }

        void OnCollisionEnter(Collision c)
        {
            if (Driving) Shunt(c, float.MaxValue);
        }
    }
}
