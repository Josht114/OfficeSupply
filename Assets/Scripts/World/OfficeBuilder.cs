using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// Builds a 24m x 18m office floor out of primitives:
    /// open-plan cubicles, glass meeting room, manager's office, break room, reception and lifts.
    /// Origin is the centre of the floor; +Z is north.
    /// </summary>
    public static class OfficeBuilder
    {
        public const float Width = 24f, Depth = 18f, Height = 3.2f;
        const float HalfW = Width / 2f, HalfD = Depth / 2f;
        const int IgnoreRaycastLayer = 2;

        static System.Random rng;

        // Materials
        static Material carpet, wall, ceiling, trim, wood, darkWood, metal, partition, black, screen, fabric,
            glass, sky, lightPanel, leaf, pot, tile, rug, white, paper, stone, accent, leatherSeat;

        public static Vector3 SpawnPoint => new Vector3(0f, 0.05f, -7.2f);

        /// <summary>Front entrance in the south wall.</summary>
        public const float DoorX = -3.2f, DoorW = 1.4f, DoorH = 2.4f;

        public static Transform Build(Transform parent = null)
        {
            rng = new System.Random(1234);
            LoadMaterials();

            var root = new GameObject("Office").transform;
            if (parent != null) root.SetParent(parent, false);

            Shell(Group(root, "Shell"));
            Cubicles(Group(root, "Open Plan"));
            MeetingRoom(Group(root, "Meeting Room"));
            ManagerOffice(Group(root, "Manager Office"));
            BreakRoom(Group(root, "Break Room"));
            Reception(Group(root, "Reception"));
            Decor(Group(root, "Decor"));
            Lighting(Group(root, "Lighting"));
            Exterior(Group(root, "Exterior"));
            return root;
        }

        static void LoadMaterials()
        {
            carpet = Palette.Get("Carpet", new Color(0.31f, 0.34f, 0.4f), 0.05f);
            wall = Palette.Get("Wall", new Color(0.88f, 0.87f, 0.84f), 0.1f);
            ceiling = Palette.Get("Ceiling", new Color(0.95f, 0.95f, 0.95f), 0.05f);
            trim = Palette.Get("Trim", new Color(0.28f, 0.28f, 0.3f), 0.3f);
            wood = Palette.Get("Wood", new Color(0.66f, 0.5f, 0.35f), 0.4f);
            darkWood = Palette.Get("DarkWood", new Color(0.3f, 0.18f, 0.1f), 0.5f);
            metal = Palette.Get("Metal", new Color(0.6f, 0.62f, 0.65f), 0.6f, 0.8f);
            partition = Palette.Get("Partition", new Color(0.42f, 0.5f, 0.6f), 0.05f);
            black = Palette.Get("BlackPlastic", new Color(0.08f, 0.08f, 0.09f), 0.5f);
            screen = Palette.Emissive("Screen", new Color(0.25f, 0.5f, 0.85f), 1.2f);
            fabric = Palette.Get("ChairFabric", new Color(0.15f, 0.15f, 0.17f), 0.1f);
            glass = Palette.Transparent("Glass", new Color(0.75f, 0.88f, 0.95f, 0.18f));
            sky = Palette.Emissive("WindowSky", new Color(0.62f, 0.8f, 1f), 1.1f);
            lightPanel = Palette.Emissive("LightPanel", new Color(1f, 0.98f, 0.92f), 1.6f);
            leaf = Palette.Get("Leaf", new Color(0.2f, 0.48f, 0.22f), 0.3f);
            pot = Palette.Get("Pot", new Color(0.72f, 0.4f, 0.28f), 0.2f);
            tile = Palette.Get("Tile", new Color(0.82f, 0.82f, 0.8f), 0.6f);
            rug = Palette.Get("Rug", new Color(0.48f, 0.14f, 0.14f), 0.05f);
            white = Palette.Get("White", new Color(0.93f, 0.93f, 0.92f), 0.5f);
            paper = Palette.Get("Paper", new Color(0.98f, 0.98f, 0.96f), 0.1f);
            stone = Palette.Get("Stone", new Color(0.18f, 0.18f, 0.2f), 0.75f);
            accent = Palette.Get("Accent", new Color(0.12f, 0.35f, 0.55f), 0.4f);
            leatherSeat = Palette.Get("LeatherSeat", new Color(0.1f, 0.07f, 0.05f), 0.6f);
        }

        // ------------------------------------------------------------------ Shell
        static void Shell(Transform t)
        {
            Box(t, "Floor", new Vector3(0f, -0.05f, 0f), new Vector3(Width, 0.1f, Depth), carpet);
            var ceil = Box(t, "Ceiling", new Vector3(0f, Height + 0.05f, 0f), new Vector3(Width, 0.1f, Depth), ceiling);
            NoShadows(ceil); // let the sun in through the "skylight"

            float h = Height / 2f;
            Box(t, "Wall_North", new Vector3(0f, h, HalfD + 0.1f), new Vector3(Width + 0.4f, Height, 0.2f), wall);
            // South wall has the front entrance (x 2.9 .. 4.3)
            float doorL = DoorX - DoorW / 2f, doorR = DoorX + DoorW / 2f, wallEdge = HalfW + 0.2f;
            Box(t, "Wall_South_L", new Vector3((doorL - wallEdge) / 2f, h, -HalfD - 0.1f), new Vector3(doorL + wallEdge, Height, 0.2f), wall);
            Box(t, "Wall_South_R", new Vector3((doorR + wallEdge) / 2f, h, -HalfD - 0.1f), new Vector3(wallEdge - doorR, Height, 0.2f), wall);
            Box(t, "Wall_South_Header", new Vector3(DoorX, (DoorH + Height) / 2f, -HalfD - 0.1f), new Vector3(DoorW, Height - DoorH, 0.2f), wall);
            Box(t, "DoorFrame", new Vector3(DoorX, DoorH + 0.02f, -HalfD - 0.1f), new Vector3(DoorW + 0.04f, 0.04f, 0.24f), trim, false);
            Box(t, "Threshold", new Vector3(DoorX, -0.05f, -HalfD - 0.1f), new Vector3(DoorW, 0.1f, 0.2f), trim);
            Box(t, "Doormat", new Vector3(DoorX, 0.004f, -HalfD + 0.5f), new Vector3(1.3f, 0.008f, 0.8f), black, false);
            Box(t, "Wall_East", new Vector3(HalfW + 0.1f, h, 0f), new Vector3(0.2f, Height, Depth), wall);
            Box(t, "Wall_West", new Vector3(-HalfW - 0.1f, h, 0f), new Vector3(0.2f, Height, Depth), wall);

            // Baseboards
            Box(t, "Base_N", new Vector3(0f, 0.05f, HalfD - 0.01f), new Vector3(Width, 0.1f, 0.02f), trim, false);
            Box(t, "Base_S", new Vector3((doorL - HalfW) / 2f, 0.05f, -HalfD + 0.01f), new Vector3(doorL + HalfW, 0.1f, 0.02f), trim, false);
            Box(t, "Base_S", new Vector3((doorR + HalfW) / 2f, 0.05f, -HalfD + 0.01f), new Vector3(HalfW - doorR, 0.1f, 0.02f), trim, false);
            Box(t, "Base_E", new Vector3(HalfW - 0.01f, 0.05f, 0f), new Vector3(0.02f, 0.1f, Depth), trim, false);
            Box(t, "Base_W", new Vector3(-HalfW + 0.01f, 0.05f, 0f), new Vector3(0.02f, 0.1f, Depth), trim, false);

            // Windows (north and west walls, plus the manager's east wall)
            for (float x = -10f; x <= 10.1f; x += 2.5f)
                Window(t, new Vector3(x, 1.75f, HalfD), 180f);
            for (float z = -4.5f; z <= 7.6f; z += 2.5f)
                Window(t, new Vector3(-HalfW, 1.75f, z), 90f);
            Window(t, new Vector3(HalfW, 1.75f, -6f), -90f);

            // Lifts on the south wall
            var lifts = Group(t, "Lifts");
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -1.3f : 1.3f;
                Box(lifts, "LiftFrame", new Vector3(x, 1.15f, -HalfD + 0.03f), new Vector3(1.3f, 2.3f, 0.06f), trim, false);
                Box(lifts, "LiftDoor_L", new Vector3(x - 0.29f, 1.1f, -HalfD + 0.065f), new Vector3(0.57f, 2.15f, 0.02f), metal, false);
                Box(lifts, "LiftDoor_R", new Vector3(x + 0.29f, 1.1f, -HalfD + 0.065f), new Vector3(0.57f, 2.15f, 0.02f), metal, false);
            }
            Box(lifts, "CallPanel", new Vector3(0f, 1.1f, -HalfD + 0.03f), new Vector3(0.12f, 0.25f, 0.04f), metal, false);
            Box(lifts, "CallButton", new Vector3(0f, 1.1f, -HalfD + 0.055f), new Vector3(0.04f, 0.04f, 0.02f),
                Palette.Emissive("ButtonGlow", new Color(1f, 0.7f, 0.2f), 2f), false);

            // Tiled floor under the break room
            Box(t, "BreakTile", new Vector3(8.5f, 0.002f, 0f), new Vector3(7f, 0.004f, 6f), tile, false);
        }

        static void Window(Transform parent, Vector3 pos, float yaw)
        {
            var w = Group(parent, "Window", pos, yaw);
            // Local +z points into the room.
            Box(w, "Frame", new Vector3(0f, 0f, 0.02f), new Vector3(1.9f, 1.6f, 0.04f), trim, false);
            Box(w, "Sky", new Vector3(0f, 0f, 0.045f), new Vector3(1.7f, 1.4f, 0.01f), sky, false);
            Box(w, "Mullion", new Vector3(0f, 0f, 0.055f), new Vector3(0.05f, 1.4f, 0.02f), trim, false);
            Box(w, "Sill", new Vector3(0f, -0.82f, 0.1f), new Vector3(2f, 0.04f, 0.2f), white, false);
        }

        // ------------------------------------------------------------------ Open plan
        static void Cubicles(Transform t)
        {
            float[] xs = { -9.2f, -6.4f, -3.6f, -0.8f };
            float[] zs = { -2.6f, 1.4f, 5.4f };
            foreach (float z in zs)
                foreach (float x in xs)
                    Pod(t, new Vector3(x, 0f, z));
        }

        static void Pod(Transform parent, Vector3 center)
        {
            var pod = Group(parent, "Pod", center);
            Desk(pod, new Vector3(0f, 0f, -0.45f), 0f, 1.6f, wood);
            Desk(pod, new Vector3(0f, 0f, 0.45f), 180f, 1.6f, wood);

            Box(pod, "Partition_Center", new Vector3(0f, 0.625f, 0f), new Vector3(1.72f, 1.25f, 0.05f), partition);
            Box(pod, "PartitionCap", new Vector3(0f, 1.26f, 0f), new Vector3(1.74f, 0.02f, 0.07f), metal, false);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(pod, "Partition_Side", new Vector3(0.86f * s, 0.55f, 0f), new Vector3(0.05f, 1.1f, 1.7f), partition);
                Box(pod, "PartitionCap", new Vector3(0.86f * s, 1.11f, 0f), new Vector3(0.07f, 0.02f, 1.72f), metal, false);
            }
        }

        /// <summary>A desk whose user sits on local -Z facing +Z.</summary>
        static void Desk(Transform parent, Vector3 pos, float yaw, float width, Material top)
        {
            var d = Group(parent, "Desk", pos, yaw);
            Box(d, "Top", new Vector3(0f, 0.74f, 0f), new Vector3(width, 0.04f, 0.8f), top);
            Box(d, "Leg_L", new Vector3(-width / 2f + 0.03f, 0.36f, 0f), new Vector3(0.04f, 0.72f, 0.76f), metal);
            Box(d, "Leg_R", new Vector3(width / 2f - 0.03f, 0.36f, 0f), new Vector3(0.04f, 0.72f, 0.76f), metal);
            Box(d, "Modesty", new Vector3(0f, 0.45f, 0.36f), new Vector3(width - 0.1f, 0.5f, 0.02f), metal, false);

            // Monitor
            Box(d, "MonitorBase", new Vector3(0f, 0.765f, 0.22f), new Vector3(0.25f, 0.01f, 0.18f), black, false);
            Box(d, "MonitorStand", new Vector3(0f, 0.86f, 0.24f), new Vector3(0.06f, 0.2f, 0.04f), black, false);
            Box(d, "MonitorBezel", new Vector3(0f, 1.08f, 0.22f), new Vector3(0.62f, 0.38f, 0.03f), black, false);
            Box(d, "MonitorScreen", new Vector3(0f, 1.08f, 0.203f), new Vector3(0.58f, 0.34f, 0.004f), screen, false);

            Box(d, "Keyboard", new Vector3(0f, 0.77f, -0.12f), new Vector3(0.44f, 0.02f, 0.14f), black, false);
            Box(d, "Mouse", new Vector3(0.32f, 0.77f, -0.12f), new Vector3(0.06f, 0.02f, 0.1f), black, false);

            // Random clutter
            if (rng.NextDouble() < 0.7)
            {
                var mugColor = Color.HSVToRGB((float)rng.NextDouble(), 0.55f, 0.85f);
                Cyl(d, "Mug", new Vector3(-0.55f, 0.81f, 0.05f), 0.08f, 0.1f,
                    Palette.Get("Mug" + (int)(mugColor.r * 10) + (int)(mugColor.g * 10) + (int)(mugColor.b * 10), mugColor, 0.7f), false);
            }
            int papers = rng.Next(0, 4);
            for (int i = 0; i < papers; i++)
                Box(d, "Paper", new Vector3(-0.42f, 0.762f + i * 0.004f, -0.12f), new Vector3(0.21f, 0.003f, 0.297f), paper, false,
                    Quaternion.Euler(0f, (float)(rng.NextDouble() * 30 - 15), 0f));

            Chair(d, new Vector3((float)(rng.NextDouble() * 0.2 - 0.1), 0f, -0.7f), (float)(rng.NextDouble() * 40 - 20), false);
        }

        /// <summary>An office chair whose occupant faces local +Z.</summary>
        static void Chair(Transform parent, Vector3 pos, float yaw, bool executive)
        {
            var c = Group(parent, executive ? "ExecutiveChair" : "Chair", pos, yaw);
            var seatMat = executive ? leatherSeat : fabric;
            Box(c, "Base_A", new Vector3(0f, 0.05f, 0f), new Vector3(0.6f, 0.04f, 0.07f), black, false, Quaternion.Euler(0f, 45f, 0f));
            Box(c, "Base_B", new Vector3(0f, 0.05f, 0f), new Vector3(0.6f, 0.04f, 0.07f), black, false, Quaternion.Euler(0f, -45f, 0f));
            Cyl(c, "Pole", new Vector3(0f, 0.25f, 0f), 0.05f, 0.4f, metal, false);
            Box(c, "Seat", new Vector3(0f, 0.47f, 0f), new Vector3(0.5f, 0.08f, 0.48f), seatMat);
            float backH = executive ? 0.85f : 0.55f;
            Box(c, "Back", new Vector3(0f, 0.52f + backH / 2f, -0.24f), new Vector3(0.48f, backH, 0.07f), seatMat, true,
                Quaternion.Euler(-8f, 0f, 0f));
        }

        // ------------------------------------------------------------------ Meeting room (NE)
        static void MeetingRoom(Transform t)
        {
            // Glass walls: along z = 3 (x 5..12) and along x = 5 (z 4.3..9), door gap at z 3..4.3
            GlassWall(t, new Vector3(8.5f, 0f, 3f), 7f, 0f);
            GlassWall(t, new Vector3(5f, 0f, 6.65f), 4.7f, 90f);
            Box(t, "Post", new Vector3(5f, Height / 2f, 3f), new Vector3(0.1f, Height, 0.1f), trim);
            Box(t, "Post", new Vector3(5f, Height / 2f, 4.3f), new Vector3(0.1f, Height, 0.1f), trim);
            Box(t, "DoorHeader", new Vector3(5f, 2.75f, 3.65f), new Vector3(0.1f, 0.9f, 1.3f), trim);
            Label(t, "Sign", "MEETING ROOM", new Vector3(4.94f, 2.75f, 3.65f), 90f, 0.025f, Color.white);

            Box(t, "TableTop", new Vector3(8.8f, 0.75f, 6f), new Vector3(3.6f, 0.06f, 1.3f), darkWood);
            Box(t, "TableLeg", new Vector3(7.6f, 0.36f, 6f), new Vector3(0.2f, 0.72f, 0.8f), metal);
            Box(t, "TableLeg", new Vector3(10f, 0.36f, 6f), new Vector3(0.2f, 0.72f, 0.8f), metal);
            for (int i = 0; i < 3; i++)
            {
                float x = 7.6f + i * 1.2f;
                Chair(t, new Vector3(x, 0f, 4.95f), 0f, false);
                Chair(t, new Vector3(x, 0f, 7.05f), 180f, false);
            }
            Chair(t, new Vector3(11.0f, 0f, 6f), -90f, true);

            Box(t, "TV", new Vector3(HalfW - 0.04f, 1.6f, 6f), new Vector3(0.06f, 1.0f, 1.7f), black, false);
            Box(t, "TVScreen", new Vector3(HalfW - 0.075f, 1.6f, 6f), new Vector3(0.01f, 0.92f, 1.62f),
                Palette.Emissive("TVScreen", new Color(0.15f, 0.35f, 0.6f), 1.3f), false);
            Label(t, "TVText", "Q4 SYNERGY REVIEW", new Vector3(HalfW - 0.085f, 1.75f, 6f), 90f, 0.03f, Color.white);

            Plant(t, new Vector3(11.4f, 0f, 8.4f), 1.2f);
        }

        static void GlassWall(Transform parent, Vector3 basePos, float length, float yaw)
        {
            var g = Group(parent, "GlassWall", basePos, yaw);
            var pane = Box(g, "Glass", new Vector3(0f, Height / 2f, 0f), new Vector3(length, Height, 0.04f), glass);
            pane.layer = IgnoreRaycastLayer; // camera can see through without snapping in
            NoShadows(pane);
            Box(g, "BottomRail", new Vector3(0f, 0.05f, 0f), new Vector3(length, 0.1f, 0.08f), trim, false);
            Box(g, "Frosting", new Vector3(0f, 1.2f, 0f), new Vector3(length, 0.12f, 0.045f), white, false);
        }

        // ------------------------------------------------------------------ Manager office (SE)
        static void ManagerOffice(Transform t)
        {
            float h = Height / 2f;
            Box(t, "Wall_N", new Vector3(8.5f, h, -3f), new Vector3(7f, Height, 0.2f), wall);
            Box(t, "Wall_W_South", new Vector3(5f, h, -6.8f), new Vector3(0.2f, Height, 4.4f), wall);
            Box(t, "Wall_W_North", new Vector3(5f, h, -3.3f), new Vector3(0.2f, Height, 0.6f), wall);
            Box(t, "DoorHeader", new Vector3(5f, 2.75f, -4.1f), new Vector3(0.2f, 0.9f, 1f), wall);
            Box(t, "DoorFrame", new Vector3(5f, 2.29f, -4.1f), new Vector3(0.24f, 0.04f, 1.04f), darkWood, false);
            Box(t, "Nameplate", new Vector3(4.88f, 1.6f, -3.45f), new Vector3(0.02f, 0.12f, 0.35f), Palette.Get("Gold", new Color(0.8f, 0.65f, 0.3f), 0.8f, 1f), false);
            Label(t, "NameText", "MANAGER", new Vector3(4.865f, 1.6f, -3.45f), 90f, 0.012f, new Color(0.1f, 0.08f, 0.05f));

            Box(t, "Rug", new Vector3(8.8f, 0.005f, -6f), new Vector3(3.5f, 0.01f, 2.6f), rug, false);
            Desk(t, new Vector3(8.8f, 0f, -6.6f), 0f, 2.2f, darkWood);
            // Swap the generic chair for an executive one
            var desk = t.GetChild(t.childCount - 1);
            var plainChair = desk.Find("Chair");
            if (plainChair != null) Object.DestroyImmediate(plainChair.gameObject);
            Chair(desk, new Vector3(0f, 0f, -0.75f), 0f, true);

            Chair(t, new Vector3(8.2f, 0f, -5.3f), 180f, false);
            Chair(t, new Vector3(9.4f, 0f, -5.3f), 180f, false);

            // Bookshelf on the east wall
            if (ModelShapes.Has("Bookcase")) ModelShapes.Furniture(t, "Bookcase", new Vector3(HalfW - 0.22f, 0f, -4.4f), -90f);
            else
            {
                var shelf = Group(t, "Bookshelf", new Vector3(HalfW - 0.2f, 0f, -4.4f), -90f);
                Box(shelf, "Back", new Vector3(0f, 1.1f, -0.18f), new Vector3(1.8f, 2.2f, 0.04f), darkWood);
                Box(shelf, "Side_L", new Vector3(-0.88f, 1.1f, 0f), new Vector3(0.04f, 2.2f, 0.38f), darkWood);
                Box(shelf, "Side_R", new Vector3(0.88f, 1.1f, 0f), new Vector3(0.04f, 2.2f, 0.38f), darkWood);
                for (int s = 0; s < 5; s++)
                {
                    float y = 0.05f + s * 0.52f;
                    Box(shelf, "Shelf", new Vector3(0f, y, 0f), new Vector3(1.76f, 0.03f, 0.36f), darkWood, false);
                    if (s == 4) break;
                    float x = -0.8f;
                    while (x < 0.75f)
                    {
                        float bw = 0.04f + (float)rng.NextDouble() * 0.05f;
                        float bh = 0.28f + (float)rng.NextDouble() * 0.14f;
                        var c = Color.HSVToRGB((float)rng.NextDouble(), 0.5f, 0.55f);
                        Box(shelf, "Book", new Vector3(x + bw / 2f, y + 0.015f + bh / 2f, 0f), new Vector3(bw, bh, 0.24f),
                            Palette.Get("Book" + rng.Next(0, 6), c, 0.3f), false);
                        x += bw + 0.005f;
                        if (rng.NextDouble() < 0.08) x += 0.15f;
                    }
                }
            }

            Plant(t, new Vector3(5.6f, 0f, -8.4f), 1.4f);
            Plant(t, new Vector3(11.4f, 0f, -8.4f), 1.0f);
        }

        // ------------------------------------------------------------------ Break room (E)
        static void BreakRoom(Transform t)
        {
            float x = HalfW - 0.4f;
            Box(t, "Cabinets", new Vector3(x, 0.45f, -0.1f), new Vector3(0.7f, 0.9f, 3.8f), white);
            Box(t, "Countertop", new Vector3(x, 0.92f, -0.1f), new Vector3(0.74f, 0.04f, 3.84f), stone);
            Box(t, "UpperCabinets", new Vector3(HalfW - 0.18f, 2.0f, -0.1f), new Vector3(0.35f, 0.7f, 3.8f), white, false);
            Box(t, "Sink", new Vector3(x, 0.941f, 1f), new Vector3(0.5f, 0.004f, 0.4f), metal, false);
            Box(t, "Tap", new Vector3(x + 0.22f, 1.05f, 1f), new Vector3(0.03f, 0.22f, 0.03f), metal, false);

            Box(t, "CoffeeMachine", new Vector3(x, 1.13f, -1.3f), new Vector3(0.35f, 0.38f, 0.3f), black);
            Box(t, "CoffeeLight", new Vector3(x - 0.176f, 1.25f, -1.3f), new Vector3(0.005f, 0.03f, 0.03f),
                Palette.Emissive("RedLight", new Color(1f, 0.15f, 0.1f), 3f), false);
            Box(t, "Microwave", new Vector3(x, 1.09f, -0.2f), new Vector3(0.38f, 0.3f, 0.5f), metal);
            Box(t, "MicrowaveDoor", new Vector3(x - 0.192f, 1.09f, -0.25f), new Vector3(0.005f, 0.22f, 0.32f), black, false);

            Box(t, "Fridge", new Vector3(HalfW - 0.42f, 1f, 2.45f), new Vector3(0.75f, 2f, 0.75f), metal);
            Box(t, "FridgeHandle", new Vector3(HalfW - 0.81f, 1.2f, 2.2f), new Vector3(0.03f, 0.6f, 0.03f), black, false);

            Box(t, "VendingMachine", new Vector3(7.2f, 0.95f, -2.48f), new Vector3(1f, 1.9f, 0.8f),
                Palette.Get("VendingRed", new Color(0.7f, 0.1f, 0.12f), 0.5f));
            Box(t, "VendingWindow", new Vector3(7.05f, 1.15f, -2.075f), new Vector3(0.62f, 1.2f, 0.01f),
                Palette.Emissive("VendingGlow", new Color(0.9f, 0.85f, 0.7f), 0.9f), false);

            // Water cooler
            Box(t, "CoolerBody", new Vector3(5.7f, 0.5f, -2.5f), new Vector3(0.35f, 1f, 0.35f), white);
            Cyl(t, "CoolerBottle", new Vector3(5.7f, 1.23f, -2.5f), 0.28f, 0.45f,
                Palette.Transparent("WaterBottle", new Color(0.4f, 0.65f, 0.95f, 0.45f), 0.9f), false);

            // Café tables
            CafeTable(t, new Vector3(8f, 0f, 1f));
            CafeTable(t, new Vector3(8f, 0f, -1.1f));
        }

        static void CafeTable(Transform parent, Vector3 pos)
        {
            var g = Group(parent, "CafeTable", pos);
            Cyl(g, "Top", new Vector3(0f, 0.74f, 0f), 0.9f, 0.04f, white);
            Cyl(g, "Pole", new Vector3(0f, 0.37f, 0f), 0.08f, 0.72f, metal, false);
            Cyl(g, "Foot", new Vector3(0f, 0.015f, 0f), 0.5f, 0.03f, metal, false);
            Chair(g, new Vector3(-0.75f, 0f, 0f), 90f, false);
            Chair(g, new Vector3(0.75f, 0f, 0f), -90f, false);
        }

        // ------------------------------------------------------------------ Reception (SW)
        static void Reception(Transform t)
        {
            Box(t, "FrontPanel", new Vector3(-6f, 0.55f, -6.1f), new Vector3(3f, 1.1f, 0.1f), accent);
            Box(t, "Counter", new Vector3(-6f, 1.12f, -6.15f), new Vector3(3.1f, 0.04f, 0.4f), white);
            Box(t, "SidePanel", new Vector3(-7.5f, 0.55f, -6.6f), new Vector3(0.1f, 1.1f, 1f), accent);
            Desk(t, new Vector3(-6f, 0f, -6.75f), 0f, 2.6f, white);

            Box(t, "LogoBacking", new Vector3(-6f, 2.2f, -HalfD + 0.03f), new Vector3(4.2f, 0.8f, 0.04f), accent, false);
            Label(t, "Logo", "OFFICE SUPPLY CO.", new Vector3(-6f, 2.2f, -HalfD + 0.06f), 180f, 0.06f, Color.white);

            // Waiting area
            if (ModelShapes.Has("Sofa") && ModelShapes.Has("CoffeeTable"))
            {
                ModelShapes.Furniture(t, "Sofa", new Vector3(-10.4f, 0f, -7.6f), 0f, null, ("Sofa", accent));
                ModelShapes.Furniture(t, "CoffeeTable", new Vector3(-10.4f, 0f, -6.3f), 0f, new Vector3(1f, 0.57f, 1f));
            }
            else
            {
                var sofa = Group(t, "Sofa", new Vector3(-10.4f, 0f, -7.6f), 0f);
                Box(sofa, "Seat", new Vector3(0f, 0.22f, 0f), new Vector3(2f, 0.44f, 0.85f), accent);
                Box(sofa, "Back", new Vector3(0f, 0.6f, -0.35f), new Vector3(2f, 0.5f, 0.2f), accent);
                Box(sofa, "Arm_L", new Vector3(-0.95f, 0.35f, 0f), new Vector3(0.15f, 0.35f, 0.85f), accent);
                Box(sofa, "Arm_R", new Vector3(0.95f, 0.35f, 0f), new Vector3(0.15f, 0.35f, 0.85f), accent);
                Box(t, "CoffeeTable", new Vector3(-10.4f, 0.22f, -6.3f), new Vector3(1.2f, 0.04f, 0.6f), darkWood);
                Box(t, "CoffeeTableBase", new Vector3(-10.4f, 0.1f, -6.3f), new Vector3(1f, 0.2f, 0.4f), black);
            }
            Box(t, "Magazine", new Vector3(-10.6f, 0.245f, -6.3f), new Vector3(0.2f, 0.01f, 0.28f),
                Palette.Get("Magazine", new Color(0.9f, 0.75f, 0.2f), 0.4f), false, Quaternion.Euler(0f, 12f, 0f));
            Plant(t, new Vector3(-11.4f, 0f, -8.4f), 1.3f);
        }

        // ------------------------------------------------------------------ Decor
        static void Decor(Transform t)
        {
            Plant(t, new Vector3(-11.4f, 0f, 8.4f), 1.3f);
            Plant(t, new Vector3(2.6f, 0f, 8.4f), 1.1f);
            Plant(t, new Vector3(2.6f, 0f, -2.0f), 0.9f);

            // Structural columns
            Box(t, "Column", new Vector3(2.6f, Height / 2f, -4.5f), new Vector3(0.5f, Height, 0.5f), wall);
            Box(t, "Column", new Vector3(2.6f, Height / 2f, 4.5f), new Vector3(0.5f, Height, 0.5f), wall);

            // Copier
            var copier = Group(t, "Copier", new Vector3(3.3f, 0f, 0.8f), -90f);
            Box(copier, "Body", new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 1f, 0.7f), white);
            Box(copier, "Lid", new Vector3(0f, 1.02f, 0f), new Vector3(0.85f, 0.04f, 0.65f), stone, false);
            Box(copier, "Panel", new Vector3(0.25f, 1.05f, 0.28f), new Vector3(0.3f, 0.04f, 0.12f),
                Palette.Emissive("CopierPanel", new Color(0.3f, 0.9f, 0.5f), 1f), false);
            Box(copier, "Tray", new Vector3(-0.52f, 0.7f, 0f), new Vector3(0.18f, 0.02f, 0.4f), stone, false);
            Box(copier, "TrayPaper", new Vector3(-0.52f, 0.715f, 0f), new Vector3(0.16f, 0.01f, 0.3f), paper, false);

            // Filing cabinets along the west wall
            for (int i = 0; i < 3; i++)
            {
                float z = -0.6f + i * 0.5f;
                Box(t, "FilingCabinet", new Vector3(-HalfW + 0.3f, 0.45f, z), new Vector3(0.5f, 0.9f, 0.46f), metal);
                for (int d = 0; d < 3; d++)
                    Box(t, "Handle", new Vector3(-HalfW + 0.555f, 0.2f + d * 0.28f, z), new Vector3(0.02f, 0.02f, 0.12f), black, false);
            }

            // Whiteboard by the columns
            Box(t, "Whiteboard", new Vector3(2.6f, 1.5f, 4.24f), new Vector3(1.4f, 0.9f, 0.02f),
                Palette.Get("Whiteboard", Color.white, 0.85f), false);
            Label(t, "WhiteboardText", "TODO:\nsynergise\nleverage\ncircle back", new Vector3(2.6f, 1.5f, 4.225f), 0f, 0.012f,
                new Color(0.1f, 0.2f, 0.6f));
        }

        static void Plant(Transform parent, Vector3 pos, float size)
        {
            var p = Group(parent, "Plant", pos);
            Cyl(p, "Pot", new Vector3(0f, 0.2f * size, 0f), 0.35f * size, 0.4f * size, pot);
            Cyl(p, "Soil", new Vector3(0f, 0.405f * size, 0f), 0.31f * size, 0.01f, Palette.Get("Soil", new Color(0.2f, 0.13f, 0.08f), 0.05f), false);
            Cyl(p, "Stem", new Vector3(0f, 0.65f * size, 0f), 0.04f * size, 0.5f * size, darkWood, false);
            Ball(p, "Leaves", new Vector3(0f, 0.95f * size, 0f), new Vector3(0.6f, 0.55f, 0.6f) * size, leaf, false);
            Ball(p, "Leaves", new Vector3(0.12f, 1.15f * size, 0.05f), new Vector3(0.4f, 0.4f, 0.4f) * size, leaf, false);
            Ball(p, "Leaves", new Vector3(-0.1f, 0.8f * size, -0.1f), new Vector3(0.4f, 0.35f, 0.4f) * size, leaf, false);
        }

        // ------------------------------------------------------------------ Exterior
        static void Exterior(Transform t)
        {
            var facade = Palette.Get("Facade", new Color(0.56f, 0.58f, 0.62f), 0.3f);
            var towerGlass = Palette.Get("TowerGlass", new Color(0.1f, 0.16f, 0.22f), 0.95f, 0.6f);
            float h = Height + 0.1f;                 // top of the roof slab
            float ow = HalfW + 0.2f, od = HalfD + 0.2f; // outer faces of the walls

            // Cladding on the ground floor (south side leaves the doorway open)
            Box(t, "Clad_N", new Vector3(0f, h / 2f, od + 0.01f), new Vector3(Width + 0.44f, h, 0.02f), facade, false);
            Box(t, "Clad_W", new Vector3(-ow - 0.01f, h / 2f, 0f), new Vector3(0.02f, h, Depth + 0.4f), facade, false);
            Box(t, "Clad_E", new Vector3(ow + 0.01f, h / 2f, 0f), new Vector3(0.02f, h, Depth + 0.4f), facade, false);
            float dl = DoorX - DoorW / 2f, dr = DoorX + DoorW / 2f;
            Box(t, "Clad_S_L", new Vector3((dl - ow - 0.02f) / 2f, h / 2f, -od - 0.01f), new Vector3(dl + ow + 0.02f, h, 0.02f), facade, false);
            Box(t, "Clad_S_R", new Vector3((dr + ow + 0.02f) / 2f, h / 2f, -od - 0.01f), new Vector3(ow + 0.02f - dr, h, 0.02f), facade, false);
            Box(t, "Clad_S_Top", new Vector3(DoorX, (DoorH + h) / 2f, -od - 0.01f), new Vector3(DoorW, h - DoorH, 0.02f), facade, false);

            // Windows as seen from outside
            for (float x = -10f; x <= 10.1f; x += 2.5f)
                Box(t, "ExtWindow", new Vector3(x, 1.75f, od + 0.025f), new Vector3(1.7f, 1.4f, 0.02f), towerGlass, false);
            for (float z = -4.5f; z <= 7.6f; z += 2.5f)
                Box(t, "ExtWindow", new Vector3(-ow - 0.025f, 1.75f, z), new Vector3(0.02f, 1.4f, 1.7f), towerGlass, false);
            Box(t, "ExtWindow", new Vector3(ow + 0.025f, 1.75f, -6f), new Vector3(0.02f, 1.4f, 1.7f), towerGlass, false);
            foreach (float x in new[] { -10.5f, -8f, -5.5f, 0f, 2.5f, 5f, 7.5f, 10f })
                Box(t, "ExtWindow", new Vector3(x, 1.75f, -od - 0.025f), new Vector3(1.7f, 1.4f, 0.02f), towerGlass, false);

            // Upper floors: a tower with wrap-around glass bands (no shadows, so the office below stays sunlit)
            const float towerH = 12f;
            NoShadows(Box(t, "UpperFloors", new Vector3(0f, h + towerH / 2f, 0f), new Vector3(Width + 0.4f, towerH, Depth + 0.4f), facade));
            for (int f = 0; f < 4; f++)
                NoShadows(Box(t, "GlassBand", new Vector3(0f, h + 1.6f + f * 3f, 0f), new Vector3(Width + 0.46f, 1.8f, Depth + 0.46f), towerGlass, false));
            NoShadows(Box(t, "RoofParapet", new Vector3(0f, h + towerH + 0.3f, 0f), new Vector3(Width + 0.5f, 0.6f, Depth + 0.5f), trim, false));
            NoShadows(Box(t, "RoofPlant", new Vector3(-5f, h + towerH + 1.2f, 2f), new Vector3(4f, 1.8f, 3f), metal, false));
            NoShadows(Box(t, "RoofPlant", new Vector3(4f, h + towerH + 1f, -3f), new Vector3(2.5f, 1.4f, 2.5f), metal, false));

            // Entrance canopy and sign
            Box(t, "Canopy", new Vector3(DoorX, 2.7f, -od - 0.75f), new Vector3(2.8f, 0.12f, 1.5f), metal, false);
            Box(t, "SignBacking", new Vector3(5f, 2.75f, -od - 0.04f), new Vector3(6.2f, 0.7f, 0.04f), accent, false);
            Label(t, "FacadeSign", "OFFICE SUPPLY CO.", new Vector3(5f, 2.75f, -od - 0.065f), 0f, 0.07f, Color.white);
        }

        // ------------------------------------------------------------------ Lighting
        static void Lighting(Transform t)
        {
            for (float x = -10f; x <= 10.1f; x += 2.5f)
                for (float z = -7.5f; z <= 7.6f; z += 3f)
                {
                    var panel = Box(t, "LightPanel", new Vector3(x, Height - 0.015f, z), new Vector3(1.2f, 0.03f, 0.6f), lightPanel, false);
                    NoShadows(panel);
                }

            Vector3[] pts =
            {
                new Vector3(-7.5f, 2.8f, -3f), new Vector3(-7.5f, 2.8f, 3.5f),
                new Vector3(-1.5f, 2.8f, -3f), new Vector3(-1.5f, 2.8f, 3.5f),
                new Vector3(8.5f, 2.8f, 6f), new Vector3(8.5f, 2.8f, 0f),
                new Vector3(8.5f, 2.8f, -6f), new Vector3(-6f, 2.8f, -6.5f),
            };
            foreach (var p in pts)
            {
                var go = new GameObject("CeilingLight");
                go.transform.SetParent(t, false);
                go.transform.localPosition = p;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 9f;
                l.intensity = 1.1f;
                l.color = new Color(1f, 0.96f, 0.88f);
                l.shadows = LightShadows.None;
            }
        }
    }
}
