using UnityEngine;

namespace OfficeSupply
{
    /// <summary>Procedural walk/run/jump/idle animation for the primitive-built suit man.</summary>
    public class WalkAnimator : MonoBehaviour
    {
        public PlayerController controller;
        public Transform hips, torso, head, legL, legR, armL, armR;

        float phase, smoothSpeed, airBlend, hipsBaseY;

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

            phase += dt * smoothSpeed * 3f;
            float s = Mathf.Sin(phase);
            float amp = Mathf.Clamp(smoothSpeed * 11f, 0f, 45f);

            // Legs and arms swing in opposition; briefcase arm swings less.
            float legSwing = s * amp;
            float armSwing = s * amp * 0.8f;

            Quaternion legLRot = Quaternion.Euler(legSwing, 0f, 0f);
            Quaternion legRRot = Quaternion.Euler(-legSwing, 0f, 0f);
            Quaternion armLRot = Quaternion.Euler(-armSwing, 0f, -4f);
            Quaternion armRRot = Quaternion.Euler(armSwing * 0.5f, 0f, 6f);

            // Jump pose
            legLRot = Quaternion.Slerp(legLRot, Quaternion.Euler(-30f, 0f, 0f), airBlend);
            legRRot = Quaternion.Slerp(legRRot, Quaternion.Euler(15f, 0f, 0f), airBlend);
            armLRot = Quaternion.Slerp(armLRot, Quaternion.Euler(-20f, 0f, -35f), airBlend);
            armRRot = Quaternion.Slerp(armRRot, Quaternion.Euler(-10f, 0f, 25f), airBlend);

            legL.localRotation = legLRot;
            legR.localRotation = legRRot;
            armL.localRotation = armLRot;
            armR.localRotation = armRRot;

            // Bob while walking, breathe while idle.
            float bob = Mathf.Abs(Mathf.Cos(phase)) * Mathf.Clamp01(smoothSpeed / 5f) * 0.05f;
            float breathe = Mathf.Sin(Time.time * 1.6f) * 0.006f * (1f - Mathf.Clamp01(smoothSpeed));
            hips.localPosition = new Vector3(0f, hipsBaseY + bob + breathe, 0f);

            // Lean forward when running.
            float lean = Mathf.Clamp(smoothSpeed * 1.6f, 0f, 8f);
            torso.localRotation = Quaternion.Euler(lean, Mathf.Sin(phase) * amp * 0.08f, 0f);
            if (head != null) head.localRotation = Quaternion.Euler(-lean * 0.6f, 0f, 0f);
        }
    }
}
