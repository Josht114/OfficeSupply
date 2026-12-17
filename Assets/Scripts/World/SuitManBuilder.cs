using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// Builds the player: a ~1.82 m man in a tailored charcoal suit, white shirt and red tie,
    /// carrying a briefcase. Body parts are smooth lofted meshes with hip/knee/shoulder/elbow joints.
    /// </summary>
    public static class SuitManBuilder
    {
        const int IgnoreRaycastLayer = 2;

        static Material suit, lapel, shirt, tie, skin, hair, shoe, sclera, iris, dark, lips, brow, leather, gold;

        static void LoadMaterials()
        {
            suit = Palette.Get("Suit", new Color(0.16f, 0.17f, 0.21f), 0.18f);
            lapel = Palette.Get("SuitLapel", new Color(0.12f, 0.13f, 0.17f), 0.42f);
            shirt = Palette.Get("Shirt", new Color(0.94f, 0.95f, 0.96f), 0.3f);
            tie = Palette.Get("Tie", new Color(0.55f, 0.07f, 0.1f), 0.55f);
            skin = Palette.Get("Skin", new Color(0.84f, 0.64f, 0.52f), 0.38f);
            hair = Palette.Get("Hair", new Color(0.14f, 0.09f, 0.06f), 0.35f);
            shoe = Palette.Get("Shoe", new Color(0.05f, 0.035f, 0.03f), 0.85f);
            sclera = Palette.Get("Sclera", new Color(0.95f, 0.93f, 0.9f), 0.8f);
            iris = Palette.Get("Iris", new Color(0.25f, 0.16f, 0.09f), 0.9f);
            dark = Palette.Get("EyeDark", new Color(0.03f, 0.03f, 0.03f), 0.95f);
            lips = Palette.Get("Lips", new Color(0.7f, 0.45f, 0.42f), 0.45f);
            brow = Palette.Get("Brow", new Color(0.12f, 0.08f, 0.05f), 0.2f);
            leather = Palette.Get("Leather", new Color(0.33f, 0.19f, 0.1f), 0.5f);
            gold = Palette.Get("Gold", new Color(0.8f, 0.65f, 0.3f), 0.8f, 1f);
        }

        public static GameObject Build(Vector3 position, float yaw)
        {
            LoadMaterials();

            var root = new GameObject("Player (Suit Man)");
            root.tag = "Player";
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.85f;
            cc.center = new Vector3(0f, 0.925f, 0f);
            cc.radius = 0.28f;
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.03f;
            cc.slopeLimit = 45f;

            var model = Group(root.transform, "Model");
            var hips = Group(model, "Hips", new Vector3(0f, 0.95f, 0f));

            // --- Trouser seat
            MeshObj(hips, "TrouserSeat", ProcMesh.Loft("TrouserSeat", new[]
            {
                new Ring(-0.13f, 0.165f, 0.11f),
                new Ring(-0.03f, 0.17f, 0.115f),
                new Ring(0.08f, 0.165f, 0.11f),
            }, 24, 3, capStart: true, capEnd: false), suit);

            // --- Legs: hip -> knee -> ankle -> shoe
            var thighMesh = ProcMesh.Loft("Thigh", new[]
            {
                new Ring(0.04f, 0.088f, 0.092f),
                new Ring(-0.12f, 0.082f, 0.086f),
                new Ring(-0.28f, 0.068f, 0.072f),
                new Ring(-0.42f, 0.058f, 0.062f),
            }, 18, 4, capStart: false, capEnd: false);
            var shinMesh = ProcMesh.Loft("Shin", new[]
            {
                new Ring(0.03f, 0.058f, 0.062f),
                new Ring(-0.1f, 0.057f, 0.06f),
                new Ring(-0.28f, 0.051f, 0.053f),
                new Ring(-0.37f, 0.05f, 0.052f),
                new Ring(-0.41f, 0.054f, 0.055f),
            }, 18, 4, capStart: false, capEnd: true);
            var shoeMesh = ProcMesh.Loft("Shoe", new[]
            {
                new Ring(-0.075f, 0.03f, 0.03f, 0f, -0.04f),
                new Ring(-0.06f, 0.042f, 0.042f, 0f, -0.038f),
                new Ring(-0.02f, 0.047f, 0.05f, 0f, -0.035f),
                new Ring(0.05f, 0.05f, 0.042f, 0f, -0.042f),
                new Ring(0.12f, 0.049f, 0.03f, 0f, -0.053f),
                new Ring(0.18f, 0.042f, 0.022f, 0f, -0.06f),
                new Ring(0.215f, 0.025f, 0.014f, 0f, -0.066f),
                new Ring(0.228f, 0.008f, 0.006f, 0f, -0.068f),
            }, 18, 3, alongZ: true);

            var legs = new Transform[2];
            var knees = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var leg = Group(hips, i == 0 ? "Leg_L" : "Leg_R", new Vector3(0.09f * side, -0.03f, 0f));
                MeshObj(leg, "Thigh", thighMesh, suit);
                var knee = Group(leg, "Knee", new Vector3(0f, -0.42f, 0f));
                MeshObj(knee, "Shin", shinMesh, suit);
                var ankle = Group(knee, "Ankle", new Vector3(0f, -0.42f, 0f));
                MeshObj(ankle, "Shoe", shoeMesh, shoe, Vector3.zero, Quaternion.Euler(0f, 4f * side, 0f));
                legs[i] = leg;
                knees[i] = knee;
            }

            // --- Torso (jacket) and everything that sits on it
            var torso = Group(hips, "Torso", new Vector3(0f, 0.07f, 0f));
            var jacketRings = new[]
            {
                new Ring(-0.17f, 0.19f, 0.128f),
                new Ring(-0.06f, 0.178f, 0.12f),
                new Ring(0.05f, 0.166f, 0.112f, 0f, 0.003f),
                new Ring(0.17f, 0.176f, 0.12f, 0f, 0.01f),
                new Ring(0.28f, 0.192f, 0.13f, 0f, 0.014f),
                new Ring(0.36f, 0.208f, 0.126f, 0f, 0.008f),
                new Ring(0.42f, 0.218f, 0.112f, 0f, 0f),
                new Ring(0.465f, 0.19f, 0.095f, 0f, -0.005f),
                new Ring(0.495f, 0.12f, 0.08f, 0f, -0.008f),
                new Ring(0.505f, 0.07f, 0.065f, 0f, -0.008f),
            };
            MeshObj(torso, "Jacket", ProcMesh.Loft("Jacket", jacketRings, 28, 4), suit);
            var body = ProcMesh.Smooth(jacketRings, 4); // surface used to place shirt, tie, lapels

            const float vTop = 0.49f, vBottom = 0.215f, vHalf = 0.075f;
            float VHalf(float y) => vHalf * Mathf.Clamp01((y - vBottom) / (vTop - vBottom));

            var shirtRows = new List<Vector3>();
            var lapelL = new List<Vector3>();
            var lapelR = new List<Vector3>();
            for (int k = 0; k <= 10; k++)
            {
                float y = Mathf.Lerp(vBottom - 0.005f, vTop, k / 10f);
                float w = VHalf(y);
                float lw = 0.03f + 0.025f * Mathf.Clamp01((y - vBottom) / (vTop - vBottom));
                shirtRows.Add(new Vector3(y, -w - 0.004f, w + 0.004f));
                lapelL.Add(new Vector3(y, -w - lw, -w));
                lapelR.Add(new Vector3(y, w, w + lw));
            }
            MeshObj(torso, "ShirtFront", ProcMesh.SurfaceStrip("ShirtFront", body, shirtRows, 6, 0.002f), shirt);
            MeshObj(torso, "Lapel_L", ProcMesh.SurfaceStrip("Lapel_L", body, lapelL, 3, 0.007f), lapel);
            MeshObj(torso, "Lapel_R", ProcMesh.SurfaceStrip("Lapel_R", body, lapelR, 3, 0.007f), lapel);

            MeshObj(torso, "Tie", ProcMesh.SurfaceStrip("Tie", body, new[]
            {
                new Vector3(0.205f, -0.036f, 0.036f),
                new Vector3(0.3f, -0.032f, 0.032f),
                new Vector3(0.4f, -0.024f, 0.024f),
                new Vector3(0.455f, -0.014f, 0.014f),
            }, 4, 0.004f), tie);
            MeshObj(torso, "TieKnot", ProcMesh.SurfaceStrip("TieKnot", body, new[]
            {
                new Vector3(0.452f, -0.012f, 0.012f),
                new Vector3(0.475f, -0.018f, 0.018f),
                new Vector3(0.497f, -0.017f, 0.017f),
            }, 4, 0.008f), tie);

            MeshObj(torso, "PocketSquare", ProcMesh.SurfaceStrip("PocketSquare", body, new[]
            {
                new Vector3(0.33f, -0.155f, -0.095f),
                new Vector3(0.348f, -0.15f, -0.1f),
            }, 3, 0.005f), shirt);
            for (int s = -1; s <= 1; s += 2)
            {
                float x0 = s < 0 ? -0.16f : 0.06f, x1 = s < 0 ? -0.06f : 0.16f;
                MeshObj(torso, "PocketFlap", ProcMesh.SurfaceStrip("PocketFlap", body, new[]
                {
                    new Vector3(0.0f, x0, x1),
                    new Vector3(0.035f, x0, x1),
                }, 4, 0.004f), lapel);
            }
            foreach (float by in new[] { 0.17f, 0.07f })
            {
                var p = ProcMesh.SurfacePoint(body, by, 0f, 0.006f);
                Ball(torso, "Button", p, new Vector3(0.018f, 0.018f, 0.008f), dark, false);
            }

            // Neck and shirt collar
            MeshObj(torso, "Neck", ProcMesh.Loft("Neck", new[]
            {
                new Ring(0.44f, 0.052f, 0.056f, 0f, -0.005f),
                new Ring(0.52f, 0.05f, 0.054f, 0f, -0.002f),
                new Ring(0.6f, 0.048f, 0.052f, 0f, 0f),
            }, 18, 3, capStart: false, capEnd: false), skin);
            MeshObj(torso, "Collar", ProcMesh.Loft("Collar", new[]
            {
                new Ring(0.475f, 0.064f, 0.07f, 0f, -0.004f),
                new Ring(0.505f, 0.062f, 0.068f, 0f, -0.004f),
                new Ring(0.535f, 0.06f, 0.066f, 0f, -0.005f),
            }, 20, 2, capStart: false, capEnd: false), shirt);

            var head = BuildHead(torso);

            // --- Arms: shoulder -> elbow -> wrist -> hand
            var upperMesh = ProcMesh.Loft("UpperSleeve", new[]
            {
                new Ring(0.03f, 0.064f, 0.068f),
                new Ring(-0.08f, 0.06f, 0.064f),
                new Ring(-0.2f, 0.053f, 0.057f),
                new Ring(-0.31f, 0.049f, 0.052f),
            }, 16, 3, capStart: false, capEnd: false);
            var foreMesh = ProcMesh.Loft("ForeSleeve", new[]
            {
                new Ring(0.02f, 0.049f, 0.052f),
                new Ring(-0.12f, 0.047f, 0.05f),
                new Ring(-0.25f, 0.044f, 0.046f),
                new Ring(-0.255f, 0.042f, 0.044f),
            }, 16, 3, capStart: false, capEnd: true);
            var cuffMesh = ProcMesh.Loft("Cuff", new[]
            {
                new Ring(-0.235f, 0.041f, 0.043f),
                new Ring(-0.27f, 0.039f, 0.041f),
            }, 16, 1, capStart: false, capEnd: true);

            var arms = new Transform[2];
            var elbows = new Transform[2];
            Transform pistol = null, muzzle = null;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Ball(torso, "Shoulder", new Vector3(0.2f * side, 0.425f, 0f), new Vector3(0.15f, 0.12f, 0.135f), suit, false);
                var arm = Group(torso, i == 0 ? "Arm_L" : "Arm_R", new Vector3(0.2f * side, 0.42f, 0f));
                arm.localRotation = Quaternion.Euler(0f, 0f, 8f * side);
                MeshObj(arm, "UpperSleeve", upperMesh, suit);
                var elbow = Group(arm, "Elbow", new Vector3(0f, -0.3f, 0f));
                MeshObj(elbow, "ForeSleeve", foreMesh, suit);
                MeshObj(elbow, "Cuff", cuffMesh, shirt);
                var wrist = Group(elbow, "Wrist", new Vector3(0f, -0.27f, 0f));
                BuildHand(wrist, side, i == 1 ? 60f : 18f);
                arms[i] = arm;
                elbows[i] = elbow;

                if (i == 0)
                    MeshObj(elbow, "Watch", ProcMesh.Loft("Watch", new[]
                    {
                        new Ring(-0.215f, 0.046f, 0.048f), new Ring(-0.235f, 0.046f, 0.048f),
                    }, 16, 1), gold);
                else
                {
                    BuildBriefcase(wrist);
                    (pistol, muzzle) = BuildPistol(wrist);
                }
            }

            var pc = root.AddComponent<PlayerController>();
            var anim = root.AddComponent<WalkAnimator>();
            anim.controller = pc;
            anim.hips = hips;
            anim.torso = torso;
            anim.head = head;
            anim.legL = legs[0];
            anim.legR = legs[1];
            anim.kneeL = knees[0];
            anim.kneeR = knees[1];
            anim.armL = arms[0];
            anim.armR = arms[1];
            anim.elbowL = elbows[0];
            anim.elbowR = elbows[1];

            var gun = root.AddComponent<Gun>();
            gun.model = pistol.gameObject;
            gun.muzzle = muzzle;
            gun.briefcase = root.GetComponentsInChildren<Transform>(true).First(t => t.name == "Briefcase").gameObject;
            pistol.gameObject.SetActive(false);

            SetLayerRecursive(root, IgnoreRaycastLayer); // camera collision ignores the player
            return root;
        }

        // ------------------------------------------------------------------ head
        static Transform BuildHead(Transform torso)
        {
            var head = Group(torso, "Head", new Vector3(0f, 0.58f, 0f));
            var c = new Vector3(0f, 0.105f, 0.012f);
            var radii = new Vector3(0.079f, 0.113f, 0.1f);

            Vector3 Sculpt(Vector3 n, Vector3 p)
            {
                if (n.y < 0f)
                {
                    float k = -n.y;
                    p.x *= 1f - 0.3f * k * k;                         // jaw narrows
                    p.z *= n.z < 0f ? 1f - 0.35f * k : 1f - 0.08f * k; // back of the head tucks into the neck
                }
                if (n.y < -0.55f && n.z > 0.3f) p.z += 0.012f * n.z;   // chin
                if (n.y > 0f && n.z < 0f) p.z *= 1f + 0.06f * n.y;     // back of the skull
                if (n.z > 0.2f && Mathf.Abs(n.y) < 0.35f) p.x *= 1.04f; // cheekbones
                if (n.z > 0f) p.z *= 0.97f;                            // flatter face
                return p;
            }

            MeshObj(head, "Face", ProcMesh.Ellipsoid("Head", c, radii, 22, 32, Sculpt), skin);

            // Hair: same sculpted shape, slightly larger, trimmed to a hairline.
            MeshObj(head, "Hair", ProcMesh.Ellipsoid("Hair", c + new Vector3(0f, 0.005f, -0.002f), radii * 1.05f, 22, 32,
                Sculpt,
                n =>
                {
                    float limit = n.z > 0f ? Mathf.Lerp(0.3f, 0.5f, n.z) : Mathf.Lerp(0.3f, -0.45f, -n.z);
                    return n.y > limit;
                }), hair);

            // Eyes
            for (int s = -1; s <= 1; s += 2)
            {
                float x = 0.031f * s;
                Ball(head, "Eye", new Vector3(x, 0.12f, 0.089f), Vector3.one * 0.024f, sclera, false);
                Ball(head, "Iris", new Vector3(x, 0.12f, 0.1005f), new Vector3(0.0115f, 0.0115f, 0.004f), iris, false);
                Ball(head, "Pupil", new Vector3(x, 0.12f, 0.1025f), new Vector3(0.005f, 0.005f, 0.002f), dark, false);
                Ball(head, "Eyelid", new Vector3(x, 0.127f, 0.093f), new Vector3(0.027f, 0.013f, 0.02f), skin, false);
                Box(head, "Brow", new Vector3(0.033f * s, 0.139f, 0.097f), new Vector3(0.032f, 0.006f, 0.01f), brow, false,
                    Quaternion.Euler(0f, -12f * s, -6f * s));
                Ball(head, "Ear", new Vector3(0.08f * s, 0.1f, -0.005f), new Vector3(0.022f, 0.058f, 0.036f), skin, false);
            }

            // Nose
            MeshObj(head, "Nose", ProcMesh.Loft("Nose", new[]
            {
                new Ring(0.128f, 0.007f, 0.007f, 0f, 0.096f),
                new Ring(0.105f, 0.011f, 0.012f, 0f, 0.104f),
                new Ring(0.085f, 0.015f, 0.016f, 0f, 0.112f),
                new Ring(0.074f, 0.017f, 0.012f, 0f, 0.108f),
                new Ring(0.07f, 0.012f, 0.008f, 0f, 0.104f),
            }, 14, 3), skin);

            // Mouth
            Ball(head, "UpperLip", new Vector3(0f, 0.058f, 0.095f), new Vector3(0.042f, 0.011f, 0.014f), lips, false);
            Ball(head, "LowerLip", new Vector3(0f, 0.046f, 0.093f), new Vector3(0.038f, 0.012f, 0.014f), lips, false);
            Box(head, "MouthLine", new Vector3(0f, 0.052f, 0.1f), new Vector3(0.036f, 0.002f, 0.004f), dark, false);
            return head;
        }

        // ------------------------------------------------------------------ hands
        static void BuildHand(Transform wrist, float side, float curl)
        {
            var hand = Group(wrist, "Hand");
            MeshObj(hand, "Palm", ProcMesh.Loft("Palm", new[]
            {
                new Ring(0.01f, 0.022f, 0.028f),
                new Ring(-0.02f, 0.024f, 0.036f),
                new Ring(-0.06f, 0.027f, 0.046f),
                new Ring(-0.095f, 0.022f, 0.044f),
            }, 14, 3), skin);

            // Fingers curl toward the palm, which faces the body (-X on the right hand).
            float[] zs = { -0.03f, -0.01f, 0.01f, 0.03f };
            float[] lens = { 0.065f, 0.08f, 0.085f, 0.078f };
            for (int f = 0; f < 4; f++)
            {
                var knuckle = Group(hand, "Finger", new Vector3(0f, -0.088f, zs[f]));
                knuckle.localRotation = Quaternion.Euler(0f, 0f, -side * curl);
                float half = lens[f] * 0.5f;
                Make(PrimitiveType.Capsule, knuckle, "Segment", new Vector3(0f, -half + 0.006f, 0f),
                    new Vector3(0.019f, half, 0.019f), skin, false);
            }
            var thumb = Group(hand, "Thumb", new Vector3(-side * 0.012f, -0.03f, 0.04f));
            thumb.localRotation = Quaternion.Euler(28f, 0f, -side * (10f + curl * 0.4f));
            Make(PrimitiveType.Capsule, thumb, "Segment", new Vector3(0f, -0.028f, 0f), new Vector3(0.021f, 0.032f, 0.021f), skin, false);
        }

        /// <summary>
        /// A compact pistol in the right hand. The arm hangs along the wrist's -Y, so the barrel points that way (forward
        /// once the arm is raised to aim) and the grip runs down the hand's -Z. Returns the pistol and its muzzle.
        /// </summary>
        static (Transform pistol, Transform muzzle) BuildPistol(Transform wrist)
        {
            var metal = Palette.Get("Gunmetal", new Color(0.12f, 0.12f, 0.13f), 0.55f, 0.7f);
            var grip = Palette.Get("GunGrip", new Color(0.06f, 0.06f, 0.06f), 0.25f);
            var g = Group(wrist, "Pistol", new Vector3(0f, -0.085f, 0.015f));
            Box(g, "Slide", new Vector3(0f, -0.07f, 0.035f), new Vector3(0.028f, 0.19f, 0.04f), metal, false);
            Box(g, "Frame", new Vector3(0f, -0.06f, 0.008f), new Vector3(0.026f, 0.15f, 0.02f), metal, false);
            Box(g, "Grip", new Vector3(0f, 0.005f, -0.04f), new Vector3(0.03f, 0.045f, 0.1f), grip, false, Quaternion.Euler(-14f, 0f, 0f));
            Box(g, "TriggerGuard", new Vector3(0f, -0.035f, -0.012f), new Vector3(0.006f, 0.04f, 0.022f), metal, false);
            Box(g, "Sight", new Vector3(0f, -0.15f, 0.058f), new Vector3(0.006f, 0.01f, 0.008f), metal, false);
            var muzzle = Group(g, "Muzzle", new Vector3(0f, -0.17f, 0.035f));
            return (g, muzzle);
        }

        static void BuildBriefcase(Transform wrist)
        {
            var bc = Group(wrist, "Briefcase", new Vector3(-0.012f, -0.115f, 0f));
            Box(bc, "Handle", Vector3.zero, new Vector3(0.02f, 0.02f, 0.11f), dark, false);
            Box(bc, "HandlePost", new Vector3(0f, -0.02f, -0.05f), new Vector3(0.016f, 0.04f, 0.012f), dark, false);
            Box(bc, "HandlePost", new Vector3(0f, -0.02f, 0.05f), new Vector3(0.016f, 0.04f, 0.012f), dark, false);
            Box(bc, "Case", new Vector3(0f, -0.19f, 0f), new Vector3(0.085f, 0.3f, 0.42f), leather, false);
            Box(bc, "Trim", new Vector3(0f, -0.048f, 0f), new Vector3(0.088f, 0.012f, 0.423f), dark, false);
            for (int s = -1; s <= 1; s += 2)
                Box(bc, "Clasp", new Vector3(0.044f * s, -0.07f, 0.12f), new Vector3(0.004f, 0.025f, 0.04f), gold, false);
        }
    }
}
