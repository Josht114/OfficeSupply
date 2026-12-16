using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>Assembles the player: a man in a dark suit, white shirt, red tie, carrying a briefcase.</summary>
    public static class SuitManBuilder
    {
        const int IgnoreRaycastLayer = 2;

        public static GameObject Build(Vector3 position, float yaw)
        {
            var suit = Palette.Get("Suit", new Color(0.13f, 0.14f, 0.2f), 0.25f);
            var lapel = Palette.Get("SuitLapel", new Color(0.09f, 0.1f, 0.15f), 0.45f);
            var shirt = Palette.Get("Shirt", new Color(0.95f, 0.95f, 0.93f), 0.3f);
            var tie = Palette.Get("Tie", new Color(0.6f, 0.06f, 0.09f), 0.5f);
            var skin = Palette.Get("Skin", new Color(0.86f, 0.67f, 0.54f), 0.3f);
            var hair = Palette.Get("Hair", new Color(0.16f, 0.1f, 0.06f), 0.2f);
            var shoe = Palette.Get("Shoe", new Color(0.04f, 0.04f, 0.04f), 0.85f);
            var dark = Palette.Get("EyeDark", new Color(0.05f, 0.05f, 0.06f), 0.9f);
            var lips = Palette.Get("Lips", new Color(0.6f, 0.38f, 0.34f), 0.3f);
            var leather = Palette.Get("Leather", new Color(0.35f, 0.2f, 0.1f), 0.45f);
            var gold = Palette.Get("Gold", new Color(0.8f, 0.65f, 0.3f), 0.8f, 1f);

            var root = new GameObject("Player (Suit Man)");
            root.tag = "Player";
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.85f;
            cc.center = new Vector3(0f, 0.925f, 0f);
            cc.radius = 0.3f;
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.03f;
            cc.slopeLimit = 45f;

            var model = Group(root.transform, "Model");
            var hips = Group(model, "Hips", new Vector3(0f, 0.95f, 0f));
            Box(hips, "Pelvis", Vector3.zero, new Vector3(0.4f, 0.16f, 0.24f), suit, false);

            // Legs pivot at the hip joint so they can swing.
            Transform[] legs = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var leg = Group(hips, i == 0 ? "Leg_L" : "Leg_R", new Vector3(0.11f * side, -0.02f, 0f));
                Box(leg, "Trouser", new Vector3(0f, -0.43f, 0f), new Vector3(0.17f, 0.86f, 0.19f), suit, false);
                Box(leg, "Shoe", new Vector3(0f, -0.89f, 0.05f), new Vector3(0.15f, 0.08f, 0.3f), shoe, false);
                legs[i] = leg;
            }

            var torso = Group(hips, "Torso", new Vector3(0f, 0.08f, 0f));
            Box(torso, "Jacket", new Vector3(0f, 0.3f, 0f), new Vector3(0.46f, 0.6f, 0.26f), suit, false);
            Box(torso, "Shoulders", new Vector3(0f, 0.56f, 0f), new Vector3(0.52f, 0.08f, 0.26f), suit, false);
            Box(torso, "ShirtFront", new Vector3(0f, 0.47f, 0.132f), new Vector3(0.16f, 0.26f, 0.01f), shirt, false);
            Box(torso, "Collar", new Vector3(0f, 0.6f, 0f), new Vector3(0.17f, 0.05f, 0.15f), shirt, false);
            Box(torso, "Lapel_L", new Vector3(-0.085f, 0.46f, 0.137f), new Vector3(0.05f, 0.28f, 0.01f), lapel, false, Quaternion.Euler(0f, 0f, -18f));
            Box(torso, "Lapel_R", new Vector3(0.085f, 0.46f, 0.137f), new Vector3(0.05f, 0.28f, 0.01f), lapel, false, Quaternion.Euler(0f, 0f, 18f));
            Box(torso, "TieKnot", new Vector3(0f, 0.575f, 0.142f), new Vector3(0.05f, 0.045f, 0.015f), tie, false);
            Box(torso, "Tie", new Vector3(0f, 0.42f, 0.142f), new Vector3(0.06f, 0.3f, 0.008f), tie, false);
            Box(torso, "TieTip", new Vector3(0f, 0.27f, 0.142f), new Vector3(0.042f, 0.042f, 0.008f), tie, false, Quaternion.Euler(0f, 0f, 45f));
            Box(torso, "Button_1", new Vector3(0f, 0.2f, 0.133f), new Vector3(0.025f, 0.025f, 0.01f), dark, false);
            Box(torso, "Button_2", new Vector3(0f, 0.1f, 0.133f), new Vector3(0.025f, 0.025f, 0.01f), dark, false);
            Box(torso, "PocketSquare", new Vector3(-0.15f, 0.48f, 0.135f), new Vector3(0.06f, 0.025f, 0.01f), shirt, false);
            Cyl(torso, "Neck", new Vector3(0f, 0.64f, 0f), 0.11f, 0.1f, skin, false);

            var head = Group(torso, "Head", new Vector3(0f, 0.74f, 0f));
            Ball(head, "Skull", Vector3.zero, new Vector3(0.21f, 0.25f, 0.23f), skin, false);
            Ball(head, "Hair", new Vector3(0f, 0.06f, -0.015f), new Vector3(0.225f, 0.17f, 0.24f), hair, false);
            Ball(head, "Eye_L", new Vector3(-0.045f, 0.015f, 0.108f), new Vector3(0.03f, 0.03f, 0.02f), dark, false);
            Ball(head, "Eye_R", new Vector3(0.045f, 0.015f, 0.108f), new Vector3(0.03f, 0.03f, 0.02f), dark, false);
            Box(head, "Nose", new Vector3(0f, -0.02f, 0.118f), new Vector3(0.03f, 0.05f, 0.03f), skin, false);
            Box(head, "Mouth", new Vector3(0f, -0.065f, 0.1f), new Vector3(0.05f, 0.008f, 0.01f), lips, false);
            Ball(head, "Ear_L", new Vector3(-0.105f, 0f, 0f), new Vector3(0.03f, 0.06f, 0.04f), skin, false);
            Ball(head, "Ear_R", new Vector3(0.105f, 0f, 0f), new Vector3(0.03f, 0.06f, 0.04f), skin, false);

            // Arms pivot at the shoulder.
            Transform[] arms = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var arm = Group(torso, i == 0 ? "Arm_L" : "Arm_R", new Vector3(0.29f * side, 0.55f, 0f));
                Box(arm, "Sleeve", new Vector3(0f, -0.27f, 0f), new Vector3(0.13f, 0.56f, 0.15f), suit, false);
                Box(arm, "Cuff", new Vector3(0f, -0.565f, 0f), new Vector3(0.115f, 0.04f, 0.13f), shirt, false);
                Ball(arm, "Hand", new Vector3(0f, -0.62f, 0f), new Vector3(0.09f, 0.11f, 0.1f), skin, false);
                arms[i] = arm;
            }
            Box(arms[0], "Watch", new Vector3(0f, -0.535f, 0f), new Vector3(0.12f, 0.03f, 0.135f), gold, false);

            // Briefcase in the right hand.
            var briefcase = Group(arms[1], "Briefcase", new Vector3(0.03f, -0.68f, 0f));
            Box(briefcase, "Handle", Vector3.zero, new Vector3(0.03f, 0.03f, 0.12f), dark, false);
            Box(briefcase, "Case", new Vector3(0.02f, -0.17f, 0f), new Vector3(0.09f, 0.3f, 0.42f), leather, false);
            Box(briefcase, "Clasp", new Vector3(0.068f, -0.07f, 0f), new Vector3(0.01f, 0.03f, 0.08f), gold, false);

            var pc = root.AddComponent<PlayerController>();
            var anim = root.AddComponent<WalkAnimator>();
            anim.controller = pc;
            anim.hips = hips;
            anim.torso = torso;
            anim.head = head;
            anim.legL = legs[0];
            anim.legR = legs[1];
            anim.armL = arms[0];
            anim.armR = arms[1];

            SetLayerRecursive(root, IgnoreRaycastLayer); // camera collision ignores the player
            return root;
        }
    }
}
