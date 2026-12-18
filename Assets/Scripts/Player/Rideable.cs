using System.Collections.Generic;
using UnityEngine;

namespace OfficeSupply
{
    public enum RideKind { Skateboard, Scooter, Bike, Snowboard }

    /// <summary>
    /// Things the player rides in plain view: skateboard, electric scooter, electric bike, snowboard (built by
    /// <see cref="RideableBuilder"/>). It follows the ground with a downward ray and tilts to match it, so ramps, the
    /// half pipe and the snow slope all work: gravity speeds it up downhill and slows it uphill, and it takes off when
    /// the ground drops away. Boards do tricks (<see cref="SkateTricks"/>); the scooter and the bike have motors and use Space as a brake.
    /// </summary>
    public class Rideable : Vehicle
    {
        public RideKind kind;
        public string label = "skateboard";
        public float maxSpeed = 8f, maxReverse, acceleration = 4f, braking = 9f, drag = 0.4f, airDrag = 0.01f;
        public float topSpeed = 14f;            // limit downhill
        public float slope = 1f;                // how much of gravity's pull along a slope it feels
        public float steerRate = 100f;
        public float bodyLength;                // length of the frame that bumps into things (0 for boards)
        public Transform mount;                 // where the rider stands or sits
        public Transform leanPart, steerPart, crank;
        public Transform[] wheels;
        public float wheelRadius = 0.33f;

        public bool IsBoard => kind == RideKind.Skateboard || kind == RideKind.Snowboard;
        /// <summary>Angle of the bike's cranks, in degrees.</summary>
        public float CrankAngle { get; private set; }
        /// <summary>How a board and its rider are posed (nothing for the scooter and the bike, or before it's first ridden).</summary>
        public BoardStance Stance { get; private set; }
        public bool Airborne => Driving && !grounded;

        const float Gravity = 9.81f, AirGravity = 14f;

        Collider[] parts;
        readonly List<Collider> riding = new List<Collider>();
        float yaw, steer, ownMass, wheelAngle;
        bool grounded;
        float pop, airTime;                     // speed of a jump that's been asked for; seconds since taking off
        SkateTricks tricks;
        Vector3 lastForward = Vector3.forward, up = Vector3.up;

        public override void StartDriving()
        {
            Shapes.SetLayerRecursive(gameObject, 2);            // the ground ray and the camera look past it
            StandUp();
            Driving = true;
            parts = GetComponentsInChildren<Collider>();
            foreach (var c in parts) c.enabled = false;        // the ray finds the ground; these would catch on kerbs
            AddRiderColliders();

            yaw = transform.eulerAngles.y;
            lastForward = transform.forward;
            up = Vector3.up;
            speed = 0f;
            carry = grounded = true;
            pop = airTime = 0f;
            ownMass = rb.mass;
            if (IsBoard)
            {
                TakeStance();
                tricks = gameObject.AddComponent<SkateTricks>();
                tricks.Begin(this, Stance);
            }
            rb.mass = ownMass + 80f;
            rb.isKinematic = false;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.linearVelocity = rb.angularVelocity = Vector3.zero;
        }

        void TakeStance()
        {
            if (Stance == null) Stance = new BoardStance(leanPart, mount);
            Stance.Reset();
        }

        /// <summary>Jumps on the next physics step, at this many metres a second.</summary>
        public void Pop(float power) => pop = power;

        public override void StartPuppet()
        {
            base.StartPuppet();
            if (IsBoard) TakeStance();
        }

        void AddRiderColliders()
        {
            var slippery = new PhysicsMaterial("Rider")
            {
                dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum, bounciness = 0f,
            };
            var body = gameObject.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 1.1f, 0f);
            body.radius = 0.25f;
            body.height = 1.4f;                                 // clear of the ground, so kerbs pass under it
            riding.Add(body);
            if (bodyLength > 0f)
            {
                var frame = gameObject.AddComponent<CapsuleCollider>();
                frame.direction = 2;
                frame.center = new Vector3(0f, 0.62f, 0f);
                frame.radius = 0.2f;
                frame.height = bodyLength;
                riding.Add(frame);
            }
            foreach (var c in riding) c.sharedMaterial = slippery;
        }

        public override float Steering => steer;

        public override void Puppet(Vector3 position, Quaternion rotation, float atSpeed, float steering)
        {
            base.Puppet(position, rotation, atSpeed, steering);
            steer = steering;
        }

        public override void StopPuppet()
        {
            base.StopPuppet();
            steer = 0f;
            if (Stance != null) Stance.Reset();
            else if (leanPart != null) leanPart.localRotation = Quaternion.identity;
        }

        public override void StopDriving()
        {
            Driving = false;
            speed = steer = 0f;
            rb.linearVelocity = rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
            rb.useGravity = true;
            rb.constraints = RigidbodyConstraints.None;
            rb.mass = ownMass;
            foreach (var c in riding) Destroy(c);
            riding.Clear();
            foreach (var c in parts) if (c != null) c.enabled = true;
            if (tricks != null) tricks.End();
            tricks = null;
            if (Stance != null) Stance.Reset();
            else if (leanPart != null) leanPart.localRotation = Quaternion.identity;
            // Left in mid-air: set it down
            if (Physics.Raycast(transform.position + Vector3.up, Vector3.down, out RaycastHit hit, 20f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore))
                transform.position = hit.point;
            Shapes.SetLayerRecursive(gameObject, 0);
        }

        void Update()
        {
            if (!Driving && !Puppeted) return;
            bool pedalling = speed > 0.5f;
            if (Driving)
            {
                steer = Mathf.MoveTowards(steer, GameInput.Drive.x, Time.deltaTime * 5f);
                pedalling = GameInput.Drive.y > 0.1f && speed > 0.1f;
            }
            float lean = Mathf.Clamp01(Mathf.Abs(speed) / 5f) * (IsBoard ? 12f : 16f);
            float roll = -steer * lean * Mathf.Sign(speed);
            if (Stance != null) Stance.Update(Time.deltaTime, roll);
            else if (leanPart != null) leanPart.localRotation = Quaternion.Euler(0f, 0f, roll);
            if (steerPart != null) steerPart.localRotation = Quaternion.Euler(0f, steer * Mathf.Lerp(30f, 8f, Mathf.Abs(speed) / 8f), 0f);

            wheelAngle = Mathf.Repeat(wheelAngle + speed / wheelRadius * Mathf.Rad2Deg * Time.deltaTime, 360f);
            if (wheels != null) foreach (var w in wheels) w.localRotation = Quaternion.Euler(wheelAngle, 0f, 0f);
            if (pedalling)
                CrankAngle = Mathf.Repeat(CrankAngle + Mathf.Lerp(150f, 420f, speed / maxSpeed) * Time.deltaTime, 360f);
            if (crank != null) crank.localRotation = Quaternion.Euler(CrankAngle, 0f, 0f);
        }

        void FixedUpdate()
        {
            if (!Driving) return;
            float dt = Time.fixedDeltaTime;
            Vector2 input = GameInput.Drive;
            Vector3 pos = rb.position, vel = rb.linearVelocity;
            bool fallen = tricks != null && tricks.Bailed;
            if (fallen || tricks != null && tricks.InManual) input.y = 0f;
            if (fallen) input.x = 0f;

            if (pos.y < -10f)                                   // fell out of the world
            {
                rb.position = OfficeBuilder.SpawnPoint + new Vector3(0f, 0.1f, -4.5f);
                speed = 0f;
                carry = true;
                vel = Vector3.zero;
                pos = rb.position;
            }

            if (!grounded && tricks != null && (tricks.Grinding || tricks.Catch(pos, vel, ref yaw)))
            {
                if (pop > 0f) { vel = tricks.JumpOff(pop); airTime = 0f; }
                else if (!tricks.Slide(pos, vel, dt, out vel)) airTime = 0f;
                pop = 0f;
                up = Vector3.Slerp(up, Vector3.up, 1f - Mathf.Exp(-16f * dt));
                speed = tricks.GrindSpeed;
                Place(Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, vel);
                return;
            }

            // When grounded, look a little below the wheels so going downhill or off a kerb doesn't count as a jump
            float below = grounded ? 0.4f : Mathf.Max(0.02f, -vel.y * dt);
            bool ground = Physics.Raycast(pos + Vector3.up, Vector3.down, out RaycastHit hit, 1f + below, Shapes.SolidLayers, QueryTriggerInteraction.Ignore);
            Vector3 heading = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

            float steepest = tricks != null ? 0.12f : 0.3f;      // how close to upright a surface can be and still be ridden down
            if (grounded)
            {
                // Speed along the nose after whatever the last physics step (and any crash) did to it
                Vector2 was = new Vector2(lastForward.x, lastForward.z);
                if (!carry && was.sqrMagnitude > 0.04f)
                    speed = Vector2.Dot(new Vector2(vel.x, vel.z), was) / was.sqrMagnitude;
                carry = false;

                if (!ground) TakeOff(lastForward * speed);
                else if (hit.normal.y < 0.3f && (tricks == null || speed * lastForward.y > 0f))
                {
                    float climb = speed * lastForward.y;
                    if (tricks == null || climb < 2f || hit.collider.name != "QuarterPipe") speed *= -0.3f;     // too steep to ride: roll back
                    else
                    {
                        // Off the top of the half pipe: straight up with a boost, coming down just inside the wall
                        Vector3 inward = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized, v = lastForward * speed;
                        v.y = 0f;
                        TakeOff(v - inward * Vector3.Dot(v, inward) + inward * 0.35f + Vector3.up * Mathf.Min(climb * 1.5f, 7.5f));
                    }
                }
                else
                {
                    Vector3 next = Vector3.ProjectOnPlane(heading, hit.normal).normalized;
                    float climbing = speed * lastForward.y;
                    if (climbing > 1.5f && climbing - speed * next.y > 1.5f) TakeOff(lastForward * speed);     // over the lip of a ramp
                    else if (pop > 0f && !fallen) TakeOff(next * speed + Vector3.up * pop);
                }
            }
            else if (ground && vel.y <= 0.5f && hit.normal.y >= steepest)
            {
                grounded = true;                                // landed: keep whatever runs along the ground
                if (tricks != null) heading = Touchdown(vel, hit.normal, heading);
                speed = Vector3.Dot(vel, Vector3.ProjectOnPlane(heading, hit.normal).normalized);
            }
            pop = 0f;

            // Steering grows with speed and flips in reverse; boards can also be turned on the spot, or spun in the air
            float grip = Mathf.Clamp01(Mathf.Abs(speed) / 2.5f);
            if (IsBoard) grip = Mathf.Max(grip, grounded ? 0.4f : 1.6f);
            float turn = input.x * steerRate * grip * (speed < -0.2f && grounded ? -1f : 1f) * dt;
            if (!grounded && tricks != null)
            {
                airTime += dt;
                if (airTime > 0.12f && !fallen) turn = input.x * 330f * dt;         // a proper spin, not just a wobble off a kerb
                else if (airTime <= 0.12f) turn = input.x * steerRate * dt;
                tricks.Spun(turn);
                if (Mathf.Abs(input.x) < 0.2f && vel.y < 0f) turn = Straighten(vel, 200f * dt);
            }
            yaw += turn;
            heading = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

            if (grounded)
            {
                Vector3 normal = hit.normal.y >= steepest ? hit.normal : up;
                Vector3 forward = Vector3.ProjectOnPlane(heading, normal).normalized;
                Push(input, hit.collider, forward, dt);
                if (fallen) speed = Mathf.MoveTowards(speed, 0f, 9f * dt);
                // Along the ground, plus whatever brings the wheels back onto it
                vel = forward * speed + Vector3.up * Mathf.Clamp((hit.point.y - pos.y) / dt, -6f, 6f);
                lastForward = forward;
                up = Vector3.Slerp(up, normal, 1f - Mathf.Exp(-16f * dt));
            }
            else
            {
                vel.y -= AirGravity * dt;
                up = Vector3.Slerp(up, Vector3.up, 1f - Mathf.Exp(-3f * dt));
            }
            Place(heading, vel);

            void TakeOff(Vector3 velocity)
            {
                grounded = false;
                airTime = 0f;
                vel = velocity;
                if (tricks != null) tricks.TookOff();
            }
        }

        void Place(Vector3 heading, Vector3 velocity)
        {
            rb.MoveRotation(Quaternion.LookRotation(Vector3.ProjectOnPlane(heading, up).normalized, up));
            rb.linearVelocity = velocity;
            lastSpeed = speed;
            lastVelocity = velocity;
        }

        /// <summary>A board coming down: tells the tricks how straight it landed, and lines it up with where it's going.</summary>
        Vector3 Touchdown(Vector3 velocity, Vector3 normal, Vector3 heading)
        {
            Vector3 along = Vector3.ProjectOnPlane(velocity, normal);
            float off = 0f;
            bool moving = along.magnitude > 2.5f;
            if (moving)
            {
                float angle = Vector3.Angle(Vector3.ProjectOnPlane(heading, normal), along);
                if (angle > 90f) along = -along;                // landing backwards is fine
                off = Mathf.Min(angle, 180f - angle);
            }
            tricks.Landed(off);
            if (moving && !tricks.Bailed && new Vector2(along.x, along.z).sqrMagnitude > 0.01f) yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
            return Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        }

        /// <summary>A helping hand: how far to turn this step to be pointing along the way we're falling, forwards or backwards.</summary>
        float Straighten(Vector3 velocity, float most)
        {
            if (new Vector2(velocity.x, velocity.z).magnitude < 2.5f) return 0f;
            float off = Mathf.DeltaAngle(yaw, Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg);
            if (Mathf.Abs(off) > 90f) off -= 180f * Mathf.Sign(off);
            return Mathf.Clamp(off, -most, most);
        }

        /// <summary>The rider's input, the pull of the slope and the drag of the surface.</summary>
        void Push(Vector2 input, Collider surface, Vector3 forward, float dt)
        {
            float limit = maxSpeed, pull = acceleration, resist = drag;
            if (kind == RideKind.Snowboard)
            {
                bool snow = surface.name == "Slope" || surface.name == "RunOut";
                if (!snow) { limit = 1.3f; resist = 3f; pull = 5f; }                // shuffling along off the snow
                else if (surface.name == "RunOut" && Mathf.Abs(speed) > 2f) resist = 10f;   // deep snow at the bottom
            }

            if (IsBoard)
            {
                // W pushes off in whichever direction it's rolling, S drags a foot
                float way = speed < -0.4f ? -1f : 1f;
                if (input.y > 0.1f && Mathf.Abs(speed) < limit) speed += way * pull * input.y * dt;
                else if (input.y < -0.1f) speed = Mathf.MoveTowards(speed, 0f, braking * dt);
                if (input.y <= 0.1f || Mathf.Abs(speed) > limit) speed = Mathf.MoveTowards(speed, 0f, resist * dt);
            }
            else if (GameInput.Brake) speed = Mathf.MoveTowards(speed, 0f, braking * 1.4f * dt);
            else if (input.y > 0.1f) { if (speed < limit) speed += (speed < -0.1f ? braking : pull) * input.y * dt; }
            else if (input.y < -0.1f) { if (speed > -maxReverse) speed += (speed > 0.1f ? braking : pull * 0.5f) * input.y * dt; }
            else speed = Mathf.MoveTowards(speed, 0f, resist * dt);

            speed -= Gravity * forward.y * slope * dt;
            speed -= airDrag * speed * Mathf.Abs(speed) * dt;
            speed = Mathf.Clamp(speed, -topSpeed, topSpeed);
        }

        void OnCollisionEnter(Collision c)
        {
            if (Driving) Shunt(c, 60f);      // bins and benches go flying; cars and lampposts don't
        }
    }
}
