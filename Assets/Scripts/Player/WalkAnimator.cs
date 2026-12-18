using UnityEngine;

namespace OfficeSupply
{
    /// <summary>Procedural walk/run/jump/idle animation with knee and elbow bending.</summary>
    public class WalkAnimator : MonoBehaviour
    {
        public PlayerController controller;
        public Transform hips, torso, head;
        public Transform legL, legR, kneeL, kneeR;
        public Transform armL, armR, elbowL, elbowR;

        /// <summary>Hold a gun along the line of sight, pitched with the camera.</summary>
        public bool aiming;
        public HoldPose aimPose;
        public float aimPitch;
        public Transform foregrip;              // the left hand goes here on two-handed guns
        /// <summary>What we're standing or sitting on, if anything.</summary>
        public Rideable riding;
        /// <summary>For another player's character, which has no controller here: what they reported.</summary>
        public float remoteSpeed;
        public bool remoteGrounded = true;
        /// <summary>Set for a ready-made body, whose ankles may be at a different height.</summary>
        public float ankleHeight = 0.09f;

        Transform ankleL, ankleR, wristR;
        float swingStart = -9f, swingSeconds = 1f;
        int swings;
        float phase, smoothSpeed, airBlend, hipsBaseY, aimBlend, twoHanded;

        void Start() => Refit();

        /// <summary>The skeleton has been resized, with the hips at standing height.</summary>
        public void Refit() { if (hips != null) hipsBaseY = hips.localPosition.y; }

        void LateUpdate()
        {
            if (hips == null) return;
            float speed = controller != null ? controller.CurrentSpeed : remoteSpeed;
            bool grounded = controller != null ? controller.Grounded : remoteGrounded;
            float dt = Time.deltaTime;
            Ankles(0f);
            if (wristR == null) wristR = elbowR.Find("Wrist");
            wristR.localRotation = Quaternion.identity;
            if (riding != null) { Ride(); return; }

            smoothSpeed = Mathf.Lerp(smoothSpeed, speed, 1f - Mathf.Exp(-10f * dt));
            airBlend = Mathf.MoveTowards(airBlend, grounded ? 0f : 1f, dt * 6f);

            float run01 = Mathf.Clamp01((smoothSpeed - 2.2f) / 2.8f); // 0 = walking, 1 = full sprint
            phase += dt * smoothSpeed * Mathf.Lerp(3f, 2.4f, run01);
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float amp = Mathf.Clamp(smoothSpeed * 11f, 0f, 42f);

            // Thighs swing in opposition. Positive X rotation moves the foot backward.
            float thighL = s * amp, thighR = -s * amp;
            // The knee flexes while that leg swings forward, more when running.
            float kneeGain = Mathf.Lerp(1.1f, 2.0f, run01);
            float kL = 4f + Mathf.Max(0f, -c) * amp * kneeGain;
            float kR = 4f + Mathf.Max(0f, c) * amp * kneeGain;

            // Arms swing opposite to the legs; the briefcase arm swings less.
            float armSwing = s * amp * 0.75f;
            float elbowBase = Mathf.Lerp(8f, 70f, run01);

            Quaternion qLegL = Quaternion.Euler(thighL, 0f, 0f);
            Quaternion qLegR = Quaternion.Euler(thighR, 0f, 0f);
            Quaternion qKneeL = Quaternion.Euler(kL, 0f, 0f);
            Quaternion qKneeR = Quaternion.Euler(kR, 0f, 0f);
            Quaternion qArmL = Quaternion.Euler(-armSwing, 0f, -8f);
            Quaternion qArmR = Quaternion.Euler(armSwing * 0.45f, 0f, 10f);
            Quaternion qElbL = Quaternion.Euler(-(elbowBase + Mathf.Max(0f, -s) * amp * 0.5f), 0f, 0f);
            Quaternion qElbR = Quaternion.Euler(-(5f + run01 * 20f), 0f, 0f);

            // Jump pose
            qLegL = Quaternion.Slerp(qLegL, Quaternion.Euler(-35f, 0f, 0f), airBlend);
            qLegR = Quaternion.Slerp(qLegR, Quaternion.Euler(10f, 0f, 0f), airBlend);
            qKneeL = Quaternion.Slerp(qKneeL, Quaternion.Euler(55f, 0f, 0f), airBlend);
            qKneeR = Quaternion.Slerp(qKneeR, Quaternion.Euler(35f, 0f, 0f), airBlend);
            qArmL = Quaternion.Slerp(qArmL, Quaternion.Euler(-25f, 0f, -35f), airBlend);
            qArmR = Quaternion.Slerp(qArmR, Quaternion.Euler(-10f, 0f, 25f), airBlend);
            qElbL = Quaternion.Slerp(qElbL, Quaternion.Euler(-45f, 0f, 0f), airBlend);

            legL.localRotation = qLegL;
            legR.localRotation = qLegR;
            if (kneeL != null) kneeL.localRotation = qKneeL;
            if (kneeR != null) kneeR.localRotation = qKneeR;
            armL.localRotation = qArmL;
            armR.localRotation = qArmR;
            if (elbowL != null) elbowL.localRotation = qElbL;
            if (elbowR != null) elbowR.localRotation = qElbR;

            // Bob twice per stride (lowest when legs are spread), breathe when idle.
            float move01 = Mathf.Clamp01(smoothSpeed / 2f);
            float bob = (Mathf.Abs(c) - 0.5f) * Mathf.Lerp(0.03f, 0.06f, run01) * move01;
            float breathe = Mathf.Sin(Time.time * 1.6f) * 0.004f * (1f - move01);
            hips.localPosition = new Vector3(0f, hipsBaseY + bob + breathe - airBlend * 0.04f, 0f);
            hips.localRotation = Quaternion.Euler(0f, -s * amp * 0.12f, s * amp * 0.05f);

            // Torso counter-rotates against the hips and leans into a run.
            float lean = Mathf.Lerp(2f, 10f, run01) * move01;
            torso.localRotation = Quaternion.Euler(lean, s * amp * 0.2f, -s * amp * 0.04f);
            if (head != null)
                head.localRotation = Quaternion.Euler(-lean * 0.7f + Mathf.Sin(Time.time * 0.7f) * 1.5f * (1f - move01),
                    -s * amp * 0.12f, 0f);

            Aim(dt);
        }

        // ------------------------------------------------------------------ guns
        void Aim(float dt)
        {
            aimBlend = Mathf.MoveTowards(aimBlend, aiming ? 1f : 0f, dt * 8f);
            bool melee = aimPose == HoldPose.Melee;
            bool both = aiming && !melee && aimPose != HoldPose.OneHand;
            twoHanded = Mathf.MoveTowards(twoHanded, both ? 1f : 0f, dt * 8f);
            if (aimBlend <= 0f) return;
            if (melee) { HoldAndSwing(); return; }

            // Two-handed guns turn the chest side on, which brings the left hand far enough forward
            const float turn = 45f;
            torso.localRotation *= Quaternion.Euler(0f, turn * twoHanded, 0f);
            if (head != null) head.localRotation = Quaternion.Euler(0f, -turn * twoHanded, 0f) * head.localRotation;

            // Upper arm and elbow always add up to 90 degrees, so the gun points where the camera does
            float bend = aimPose == HoldPose.OneHand ? 4f : aimPose == HoldPose.Shoulder ? 55f : 75f;
            var body = transform.rotation;
            armR.rotation = Quaternion.Slerp(armR.rotation, body * Quaternion.Euler(-(90f - bend) + aimPitch, 0f, 0f), aimBlend);
            elbowR.localRotation = Quaternion.Slerp(elbowR.localRotation, Quaternion.Euler(-bend, 0f, 0f), aimBlend);

            if (foregrip != null && both) Reach(armL, elbowL, foregrip.position, body * new Vector3(-0.5f, -1f, 0f), aimBlend * twoHanded);
        }

        /// <summary>Where the sword arm is: degrees round to the right, up from hanging, elbow and wrist bend, and the chest's turn.</summary>
        struct ArmPose
        {
            public float Round, Up, Elbow, Wrist, Chest;
            public ArmPose(float round, float up, float elbow, float wrist, float chest) { Round = round; Up = up; Elbow = elbow; Wrist = wrist; Chest = chest; }
            public static ArmPose Between(ArmPose a, ArmPose b, float t)
            {
                t = t * t * (3f - 2f * t);
                return new ArmPose(Mathf.Lerp(a.Round, b.Round, t), Mathf.Lerp(a.Up, b.Up, t), Mathf.Lerp(a.Elbow, b.Elbow, t), Mathf.Lerp(a.Wrist, b.Wrist, t), Mathf.Lerp(a.Chest, b.Chest, t));
            }
        }

        static readonly ArmPose Guard = new ArmPose(-5f, 22f, 62f, 8f, -8f);
        /// <summary>Across from the right, back from the left, then down from overhead.</summary>
        static readonly (ArmPose from, ArmPose to)[] Swings =
        {
            (new ArmPose(70f, 88f, 55f, 25f, 30f), new ArmPose(-50f, 66f, 12f, 72f, -32f)),
            (new ArmPose(-62f, 78f, 70f, 25f, -32f), new ArmPose(62f, 74f, 8f, 72f, 26f)),
            (new ArmPose(8f, 165f, 70f, 10f, 12f), new ArmPose(-10f, 50f, 8f, 62f, -12f)),
        };
        /// <summary>How far through a swing it hits.</summary>
        public const float SwingHitsAt = 0.42f;

        /// <summary>Swings whatever is in the hand, a different way each time.</summary>
        public void Swing(float seconds)
        {
            swingStart = Time.time;
            swingSeconds = seconds;
            swings++;
        }

        void HoldAndSwing()
        {
            float t = (Time.time - swingStart) / swingSeconds;
            var p = Guard;
            if (t < 1f)
            {
                var (from, to) = Swings[swings % Swings.Length];
                p = t < 0.28f ? ArmPose.Between(Guard, from, t / 0.28f) : t < 0.55f ? ArmPose.Between(from, to, (t - 0.28f) / 0.27f) : ArmPose.Between(to, Guard, (t - 0.55f) / 0.45f);
            }
            torso.localRotation *= Quaternion.Euler(0f, p.Chest * aimBlend, 0f);
            if (head != null) head.localRotation = Quaternion.Euler(0f, -p.Chest * aimBlend, 0f) * head.localRotation;
            var body = transform.rotation;
            float look = t < 1f ? aimPitch * 0.6f : 0f;         // swing at what we're looking at
            armR.rotation = Quaternion.Slerp(armR.rotation, body * Quaternion.Euler(0f, p.Round, 0f) * Quaternion.Euler(look - p.Up, 0f, 0f), aimBlend);
            elbowR.localRotation = Quaternion.Slerp(elbowR.localRotation, Quaternion.Euler(-p.Elbow, 0f, 0f), aimBlend);
            wristR.localRotation = Quaternion.Euler(p.Wrist * aimBlend, 0f, 0f);
            if (foregrip != null) Reach(armL, elbowL, foregrip.position, body * new Vector3(-0.5f, -1f, 0f), aimBlend);
        }

        /// <summary>Two-bone reach: bends an arm so the palm meets a point, with the elbow towards <paramref name="out"/>.</summary>
        static void Reach(Transform arm, Transform elbow, Vector3 target, Vector3 elbowWay, float blend)
        {
            float upper = elbow.localPosition.magnitude, fore = elbow.Find("Wrist").localPosition.magnitude + 0.07f;
            Vector3 to = target - arm.position;
            float d = Mathf.Clamp(to.magnitude, 0.12f, upper + fore - 0.005f);
            Vector3 dir = to.normalized;
            float atShoulder = Mathf.Acos(Mathf.Clamp((upper * upper + d * d - fore * fore) / (2f * upper * d), -1f, 1f));
            float atElbow = Mathf.Acos(Mathf.Clamp((upper * upper + fore * fore - d * d) / (2f * upper * fore), -1f, 1f));
            Vector3 pole = Vector3.ProjectOnPlane(elbowWay, dir).normalized;
            Vector3 along = dir * Mathf.Cos(atShoulder) + pole * Mathf.Sin(atShoulder);       // the upper arm
            Vector3 hinge = Vector3.ProjectOnPlane(dir, along);
            if (hinge.sqrMagnitude < 1e-6f) hinge = -pole;
            arm.rotation = Quaternion.Slerp(arm.rotation, Quaternion.LookRotation(hinge.normalized, -along), blend);
            elbow.localRotation = Quaternion.Slerp(elbow.localRotation, Quaternion.Euler(-(180f - atElbow * Mathf.Rad2Deg), 0f, 0f), blend);
        }

        // ------------------------------------------------------------------ riding
        void Ride()
        {
            aimBlend = twoHanded = airBlend = smoothSpeed = 0f;
            hips.localRotation = Quaternion.identity;
            if (riding.IsBoard)
            {
                // Side on, knees bent, feet apart, arms out for balance, looking where the board is going
                float sway = Mathf.Sin(Time.time * 2.3f) * 3f;
                var stance = riding.Stance;
                float low = stance != null ? stance.Crouch : 0f, lift = stance != null ? stance.Lift : 0f, grab = stance != null ? stance.Reaching : 0f;
                if (stance != null) sway += stance.Balance * 25f;
                // Knees bend by however much the hips have dropped and the feet have come up
                float leg = kneeL.localPosition.magnitude + kneeL.Find("Ankle").localPosition.magnitude, drop = 0.1f + 0.3f * low;
                float bend = Mathf.Acos(Mathf.Clamp((leg - drop - lift) / leg, 0.2f, 1f)) * Mathf.Rad2Deg;
                hips.localPosition = new Vector3(0f, hipsBaseY - drop, 0f);
                legL.localRotation = Quaternion.Euler(-bend, 0f, -12f);
                legR.localRotation = Quaternion.Euler(-bend, 0f, 12f);
                kneeL.localRotation = kneeR.localRotation = Quaternion.Euler(bend * 2f, 0f, 0f);
                Ankles(-bend);                          // feet flat on the board
                torso.localRotation = Quaternion.Euler(20f + 30f * low + 20f * grab, -15f, 0f);
                head.localRotation = Quaternion.Euler(-12f - 20f * low - 10f * grab, -55f, 0f);
                armL.localRotation = Quaternion.Euler(-15f, 0f, -42f + sway - 30f * grab);
                armR.localRotation = Quaternion.Euler(-5f, 0f, 30f + sway + 35f * grab);
                elbowL.localRotation = elbowR.localRotation = Quaternion.Euler(-22f, 0f, 0f);
                if (grab > 0.02f)
                {
                    bool front = stance.FrontHand;
                    Reach(front ? armL : armR, front ? elbowL : elbowR, stance.HoldPoint, transform.rotation * new Vector3(front ? -1f : 1f, 0f, 0.3f), grab);
                }
                return;
            }

            bool bike = riding.kind == RideKind.Bike;
            float lean = bike ? 15f : 4f;
            hips.localPosition = new Vector3(0f, bike ? RideableBuilder.SeatHeight : hipsBaseY, 0f);
            torso.localRotation = Quaternion.Euler(lean, 0f, 0f);
            head.localRotation = Quaternion.Euler(-lean * 0.8f, 0f, 0f);
            // Hands on the bars (angles worked out from the arm lengths and bar heights)
            armL.localRotation = armR.localRotation = Quaternion.Euler((bike ? -45f : -30f) - lean, 0f, 0f);
            elbowL.localRotation = elbowR.localRotation = Quaternion.Euler(bike ? -15f : -35f, 0f, 0f);
            if (bike)
            {
                Pedal(legL, kneeL, riding.CrankAngle + 180f);
                Pedal(legR, kneeR, riding.CrankAngle);
            }
            else
            {
                // One foot in front of the other on the narrow deck
                legL.localRotation = Quaternion.Euler(-12f, 0f, 4f);
                kneeL.localRotation = Quaternion.Euler(10f, 0f, 0f);
                legR.localRotation = Quaternion.Euler(6f, 0f, -4f);
                kneeR.localRotation = Quaternion.Euler(6f, 0f, 0f);
            }
        }

        void Ankles(float degrees)
        {
            if (ankleL == null) { ankleL = kneeL.Find("Ankle"); ankleR = kneeR.Find("Ankle"); }
            ankleL.localRotation = ankleR.localRotation = Quaternion.Euler(degrees, 0f, 0f);
        }

        /// <summary>Bends a leg so its foot follows a pedal; at 0 degrees the pedal is at the bottom.</summary>
        void Pedal(Transform leg, Transform knee, float degrees)
        {
            float thigh = knee.localPosition.magnitude, shin = knee.Find("Ankle").localPosition.magnitude, ankle = ankleHeight;
            float a = degrees * Mathf.Deg2Rad;
            Vector3 hip = RideableBuilder.BikeMount + hips.localPosition + new Vector3(0f, leg.localPosition.y, leg.localPosition.z);
            float y = RideableBuilder.Crank.y - RideableBuilder.CrankLength * Mathf.Cos(a) + ankle - hip.y;
            float z = RideableBuilder.Crank.z - RideableBuilder.CrankLength * Mathf.Sin(a) - hip.z;
            float d = Mathf.Min(Mathf.Sqrt(y * y + z * z), thigh + shin - 0.002f);
            float forward = Mathf.Atan2(z, -y) + Mathf.Acos(Mathf.Clamp((thigh * thigh + d * d - shin * shin) / (2f * thigh * d), -1f, 1f));
            float bend = Mathf.PI - Mathf.Acos(Mathf.Clamp((thigh * thigh + shin * shin - d * d) / (2f * thigh * shin), -1f, 1f));
            leg.localRotation = Quaternion.Euler(-forward * Mathf.Rad2Deg, 0f, 0f);
            knee.localRotation = Quaternion.Euler(bend * Mathf.Rad2Deg, 0f, 0f);
        }
    }
}
