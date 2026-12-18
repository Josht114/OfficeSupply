using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// Seeing through the player's own eyes, for <see cref="ThirdPersonCamera"/>, which adds this to itself and still does
    /// the looking around. It runs once the body has been posed for the frame, puts the camera where the eyes are and
    /// hides the head, which would otherwise be in the way. The rest of the body stays in view.
    /// </summary>
    [DefaultExecutionOrder(60)]          // after ReadyMadeBody
    public class FirstPersonView : MonoBehaviour
    {
        /// <summary>The driver's eyes in a car. From inside, the cabin's walls can't be seen, so it's like an open top.</summary>
        static readonly Vector3 DriversEyes = new Vector3(0.35f, 1.24f, 0.05f);
        const float Skin = 0.1f;        // kept clear of walls by this much

        ThirdPersonCamera view;
        VehicleControl control;
        WalkAnimator man;
        ReadyMadeBody body;
        Transform hidden, from;
        Vector3 hiddenScale, eyes;

        void Awake()
        {
            view = GetComponent<ThirdPersonCamera>();
            control = GetComponent<VehicleControl>();
        }

        void OnDisable() => Hide(null);

        void LateUpdate()
        {
            var player = control != null ? control.player : null;
            // (the follow camera is switched off while choosing a character, who should have a head)
            if (player == null || !view.enabled || !view.firstPerson) { Hide(null); from = null; return; }

            if (!player.activeInHierarchy)                              // in a car
            {
                Hide(null);
                from = null;
                transform.SetPositionAndRotation(view.target.TransformPoint(DriversEyes), view.Looking);
                return;
            }

            if (man == null) man = player.GetComponent<WalkAnimator>();
            if (body == null) body = player.GetComponent<ReadyMadeBody>();      // a new one with every change of character
            Hide(body != null ? body.Head : man.head);

            // Up and forward a little when looking down, to see past the chest
            var root = player.transform;
            float down = Mathf.Clamp01(view.Pitch / 60f);
            Vector3 ahead = view.Looking * Quaternion.Euler(-view.Pitch, 0f, 0f) * Vector3.forward;
            Vector3 at = man.head.position + root.up * Mathf.Lerp(0.03f, 0.1f, down) + ahead * Mathf.Lerp(0.04f, 0.13f, down);

            // Smoothed as seen from the body, so it keeps up with the player but doesn't shake with every step
            Vector3 local = root.InverseTransformPoint(at);
            eyes = from == root ? Vector3.Lerp(eyes, local, 1f - Mathf.Exp(-14f * Time.deltaTime)) : local;
            from = root;
            at = root.TransformPoint(eyes);

            // Leaning forward mustn't put them through a wall
            Vector3 neck = root.TransformPoint(new Vector3(0f, Mathf.Max(0.4f, eyes.y - 0.1f), 0f)), way = at - neck;
            if (Physics.SphereCast(neck, Skin, way.normalized, out var hit, way.magnitude, Shapes.SolidLayers, QueryTriggerInteraction.Ignore))
                at = neck + way.normalized * hit.distance;
            transform.SetPositionAndRotation(at, view.Looking);
        }

        /// <summary>Shrinks this head to nothing, and puts back any other.</summary>
        void Hide(Transform head)
        {
            if (head == hidden) return;
            if (hidden != null) hidden.localScale = hiddenScale;
            hidden = head;
            if (head == null) return;
            hiddenScale = head.localScale;
            head.localScale = hiddenScale * 0.0001f;
        }
    }
}
