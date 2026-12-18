using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// Dresses the game's own skeleton (the one <see cref="WalkAnimator"/> moves and the guns hang from) in a ready-made
    /// character model from Resources/Characters. The skeleton is first resized to the model's proportions; after that
    /// the model's bones copy its joints every frame. Works with any model Unity can import as a humanoid.
    /// </summary>
    [DefaultExecutionOrder(50)]          // after WalkAnimator has posed the skeleton
    public class ReadyMadeBody : MonoBehaviour
    {
        const float Height = 1.82f;

        static readonly string[] Wanted =
        {
            "Hips", "Spine", "Head", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "RightUpperLeg", "RightLowerLeg", "RightFoot",
            "LeftUpperArm", "LeftLowerArm", "LeftHand", "RightUpperArm", "RightLowerArm", "RightHand",
        };

        /// <summary>What those are called in the Quaternius characters, in case Unity couldn't work them out.</summary>
        static readonly string[] Usual =
        {
            "Hips", "Abdomen", "Head", "UpperLeg.L", "LowerLeg.L", "Foot.L", "UpperLeg.R", "LowerLeg.R", "Foot.R",
            "UpperArm.L", "LowerArm.L", "Hand.L", "UpperArm.R", "LowerArm.R", "Hand.R",
        };

        [SerializeField] Transform[] bones, joints;     // in the order above
        [SerializeField] Quaternion[] turns;            // from each joint to its bone
        [SerializeField] Vector3 hipsOffset;

        /// <summary>The model's own head bone.</summary>
        public Transform Head => bones != null && bones.Length > 2 ? bones[2] : null;

        void LateUpdate()
        {
            if (bones == null || bones.Length == 0) return;
            bones[0].SetPositionAndRotation(joints[0].TransformPoint(hipsOffset), joints[0].rotation * turns[0]);
            for (int i = 1; i < bones.Length; i++) bones[i].rotation = joints[i].rotation * turns[i];
        }

        /// <summary>Puts the named model on this skeleton. False, changing nothing, if it isn't there or isn't a person.</summary>
        public static bool Fit(GameObject root, WalkAnimator man, string name)
        {
            var prefab = Resources.Load<GameObject>("Characters/" + name);
            if (prefab == null) return false;
            Vector3 position = root.transform.position;
            Quaternion rotation = root.transform.rotation;
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var model = Instantiate(prefab, Vector3.zero, Quaternion.identity);
            bool fitted = Fit(root, man, model.transform);
            if (fitted) man.Refit();
            else
            {
                Debug.LogWarning("[Office Supply] The character model " + name + " isn't set up as a humanoid, so it can't be used.");
                DestroyImmediate(model);
            }
            root.transform.SetPositionAndRotation(position, rotation);
            return fitted;
        }

        /// <summary>Closes a hand by bending every finger joint towards the palm (which faces the body when the arm hangs down).</summary>
        static void Curl(Transform hand, Vector3 arm, float side, float degrees)
        {
            Vector3 hinge = Quaternion.Inverse(Quaternion.FromToRotation(arm, Vector3.down)) * Vector3.forward;
            foreach (var joint in hand.GetComponentsInChildren<Transform>())       // parents come before their children
            {
                if (joint == hand || joint.childCount == 0) continue;
                float bend = joint.name.StartsWith("Thumb") ? degrees * 0.3f : degrees;
                joint.rotation = Quaternion.AngleAxis(side * bend, hinge) * joint.rotation;
            }
        }

        static bool Fit(GameObject root, WalkAnimator man, Transform model)
        {
            var animator = model.GetComponentInChildren<Animator>();
            var all = model.GetComponentsInChildren<Transform>(true);
            var named = new Dictionary<string, Transform>();
            void Name(string joint, string boneName)
            {
                var t = named.ContainsKey(joint) ? null : all.FirstOrDefault(a => a.name == boneName);
                if (t != null) named[joint] = t;
            }
            for (int i = 0; i < Wanted.Length; i++) Name(Wanted[i], Usual[i]);
            if (animator != null && animator.avatar != null && animator.avatar.isHuman)
                foreach (var h in animator.avatar.humanDescription.human) Name(h.humanName, h.boneName);
            if (animator != null) DestroyImmediate(animator);           // nothing else may move the bones
            var bone = new Transform[Wanted.Length];
            for (int i = 0; i < bone.Length; i++) if (!named.TryGetValue(Wanted[i], out bone[i])) return false;

            // Face forwards, stand on the ground and be the right height
            if (bone[9].position.x > bone[12].position.x) model.rotation = Quaternion.Euler(0f, 180f, 0f) * model.rotation;
            float low = float.MaxValue, high = float.MinValue;
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var shape = new Mesh();
                skin.BakeMesh(shape, true);
                foreach (var v in shape.vertices)
                {
                    float y = skin.transform.TransformPoint(v).y;
                    low = Mathf.Min(low, y);
                    high = Mathf.Max(high, y);
                }
                DestroyImmediate(shape);
            }
            if (high - low < 0.001f) return false;
            float scale = Height / (high - low);
            model.localScale *= scale;
            model.position = new Vector3(0f, -low * scale, 0f);

            Transform ankleL = man.kneeL.Find("Ankle"), ankleR = man.kneeR.Find("Ankle");
            Transform wristL = man.elbowL.Find("Wrist"), wristR = man.elbowR.Find("Wrist");
            var joint = new[]
            {
                man.hips, man.torso, man.head, man.legL, man.kneeL, ankleL, man.legR, man.kneeR, ankleR,
                man.armL, man.elbowL, wristL, man.armR, man.elbowR, wristR,
            };

            // Resize the skeleton to match. Its limbs hang straight down, so it stands as tall as its legs are long
            Vector3 P(int i) => bone[i].position;
            float Long(int i) => Vector3.Distance(P(i), P(i + 1));
            float lift = P(5).y + Long(3) + Long(4) - P(3).y;
            var hips = new Vector3(0f, (P(3).y + P(6).y) / 2f + 0.03f, (P(3).z + P(6).z) / 2f);
            man.ankleHeight = P(5).y;
            man.hips.localPosition = new Vector3(0f, hips.y + lift, 0f);
            man.torso.localPosition = P(1) - hips;
            man.head.localPosition = P(2) - P(1);
            man.legL.localPosition = P(3) - hips;
            man.legR.localPosition = P(6) - hips;
            man.armL.localPosition = P(9) - P(1);
            man.armR.localPosition = P(12) - P(1);
            foreach (int upper in new[] { 3, 6, 9, 12 })
                for (int i = upper; i < upper + 2; i++) joint[i + 1].localPosition = Vector3.down * Long(i);

            // How each bone sits on its joint, once the model's limbs have been swung down to hang like the skeleton's
            var turn = new Quaternion[bone.Length];
            for (int i = 0; i < bone.Length; i++) turn[i] = bone[i].rotation;
            foreach (int upper in new[] { 3, 6, 9, 12 })
                for (int i = upper; i < upper + 2; i++) turn[i] = Quaternion.FromToRotation(P(i + 1) - P(i), Vector3.down) * bone[i].rotation;
            foreach (int hand in new[] { 11, 14 })
                turn[hand] = Quaternion.FromToRotation(P(hand) - P(hand - 1), Vector3.down) * bone[hand].rotation;
            Vector3 hipsOffset = P(0) - hips;
            Curl(bone[11], P(11) - P(10), 1f, 14f);
            Curl(bone[14], P(14) - P(13), -1f, 52f);             // round the handle of a gun or the briefcase

            // Take off the man the skeleton was built with, keeping what he carries
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r == null) continue;
                bool carried = false;
                for (var t = r.transform; t != root.transform; t = t.parent)
                    if (t.parent == wristR && t.name != "Hand" || t.name == Jetpack.ModelName) carried = true;
                if (!carried) DestroyImmediate(r.gameObject);
            }

            var before = root.GetComponent<ReadyMadeBody>();
            if (before != null)                                             // changing from one model to another
            {
                var old = before.bones[0];
                while (old.parent != man.hips.parent) old = old.parent;
                DestroyImmediate(old.gameObject);
                DestroyImmediate(before);
            }
            model.SetParent(man.hips.parent, true);
            var body = root.AddComponent<ReadyMadeBody>();
            (body.bones, body.joints, body.turns, body.hipsOffset) = (bone, joint, turn, hipsOffset);
            return true;
        }
    }
}
