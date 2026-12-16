using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// A generic "Fitness Centre" gym (sized by its <see cref="Placement"/>, 6 m tall): a full-height glass front with reception and
    /// cardio machines looking out, and a free-weights area at the back. Authored around its own centre
    /// with the entrance on local +Z.
    /// </summary>
    public static class GymBuilder
    {
        const float H = 6f;
        static float W, D, HX, HZ;
        const float DoorX0 = -1.2f, DoorX1 = 1.2f;

        public static void Build(Transform parent, Placement plan, System.Random rng)
        {
            W = plan.W; D = plan.D; HX = W / 2f; HZ = D / 2f;
            var t = Group(parent, "Fitness Centre", new Vector3(plan.X, 0f, plan.Z), plan.Yaw);
            var clad = Palette.Get("Gym_Cladding", new Color(0.86f, 0.87f, 0.88f), 0.3f);
            var teal = Palette.Get("Gym_Teal", new Color(0.0f, 0.55f, 0.55f), 0.45f);
            var rubber = Palette.Get("Gym_Rubber", new Color(0.16f, 0.16f, 0.17f), 0.15f);
            var timber = Palette.Get("Gym_Timber", new Color(0.7f, 0.55f, 0.38f), 0.5f);
            var steel = Palette.Get("Steel", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.9f);
            var black = Palette.Get("BlackPlastic", new Color(0.08f, 0.08f, 0.09f), 0.5f);
            var glass = Palette.Transparent("Glass", new Color(0.75f, 0.88f, 0.95f, 0.18f));
            var mirror = Palette.Get("Mirror", new Color(0.8f, 0.85f, 0.88f), 0.98f, 1f);
            var screen = Palette.Emissive("Gym_Screen", new Color(0.3f, 0.7f, 0.9f), 0.9f);
            var white = Palette.Get("White", new Color(0.93f, 0.93f, 0.92f), 0.5f);

            // --- Shell
            Box(t, "Floor", new Vector3(0f, -0.075f, 0f), new Vector3(W, 0.15f, D), rubber);
            Box(t, "EntranceFloor", new Vector3(0f, 0.002f, HZ - 3f), new Vector3(6f, 0.004f, 6f), timber, false);
            Box(t, "Wall_Back", new Vector3(0f, H / 2f, -HZ + 0.15f), new Vector3(W, H, 0.3f), clad);
            Box(t, "Wall_West", new Vector3(-HX + 0.15f, H / 2f, 0f), new Vector3(0.3f, H, D), clad);
            Box(t, "Wall_East", new Vector3(HX - 0.15f, H / 2f, 0f), new Vector3(0.3f, H, D), clad);
            foreach (int s in new[] { -1, 1 })
            {
                Box(t, "TealBand", new Vector3(s * (HX + 0.01f), 4.6f, 0f), new Vector3(0.02f, 0.6f, D), teal, false);
                for (float z = -HZ + 3f; z < HZ - 2f; z += 4f)
                    Box(t, "SideWindow", new Vector3(s * (HX + 0.01f), 2.6f, z), new Vector3(0.02f, 1.6f, 2.4f),
                        Palette.Get("TowerGlass", new Color(0.1f, 0.16f, 0.22f), 0.95f, 0.6f), false);
            }
            Box(t, "TealBand", new Vector3(0f, 4.6f, -HZ - 0.01f), new Vector3(W, 0.6f, 0.02f), teal, false);

            // Full-height glass front
            const float glassTop = 4.8f;
            Pane(t, -HX + 0.3f, DoorX0, glassTop, glass);
            Pane(t, DoorX1, HX - 0.3f, glassTop, glass);
            Pane(t, DoorX0, DoorX1, glassTop, glass, 2.6f);
            foreach (float px in new[] { -HX + 0.3f, -6f, -3.2f, DoorX0, DoorX1, 3.2f, 6f, HX - 0.3f })
                Box(t, "Mullion", new Vector3(px, glassTop / 2f, HZ - 0.1f), new Vector3(0.12f, glassTop, 0.16f), black);
            Box(t, "Transom", new Vector3(0f, 2.6f, HZ - 0.1f), new Vector3(W - 0.6f, 0.1f, 0.16f), black, false);
            Box(t, "Fascia", new Vector3(0f, (glassTop + H) / 2f, HZ - 0.1f), new Vector3(W + 0.2f, H - glassTop, 0.35f), teal);
            Label(t, "FasciaText", "FITNESS CENTRE", new Vector3(0f, 5.4f, HZ + 0.09f), 180f, 0.1f, Color.white);
            Box(t, "Canopy", new Vector3(0f, 2.9f, HZ + 1f), new Vector3(4f, 0.15f, 2f), teal, false);
            Label(t, "OpenText", "OPEN 24/7", new Vector3(0f, 2.82f, HZ + 2.02f), 180f, 0.03f, Color.white);

            NoShadows(Box(t, "Roof", new Vector3(0f, H + 0.1f, 0f), new Vector3(W, 0.2f, D), white));
            NoShadows(Box(t, "RoofEdge", new Vector3(0f, H + 0.35f, 0f), new Vector3(W + 0.2f, 0.3f, D + 0.2f), clad, false));
            NoShadows(Box(t, "RoofPlant", new Vector3(-4f, H + 0.9f, -6f), new Vector3(3f, 1.4f, 2f), steel));
            NoShadows(Box(t, "RoofPlant", new Vector3(3f, H + 0.7f, -8f), new Vector3(2f, 1f, 2f), steel));

            // --- Reception and turnstiles, just inside the door (to the west)
            Box(t, "ReceptionDesk", new Vector3(-5.5f, 0.55f, HZ - 3.5f), new Vector3(3.2f, 1.1f, 0.8f), teal);
            Box(t, "ReceptionTop", new Vector3(-5.5f, 1.12f, HZ - 3.5f), new Vector3(3.3f, 0.04f, 0.9f), white, false);
            Box(t, "ReceptionScreen", new Vector3(-5.5f, 1.35f, HZ - 3.8f), new Vector3(0.5f, 0.35f, 0.04f), screen, false);
            for (int i = 0; i < 3; i++)
            {
                float x = -1.8f + i * 1.8f;
                Box(t, "Turnstile", new Vector3(x, 0.5f, HZ - 5.5f), new Vector3(0.25f, 1f, 1f), steel);
            }

            // --- Cardio rows looking out through the glass (east half of the front)
            for (int r = 0; r < 2; r++)
                for (int i = 0; i < 5; i++)
                {
                    var p = new Vector3(2.4f + i * 1.4f, 0f, HZ - 2.6f - r * 2.8f);
                    if (r == 0) Treadmill(t, p, black, steel, screen);
                    else Bike(t, p, black, steel, screen);
                }
            for (int i = 0; i < 3; i++)
                Treadmill(t, new Vector3(-7.5f + i * 1.4f, 0f, HZ - 7f), black, steel, screen);

            // --- Free weights at the back
            Box(t, "MirrorWall", new Vector3(0f, 1.6f, -HZ + 0.32f), new Vector3(W - 1f, 2.4f, 0.03f), mirror, false);
            Box(t, "WeightsMat", new Vector3(0f, 0.005f, -HZ + 5f), new Vector3(W - 1f, 0.01f, 9f), Palette.Get("Gym_Mat", new Color(0.1f, 0.1f, 0.11f), 0.1f), false);

            // Dumbbell rack along the back wall
            var rack = Group(t, "DumbbellRack", new Vector3(0f, 0f, -HZ + 1f));
            Box(rack, "Frame", new Vector3(0f, 0.45f, 0f), new Vector3(7f, 0.9f, 0.7f), black);
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 10; i++)
                {
                    float size = 0.14f + i * 0.012f;
                    var pos = new Vector3(-3.15f + i * 0.7f, 0.9f + size / 2f, -0.15f + row * 0.3f);
                    Cyl(rack, "Handle", pos, 0.04f, 0.32f, steel, false, Quaternion.Euler(0f, 0f, 90f));
                    Cyl(rack, "Weight", pos + new Vector3(-0.17f, 0f, 0f), size, 0.08f, black, false, Quaternion.Euler(0f, 0f, 90f));
                    Cyl(rack, "Weight", pos + new Vector3(0.17f, 0f, 0f), size, 0.08f, black, false, Quaternion.Euler(0f, 0f, 90f));
                }

            // Squat racks and benches with barbells
            foreach (float x in new[] { -6.5f, 6.5f })
                SquatRack(t, new Vector3(x, 0f, -HZ + 3f), steel, black);
            foreach (float x in new[] { -2.5f, 2.5f })
                Bench(t, new Vector3(x, 0f, -HZ + 5.5f), black, steel, teal);

            // Kettlebells and exercise mats on the west side
            var bell = Palette.Get("Kettlebell", new Color(0.12f, 0.12f, 0.13f), 0.4f);
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector3(-HX + 0.7f, 0f, -2f + i * 0.6f);
                float s = 0.22f + i * 0.03f;
                Ball(t, "Kettlebell", p + new Vector3(0f, s / 2f, 0f), Vector3.one * s, bell, false);
                Cyl(t, "KettlebellHandle", p + new Vector3(0f, s + 0.04f, 0f), s * 0.6f, 0.03f, bell, false, Quaternion.Euler(90f, 0f, 0f));
            }
            var matColors = new[] { teal, Palette.Get("Gym_Purple", new Color(0.45f, 0.25f, 0.6f), 0.2f), Palette.Get("Gym_Orange", new Color(0.95f, 0.5f, 0.1f), 0.2f) };
            for (int i = 0; i < 6; i++)
                Box(t, "YogaMat", new Vector3(-6.2f + (i % 3) * 1.1f, 0.006f, 1.5f - (i / 3) * 2.4f), new Vector3(0.6f, 0.01f, 1.8f), matColors[rng.Next(matColors.Length)], false);
            for (int i = 0; i < 4; i++)
                Ball(t, "SwissBall", new Vector3(-3.6f, 0.33f, -2.5f + i * 0.9f), Vector3.one * 0.65f, matColors[i % matColors.Length], false);

            // Water fountain, lockers sign and a few TVs
            Box(t, "WaterFountain", new Vector3(HX - 0.5f, 0.5f, -2f), new Vector3(0.4f, 1f, 0.5f), steel);
            Box(t, "ChangingDoor", new Vector3(HX - 0.31f, 1.05f, -6f), new Vector3(0.02f, 2.1f, 1f), teal, false);
            Label(t, "ChangingText", "CHANGING ROOMS", new Vector3(HX - 0.33f, 2.4f, -6f), -90f, 0.025f, Color.white);
            foreach (float x in new[] { -5f, 0f, 5f })
            {
                Box(t, "TV", new Vector3(x, 3.6f, -HZ + 0.4f), new Vector3(1.6f, 0.9f, 0.06f), black, false);
                Box(t, "TVScreen", new Vector3(x, 3.6f, -HZ + 0.44f), new Vector3(1.5f, 0.82f, 0.01f), screen, false);
            }
            Label(t, "WallSlogan", "STRONGER EVERY DAY", new Vector3(0f, 4.7f, -HZ + 0.32f), 180f, 0.06f, new Color(0f, 0.55f, 0.55f));

            // Lighting
            var panel = Palette.Emissive("LightPanel", new Color(1f, 0.98f, 0.92f), 1.6f);
            for (float x = -6f; x <= 6.1f; x += 4f)
                NoShadows(Box(t, "LightStrip", new Vector3(x, H - 0.02f, 0f), new Vector3(0.3f, 0.03f, D - 3f), panel, false));
            Props.PointLight(t, new Vector3(0f, 4.8f, 6f), 14f, 1f, Color.white);
            Props.PointLight(t, new Vector3(0f, 4.8f, -6f), 14f, 1f, Color.white);

            // Bike rack outside
            for (int i = 0; i < 4; i++)
                Cyl(t, "BikeHoop", new Vector3(HX - 2.5f, 0.4f, HZ + 0.6f + i * 0.8f), 0.8f, 0.05f, steel, false, Quaternion.Euler(0f, 0f, 90f));
        }

        static void Pane(Transform t, float x0, float x1, float top, Material glass, float bottom = 0f)
        {
            var g = Box(t, "Glass", new Vector3((x0 + x1) / 2f, (top + bottom) / 2f, HZ - 0.1f), new Vector3(x1 - x0, top - bottom, 0.04f), glass);
            g.layer = 2;
            NoShadows(g);
        }

        /// <summary>A treadmill; the runner faces local +Z.</summary>
        static void Treadmill(Transform t, Vector3 pos, Material black, Material steel, Material screen)
        {
            var g = Group(t, "Treadmill", pos);
            Box(g, "Deck", new Vector3(0f, 0.12f, -0.2f), new Vector3(0.8f, 0.24f, 1.9f), black);
            Box(g, "Belt", new Vector3(0f, 0.245f, -0.2f), new Vector3(0.55f, 0.01f, 1.7f), Palette.Get("Gym_Rubber", new Color(0.16f, 0.16f, 0.17f), 0.15f), false);
            for (int s = -1; s <= 1; s += 2)
                Box(g, "Upright", new Vector3(0.36f * s, 0.75f, 0.65f), new Vector3(0.06f, 1.1f, 0.08f), steel, false);
            Box(g, "Console", new Vector3(0f, 1.3f, 0.65f), new Vector3(0.8f, 0.3f, 0.12f), black, false);
            Box(g, "ConsoleScreen", new Vector3(0f, 1.32f, 0.58f), new Vector3(0.4f, 0.22f, 0.01f), screen, false);
        }

        /// <summary>An exercise bike; the rider faces local +Z.</summary>
        static void Bike(Transform t, Vector3 pos, Material black, Material steel, Material screen)
        {
            var g = Group(t, "ExerciseBike", pos);
            Box(g, "Base", new Vector3(0f, 0.05f, 0f), new Vector3(0.5f, 0.1f, 1.1f), black);
            Cyl(g, "Flywheel", new Vector3(0f, 0.38f, 0.35f), 0.5f, 0.08f, steel, false, Quaternion.Euler(0f, 0f, 90f));
            Box(g, "SeatPost", new Vector3(0f, 0.5f, -0.3f), new Vector3(0.06f, 0.8f, 0.06f), steel, false);
            Box(g, "Seat", new Vector3(0f, 0.92f, -0.3f), new Vector3(0.22f, 0.06f, 0.3f), black, false);
            Box(g, "Column", new Vector3(0f, 0.7f, 0.45f), new Vector3(0.08f, 1f, 0.08f), black, false);
            Box(g, "Handlebar", new Vector3(0f, 1.15f, 0.42f), new Vector3(0.5f, 0.05f, 0.05f), steel, false);
            Box(g, "Screen", new Vector3(0f, 1.25f, 0.5f), new Vector3(0.25f, 0.16f, 0.02f), screen, false);
        }

        static void SquatRack(Transform t, Vector3 pos, Material steel, Material black)
        {
            var g = Group(t, "SquatRack", pos);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Box(g, "Post", new Vector3(0.6f * sx, 1.15f, 0.6f * sz), new Vector3(0.08f, 2.3f, 0.08f), black);
            for (int sx = -1; sx <= 1; sx += 2)
                Box(g, "TopBar", new Vector3(0.6f * sx, 2.3f, 0f), new Vector3(0.08f, 0.08f, 1.28f), black, false);
            Barbell(g, new Vector3(0f, 1.45f, 0.6f), steel, black);
            Box(g, "Platform", new Vector3(0f, 0.015f, 0f), new Vector3(2.4f, 0.03f, 2.4f), Palette.Get("Gym_Timber", new Color(0.7f, 0.55f, 0.38f), 0.5f), false);
        }

        static void Bench(Transform t, Vector3 pos, Material black, Material steel, Material pad)
        {
            var g = Group(t, "WeightBench", pos);
            Box(g, "Pad", new Vector3(0f, 0.45f, 0f), new Vector3(0.32f, 0.08f, 1.2f), pad);
            Box(g, "Legs", new Vector3(0f, 0.2f, 0f), new Vector3(0.25f, 0.4f, 1.0f), black, false);
            for (int s = -1; s <= 1; s += 2)
                Box(g, "Upright", new Vector3(0.35f * s, 0.6f, -0.45f), new Vector3(0.06f, 1.2f, 0.06f), black, false);
            Barbell(g, new Vector3(0f, 1.15f, -0.45f), steel, black);
        }

        static void Barbell(Transform t, Vector3 pos, Material steel, Material black)
        {
            Cyl(t, "Bar", pos, 0.04f, 2.0f, steel, false, Quaternion.Euler(0f, 0f, 90f));
            for (int s = -1; s <= 1; s += 2)
                Cyl(t, "Plate", pos + new Vector3(0.75f * s, 0f, 0f), 0.42f, 0.06f, black, false, Quaternion.Euler(0f, 0f, 90f));
        }
    }
}
