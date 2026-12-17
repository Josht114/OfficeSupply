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

        /// <summary>Hold the right arm out along the line of sight (the pistol), pitched with the camera.</summary>
        public bool aimRightArm;
        public float aimPitch;

        float phase, smoothSpeed, airBlend, hipsBaseY, aimBlend;

        void Start()
        {
            if (hips != null) hipsBaseY = hips.localPosition.y;
        }

        void LateUpdate()
        {
            if (controller == null || hips == null) return;
            float dt = Time.deltaTime;

            smoothSpeed = Mathf.Lerp(smoothSpeed, controller.CurrentSpeed, 1f - Mathf.Exp(-10f * dt));
            airBlend = Mathf.MoveTowards(airBlend, controller.Grounded ? 0f : 1f, dt * 6f);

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

            // Pistol arm: straight out in front, tipped down as the camera looks down
            aimBlend = Mathf.MoveTowards(aimBlend, aimRightArm ? 1f : 0f, dt * 8f);
            qArmR = Quaternion.Slerp(qArmR, Quaternion.Euler(-90f + aimPitch, -6f, 0f), aimBlend);
            qElbR = Quaternion.Slerp(qElbR, Quaternion.Euler(-4f, 0f, 0f), aimBlend);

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
        }
    }
}
