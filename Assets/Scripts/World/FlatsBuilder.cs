using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// A block of flats on a <see cref="Placement"/> (front on local +Z): a solid brick or render shell with rows of
    /// windows on every face (some lit), balconies on the front, an entrance with a canopy and the block's name, and
    /// plant on the roof. Not enterable.
    /// </summary>
    public static class FlatsBuilder
    {
        const float Storey = 3f;

        public static void Build(Transform parent, Placement p, System.Random rng)
        {
            float W = p.W, D = p.D, H = p.Height;
            var t = Group(parent, p.Label, new Vector3(p.X, 0f, p.Z), p.Yaw);

            (string name, Color colour)[] finishes =
            {
                ("Flats_RedBrick", new Color(0.55f, 0.27f, 0.2f)), ("Flats_BuffBrick", new Color(0.78f, 0.66f, 0.48f)),
                ("Flats_WhiteRender", new Color(0.9f, 0.89f, 0.85f)), ("Flats_GreyClad", new Color(0.52f, 0.55f, 0.58f)),
            };
            int pick = 0;
            foreach (char ch in p.Label) pick = pick * 31 + ch;
            var finish = finishes[(pick & 0x7fffffff) % finishes.Length];
            var wall = Palette.Get(finish.name, finish.colour, 0.15f);
            var plinth = Palette.Get("Flats_Plinth", new Color(0.3f, 0.3f, 0.32f), 0.2f);
            var glass = Palette.Get("Flats_Window", new Color(0.12f, 0.16f, 0.2f), 0.9f, 0.3f);
            var lit = Palette.Emissive("Flats_WindowLit", new Color(1f, 0.85f, 0.6f), 0.9f);
            var frame = Palette.Get("White", new Color(0.93f, 0.93f, 0.92f), 0.5f);
            var dark = Palette.Get("Mall_Dark", new Color(0.16f, 0.17f, 0.19f), 0.4f);
            var balGlass = Palette.Transparent("Glass", new Color(0.75f, 0.88f, 0.95f, 0.18f));
            var steel = Palette.Get("Steel", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.9f);

            // Shell
            Box(t, "Shell", new Vector3(0f, H / 2f, 0f), new Vector3(W, H, D), wall);
            Box(t, "Plinth", new Vector3(0f, 0.4f, 0f), new Vector3(W + 0.06f, 0.8f, D + 0.06f), plinth, false);
            NoShadows(Box(t, "Coping", new Vector3(0f, H + 0.15f, 0f), new Vector3(W + 0.2f, 0.3f, D + 0.2f), plinth, false));
            int storeys = Mathf.Max(2, Mathf.RoundToInt(H / Storey));

            // Windows on each face: (centre of face, direction it faces, length along the face)
            var faces = new[]
            {
                (new Vector3(0f, 0f, D / 2f), 0f, W), (new Vector3(0f, 0f, -D / 2f), 180f, W),
                (new Vector3(W / 2f, 0f, 0f), 90f, D), (new Vector3(-W / 2f, 0f, 0f), -90f, D),
            };
            const float doorHalf = 2.2f;
            foreach (var (centre, yaw, len) in faces)
            {
                var f = Group(t, "Face", centre, yaw);
                int cols = Mathf.Max(1, Mathf.FloorToInt((len - 1f) / 3.2f));
                float step = len / cols;
                bool front = yaw == 0f;
                for (int s = 0; s < storeys; s++)
                    for (int c = 0; c < cols; c++)
                    {
                        float x = -len / 2f + step * (c + 0.5f), y = s * Storey + 1.7f;
                        if (front && s == 0 && Mathf.Abs(x) < doorHalf + 0.8f) continue;     // the entrance
                        bool on = rng.NextDouble() < 0.22;
                        Box(f, "WindowFrame", new Vector3(x, y, 0.03f), new Vector3(1.5f, 1.6f, 0.06f), frame, false);
                        Box(f, "Window", new Vector3(x, y, 0.07f), new Vector3(1.3f, 1.4f, 0.04f), on ? lit : glass, false);
                        // Balconies on alternate bays of the front, above the ground floor
                        if (front && s > 0 && c % 2 == 1)
                        {
                            float by = s * Storey + 0.15f;
                            Box(f, "BalconySlab", new Vector3(x, by, 0.6f), new Vector3(2.4f, 0.15f, 1.2f), plinth, false);
                            var g = Box(f, "BalconyGlass", new Vector3(x, by + 0.55f, 1.18f), new Vector3(2.4f, 0.95f, 0.03f), balGlass, false);
                            g.layer = 2;
                            NoShadows(g);
                            Box(f, "BalconyRail", new Vector3(x, by + 1.05f, 1.18f), new Vector3(2.4f, 0.05f, 0.06f), steel, false);
                        }
                    }
                if (!front) continue;

                // Entrance: glass doors in a dark surround, a canopy and the block's name
                Box(f, "EntranceSurround", new Vector3(0f, 1.5f, 0.04f), new Vector3(doorHalf * 2f, 3f, 0.08f), dark, false);
                var door = Box(f, "EntranceGlass", new Vector3(0f, 1.2f, 0.09f), new Vector3(doorHalf * 2f - 0.6f, 2.4f, 0.03f), balGlass, false);
                door.layer = 2;
                Box(f, "DoorBar", new Vector3(0f, 1.2f, 0.11f), new Vector3(0.06f, 2.4f, 0.03f), steel, false);
                NoShadows(Box(f, "Canopy", new Vector3(0f, 3.1f, 0.9f), new Vector3(doorHalf * 2f + 1f, 0.15f, 1.8f), dark));
                Label(f, "Name", p.Label.ToUpperInvariant(), new Vector3(0f, 3.25f, 1.81f), 180f, 0.04f, Color.white);
                Box(f, "NumberPad", new Vector3(doorHalf + 0.3f, 1.3f, 0.1f), new Vector3(0.25f, 0.35f, 0.05f), steel, false);
            }

            // Roof: lift overrun and a few vents
            Box(t, "LiftOverrun", new Vector3(0f, H + 1.25f, 0f), new Vector3(3f, 2.5f, 3f), plinth);
            for (int i = 0; i < 3; i++)
                Box(t, "Vent", new Vector3(-W / 3f + i * W / 3f, H + 0.5f, -D / 4f), new Vector3(1f, 1f, 1f), steel, false);
        }
    }
}
