using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// "Coffee House": a small generic drive-thru coffee shop (12 x 9 m) with an outdoor terrace.
    /// Authored around its own centre with the shop front on local +Z and the drive-thru hatch on local -X.
    /// The terrace sits <see cref="TerraceZ0"/>..<see cref="TerraceZ1"/> in front of the building.
    /// </summary>
    public static class CoffeeShopBuilder
    {
        public const float W = 12f, D = 9f;
        const float H = 3.6f, HX = W / 2f, HZ = D / 2f;
        const float DoorX0 = -3.6f, DoorX1 = -2f;
        public const float TerraceZ0 = 9f, TerraceZ1 = 19f;

        public static void Build(Transform parent, Vector3 center, float yaw)
        {
            var t = Group(parent, "Coffee House", center, yaw);
            var brown = Palette.Get("CH_Brown", new Color(0.3f, 0.19f, 0.12f), 0.35f);
            var cream = Palette.Get("CH_Cream", new Color(0.93f, 0.88f, 0.78f), 0.3f);
            var wood = Palette.Get("CH_Wood", new Color(0.55f, 0.36f, 0.2f), 0.45f);
            var floorMat = Palette.Get("CH_Floor", new Color(0.42f, 0.3f, 0.2f), 0.55f);
            var steel = Palette.Get("Steel", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.9f);
            var black = Palette.Get("BlackPlastic", new Color(0.08f, 0.08f, 0.09f), 0.5f);
            var glass = Palette.Transparent("Glass", new Color(0.75f, 0.88f, 0.95f, 0.18f));
            var white = Palette.Get("White", new Color(0.93f, 0.93f, 0.92f), 0.5f);
            var sofa = Palette.Get("CH_Sofa", new Color(0.45f, 0.55f, 0.35f), 0.2f);
            var signCream = new Color(0.98f, 0.92f, 0.78f);

            // --- Shell
            Box(t, "Floor", new Vector3(0f, -0.075f, 0f), new Vector3(W, 0.15f, D), floorMat);
            Box(t, "Wall_Back", new Vector3(0f, H / 2f, -HZ + 0.1f), new Vector3(W, H, 0.2f), brown);
            Box(t, "Wall_East", new Vector3(HX - 0.1f, H / 2f, 0f), new Vector3(0.2f, H, D), brown);
            // West wall with the drive-thru hatch (hatch x span: z -2.6..-1.2, y 1.0..2.0)
            Box(t, "Wall_West_A", new Vector3(-HX + 0.1f, H / 2f, (-HZ - 2.6f) / 2f), new Vector3(0.2f, H, -2.6f + HZ), brown);
            Box(t, "Wall_West_B", new Vector3(-HX + 0.1f, H / 2f, (HZ - 1.2f) / 2f), new Vector3(0.2f, H, HZ + 1.2f), brown);
            Box(t, "Wall_West_Low", new Vector3(-HX + 0.1f, 0.5f, -1.9f), new Vector3(0.2f, 1f, 1.4f), brown);
            Box(t, "Wall_West_High", new Vector3(-HX + 0.1f, (2f + H) / 2f, -1.9f), new Vector3(0.2f, H - 2f, 1.4f), brown);
            var hatch = Box(t, "HatchGlass", new Vector3(-HX + 0.1f, 1.5f, -1.9f), new Vector3(0.03f, 1f, 1.4f), glass);
            hatch.layer = 2;
            NoShadows(hatch);
            Box(t, "HatchShelf", new Vector3(-HX - 0.1f, 1.0f, -1.9f), new Vector3(0.3f, 0.05f, 1.4f), steel, false);
            Box(t, "HatchCanopy", new Vector3(-HX - 0.45f, 2.6f, -1.9f), new Vector3(0.9f, 0.08f, 2.2f), brown, false);
            Label(t, "HatchText", "DRIVE THRU", new Vector3(-HX - 0.02f, 2.25f, -1.9f), 90f, 0.03f, signCream);

            // Cream band and lower cladding outside
            foreach (int s in new[] { -1, 1 })
                Box(t, "Band", new Vector3(s * (HX + 0.01f), 3.0f, 0f), new Vector3(0.02f, 0.4f, D), cream, false);
            Box(t, "Band", new Vector3(0f, 3.0f, -HZ - 0.01f), new Vector3(W, 0.4f, 0.02f), cream, false);

            // Shop front: glazing with a door
            const float glassTop = 2.7f;
            Pane(t, -HX + 0.2f, DoorX0, glassTop, glass);
            Pane(t, DoorX1, HX - 0.2f, glassTop, glass);
            foreach (float px in new[] { -HX + 0.2f, DoorX0, DoorX1, 1.5f, HX - 0.2f })
                Box(t, "Mullion", new Vector3(px, glassTop / 2f, HZ - 0.1f), new Vector3(0.1f, glassTop, 0.14f), black);
            Box(t, "DoorHeader", new Vector3((DoorX0 + DoorX1) / 2f, 2.45f, HZ - 0.1f), new Vector3(DoorX1 - DoorX0, 0.5f, 0.2f), black);
            Box(t, "Fascia", new Vector3(0f, (glassTop + H) / 2f, HZ - 0.1f), new Vector3(W + 0.2f, H - glassTop, 0.3f), brown);
            Label(t, "FasciaText", "COFFEE HOUSE", new Vector3(1.2f, 3.15f, HZ + 0.06f), 180f, 0.075f, signCream);
            Cup(t, new Vector3(-4.3f, 2.95f, HZ + 0.12f), 0.55f, cream, brown);
            Box(t, "Awning", new Vector3(0f, 2.75f, HZ + 0.6f), new Vector3(W, 0.08f, 1.2f), Palette.Get("CH_Awning", new Color(0.2f, 0.32f, 0.22f), 0.3f), false, Quaternion.Euler(-12f, 0f, 0f));

            NoShadows(Box(t, "Roof", new Vector3(0f, H + 0.075f, 0f), new Vector3(W, 0.15f, D), white));
            NoShadows(Box(t, "RoofEdge", new Vector3(0f, H + 0.25f, 0f), new Vector3(W + 0.2f, 0.25f, D + 0.2f), brown, false));

            // --- Counter along the back, with the till and machines
            Box(t, "Counter", new Vector3(-1f, 0.5f, -2.3f), new Vector3(7.5f, 1f, 0.8f), wood);
            Box(t, "CounterTop", new Vector3(-1f, 1.02f, -2.3f), new Vector3(7.6f, 0.04f, 0.9f), cream, false);
            Box(t, "CakeCabinet", new Vector3(1.6f, 1.3f, -2.3f), new Vector3(1.8f, 0.55f, 0.75f), Palette.Transparent("CabinetGlass", new Color(0.9f, 0.95f, 1f, 0.25f)), false);
            var cake = Palette.Get("Cake", new Color(0.9f, 0.75f, 0.55f), 0.3f);
            var choc = Palette.Get("Chocolate", new Color(0.3f, 0.17f, 0.1f), 0.4f);
            for (int i = 0; i < 4; i++)
                Cyl(t, "Cake", new Vector3(1.0f + i * 0.4f, 1.12f, -2.3f), 0.3f, 0.14f, i % 2 == 0 ? cake : choc, false);
            Box(t, "Till", new Vector3(-0.8f, 1.15f, -2.3f), new Vector3(0.4f, 0.25f, 0.35f), black, false);
            Box(t, "BackCounter", new Vector3(-1f, 0.5f, -HZ + 0.5f), new Vector3(7.5f, 1f, 0.6f), wood);
            for (int i = 0; i < 2; i++)
            {
                float x = -3.6f + i * 1.6f;
                var m = Group(t, "EspressoMachine", new Vector3(x, 1.0f, -HZ + 0.5f));
                Box(m, "Body", new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.6f, 0.5f), steel, false);
                Box(m, "Top", new Vector3(0f, 0.62f, 0f), new Vector3(0.9f, 0.04f, 0.5f), black, false);
                for (int g = -1; g <= 1; g += 2)
                    Cyl(m, "GroupHead", new Vector3(0.22f * g, 0.12f, 0.26f), 0.1f, 0.12f, black, false);
            }
            Box(t, "Grinder", new Vector3(-0.9f, 1.25f, -HZ + 0.5f), new Vector3(0.25f, 0.5f, 0.3f), black, false);
            for (int i = 0; i < 6; i++)
                Cup(t, new Vector3(0.2f + i * 0.25f, 1.0f, -HZ + 0.45f), 0.12f, white, brown);

            // Menu boards above the back counter
            var board = Palette.Get("Chalkboard", new Color(0.1f, 0.12f, 0.11f), 0.2f);
            string[] menus = { "ESPRESSO\nLATTE\nCAPPUCCINO", "FLAT WHITE\nMOCHA\nAMERICANO", "TEA\nHOT CHOC\nCAKES" };
            for (int i = 0; i < 3; i++)
            {
                float x = -3.6f + i * 1.7f;
                Box(t, "MenuBoard", new Vector3(x, 2.5f, -HZ + 0.22f), new Vector3(1.5f, 0.9f, 0.04f), board, false);
                Label(t, "MenuText", menus[i], new Vector3(x, 2.5f, -HZ + 0.25f), 180f, 0.018f, signCream);
            }

            // --- Seating
            for (int i = 0; i < 3; i++)
                Table(t, new Vector3(-4f + i * 2.6f, 0f, 1.8f), wood, black);
            bool models = ModelShapes.Has("Sofa") && ModelShapes.Has("CoffeeTable");
            for (int s = -1; s <= 1 && models; s += 2)
                ModelShapes.Furniture(t, "Sofa", new Vector3(HX - 0.65f, 0f, 0.3f + 0.82f * s), -90f, new Vector3(0.8f, 1f, 1f), ("Sofa", sofa));
            if (!models) Box(t, "Sofa", new Vector3(HX - 0.6f, 0.25f, 0.3f), new Vector3(0.8f, 0.5f, 3.2f), sofa);
            if (!models) Box(t, "SofaBack", new Vector3(HX - 0.3f, 0.65f, 0.3f), new Vector3(0.25f, 0.8f, 3.2f), sofa);
            if (models) ModelShapes.Furniture(t, "CoffeeTable", new Vector3(HX - 1.7f, 0f, 0.3f), 90f, null, ("Wood", wood));
            else Box(t, "CoffeeTable", new Vector3(HX - 1.6f, 0.22f, 0.3f), new Vector3(0.7f, 0.44f, 1.4f), wood);
            Box(t, "WindowBar", new Vector3(-1f, 1.05f, HZ - 0.45f), new Vector3(6f, 0.05f, 0.45f), wood, false);
            for (int i = 0; i < 5; i++)
                Stool(t, new Vector3(-3.6f + i * 1.3f, 0f, HZ - 1f), black);

            var lamp = Palette.Emissive("CH_Lamp", new Color(1f, 0.8f, 0.55f), 1.5f);
            for (int i = 0; i < 4; i++)
            {
                float x = -4.5f + i * 3f;
                Cyl(t, "PendantCord", new Vector3(x, H - 0.4f, 0.8f), 0.02f, 0.8f, black, false);
                NoShadows(Ball(t, "PendantLamp", new Vector3(x, H - 0.85f, 0.8f), Vector3.one * 0.3f, lamp, false));
            }
            Props.PointLight(t, new Vector3(-2f, 2.8f, 0f), 9f, 0.9f, new Color(1f, 0.85f, 0.65f));
            Props.PointLight(t, new Vector3(3f, 2.8f, 0f), 8f, 0.8f, new Color(1f, 0.85f, 0.65f));

            // --- Terrace in front: tables with parasols, planters and an A-board
            var parasol = Palette.Get("CH_Parasol", new Color(0.2f, 0.32f, 0.22f), 0.3f);
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 3; c++)
                {
                    var pos = new Vector3(-4f + c * 4f, 0f, TerraceZ0 + 2.5f + r * 4.5f);
                    Table(t, pos, wood, black);
                    Cyl(t, "ParasolPole", pos + new Vector3(0f, 1.25f, 0f), 0.05f, 2.5f, steel, false);
                    Cyl(t, "Parasol", pos + new Vector3(0f, 2.45f, 0f), 2.4f, 0.12f, parasol, false);
                }
            var planter = Palette.Get("CH_Planter", new Color(0.25f, 0.25f, 0.27f), 0.3f);
            var hedge = Palette.Get("Hedge", new Color(0.2f, 0.38f, 0.16f), 0.1f);
            foreach (float x in new[] { -6.5f, 6.5f })
            {
                Box(t, "Planter", new Vector3(x, 0.3f, (TerraceZ0 + TerraceZ1) / 2f), new Vector3(0.6f, 0.6f, TerraceZ1 - TerraceZ0 - 1f), planter);
                Box(t, "Hedge", new Vector3(x, 0.75f, (TerraceZ0 + TerraceZ1) / 2f), new Vector3(0.55f, 0.4f, TerraceZ1 - TerraceZ0 - 1.1f), hedge, false);
            }
            var aBoard = Group(t, "ABoard", new Vector3(1.5f, 0f, TerraceZ0 + 0.6f));
            Box(aBoard, "Front", new Vector3(0f, 0.5f, 0.12f), new Vector3(0.6f, 1f, 0.03f), board, false, Quaternion.Euler(-12f, 0f, 0f));
            Box(aBoard, "Back", new Vector3(0f, 0.5f, -0.12f), new Vector3(0.6f, 1f, 0.03f), board, true, Quaternion.Euler(12f, 0f, 0f));
            Label(aBoard, "Text", "FRESH\nCOFFEE\nINSIDE", new Vector3(0f, 0.55f, 0.135f), 180f, 0.015f, signCream)
                .transform.localRotation = Quaternion.Euler(-12f, 0f, 0f) * Quaternion.Euler(0f, 180f, 0f);     // leaning with the board
        }

        static void Pane(Transform t, float x0, float x1, float top, Material glass)
        {
            var g = Box(t, "Glass", new Vector3((x0 + x1) / 2f, top / 2f, HZ - 0.1f), new Vector3(x1 - x0, top, 0.04f), glass);
            g.layer = 2;
            NoShadows(g);
        }

        static void Table(Transform t, Vector3 pos, Material top, Material metal)
        {
            var g = Group(t, "CafeTable", pos);
            Cyl(g, "Top", new Vector3(0f, 0.74f, 0f), 0.8f, 0.04f, top);
            Cyl(g, "Leg", new Vector3(0f, 0.37f, 0f), 0.08f, 0.72f, metal, false);
            Cyl(g, "Foot", new Vector3(0f, 0.02f, 0f), 0.45f, 0.04f, metal, false);
            for (int s = -1; s <= 1; s += 2)
            {
                if (ModelShapes.Has("Chair")) { ModelShapes.Furniture(g, "Chair", new Vector3(0.75f * s, 0f, 0f), -90f * s, null, ("Wood", top)); continue; }
                Box(g, "Chair", new Vector3(0.75f * s, 0.45f, 0f), new Vector3(0.42f, 0.05f, 0.42f), top, false);
                Box(g, "ChairBack", new Vector3(0.95f * s, 0.7f, 0f), new Vector3(0.04f, 0.5f, 0.42f), top, false);
                Box(g, "ChairLegs", new Vector3(0.75f * s, 0.22f, 0f), new Vector3(0.36f, 0.44f, 0.36f), metal);
            }
        }

        static void Stool(Transform t, Vector3 pos, Material metal)
        {
            Cyl(t, "StoolSeat", pos + new Vector3(0f, 0.75f, 0f), 0.36f, 0.05f, metal, false);
            Cyl(t, "StoolLeg", pos + new Vector3(0f, 0.37f, 0f), 0.06f, 0.74f, metal);
        }

        /// <summary>A takeaway cup; <paramref name="size"/> is its height.</summary>
        static void Cup(Transform t, Vector3 basePos, float size, Material cup, Material lid)
        {
            Cyl(t, "Cup", basePos + new Vector3(0f, size * 0.42f, 0f), size * 0.55f, size * 0.84f, cup, false);
            Cyl(t, "CupLid", basePos + new Vector3(0f, size * 0.9f, 0f), size * 0.62f, size * 0.12f, lid, false);
            Cyl(t, "CupSleeve", basePos + new Vector3(0f, size * 0.45f, 0f), size * 0.57f, size * 0.25f, lid, false);
        }
    }
}
