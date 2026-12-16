using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>"Freshway" supermarket across the road: checkouts, shelf aisles, fridges, produce and a car park.</summary>
    public static class SupermarketBuilder
    {
        const float X0 = 2f, X1 = 38f, Z0 = -62f, Z1 = -32f, H = 6f;
        const float DoorX0 = 18.5f, DoorX1 = 21.5f;

        static readonly string[] AisleNames =
            { "1  BAKERY", "2  CEREAL", "3  SNACKS", "4  DRINKS", "5  PASTA & RICE", "6  TINS", "7  HOUSEHOLD" };

        public static void Build(Transform parent, System.Random rng)
        {
            var t = Group(parent, "Freshway Supermarket");
            var wall = Palette.Get("SM_Wall", new Color(0.9f, 0.9f, 0.88f), 0.2f);
            var green = Palette.Get("SM_Green", new Color(0.1f, 0.5f, 0.24f), 0.4f);
            var floor = Palette.Get("SM_Floor", new Color(0.88f, 0.88f, 0.86f), 0.7f);
            var shelf = Palette.Get("ShelfMetal", new Color(0.82f, 0.83f, 0.84f), 0.5f, 0.4f);
            var black = Palette.Get("BlackPlastic", new Color(0.08f, 0.08f, 0.09f), 0.5f);
            var glass = Palette.Transparent("Glass", new Color(0.75f, 0.88f, 0.95f, 0.18f));
            var asphalt = Palette.Get("LotAsphalt", new Color(0.22f, 0.22f, 0.24f), 0.25f);
            var white = Palette.Get("White", new Color(0.93f, 0.93f, 0.92f), 0.5f);
            float cx = (X0 + X1) / 2f, cz = (Z0 + Z1) / 2f;

            // --- Shell
            Box(t, "Floor", new Vector3(cx, -0.075f, cz), new Vector3(X1 - X0, 0.15f, Z1 - Z0), floor);
            Box(t, "Wall_Back", new Vector3(cx, H / 2f, Z0 + 0.1f), new Vector3(X1 - X0, H, 0.2f), wall);
            Box(t, "Wall_West", new Vector3(X0 + 0.1f, H / 2f, cz), new Vector3(0.2f, H, Z1 - Z0), wall);
            Box(t, "Wall_East", new Vector3(X1 - 0.1f, H / 2f, cz), new Vector3(0.2f, H, Z1 - Z0), wall);
            Box(t, "OuterStripe_W", new Vector3(X0 - 0.01f, 4.6f, cz), new Vector3(0.02f, 0.6f, Z1 - Z0), green, false);
            Box(t, "OuterStripe_E", new Vector3(X1 + 0.01f, 4.6f, cz), new Vector3(0.02f, 0.6f, Z1 - Z0), green, false);

            const float glassTop = 3.5f;
            Pane(t, X0 + 0.2f, DoorX0, glassTop, glass);
            Pane(t, DoorX1, X1 - 0.2f, glassTop, glass);
            for (float px = X0 + 0.2f; px < X1; px += 3f)
                if (px < DoorX0 - 0.2f || px > DoorX1 + 0.2f)
                    Box(t, "Mullion", new Vector3(px, glassTop / 2f, Z1 - 0.1f), new Vector3(0.1f, glassTop, 0.14f), green);
            Box(t, "Mullion", new Vector3(DoorX0, glassTop / 2f, Z1 - 0.1f), new Vector3(0.12f, glassTop, 0.14f), green);
            Box(t, "Mullion", new Vector3(DoorX1, glassTop / 2f, Z1 - 0.1f), new Vector3(0.12f, glassTop, 0.14f), green);
            Box(t, "DoorHeader", new Vector3((DoorX0 + DoorX1) / 2f, (3f + glassTop) / 2f, Z1 - 0.1f), new Vector3(DoorX1 - DoorX0, glassTop - 3f, 0.2f), green);
            Box(t, "Fascia", new Vector3(cx, (glassTop + H) / 2f, Z1 - 0.1f), new Vector3(X1 - X0 + 0.2f, H - glassTop, 0.3f), green);
            Label(t, "Logo", "FRESHWAY", new Vector3(cx, 5.0f, Z1 + 0.07f), 180f, 0.18f, Color.white);
            Label(t, "LogoSub", "S U P E R M A R K E T", new Vector3(cx, 3.95f, Z1 + 0.07f), 180f, 0.05f, new Color(0.85f, 1f, 0.85f));
            Ball(t, "LogoLeaf", new Vector3(cx + 7.2f, 5.0f, Z1 + 0.1f), new Vector3(0.9f, 1.4f, 0.1f),
                Palette.Get("LeafBright", new Color(0.55f, 0.85f, 0.3f), 0.4f), false);
            Label(t, "EntranceText", "ENTRANCE", new Vector3((DoorX0 + DoorX1) / 2f, 3.25f, Z1 + 0.02f), 180f, 0.025f, Color.white);

            NoShadows(Box(t, "Roof", new Vector3(cx, H + 0.075f, cz), new Vector3(X1 - X0, 0.15f, Z1 - Z0), white));
            NoShadows(Box(t, "RoofEdge", new Vector3(cx, H + 0.3f, cz), new Vector3(X1 - X0 + 0.3f, 0.3f, Z1 - Z0 + 0.3f), green, false));

            // --- Checkouts near the front (lanes 1-3 west of the doors, 4-6 east)
            var conveyor = Palette.Get("Conveyor", new Color(0.12f, 0.12f, 0.12f), 0.6f);
            var tillGlow = Palette.Emissive("TillScreen", new Color(0.3f, 0.8f, 0.5f), 0.8f);
            var laneLight = Palette.Emissive("LaneLight", new Color(0.4f, 1f, 0.5f), 1.4f);
            float[] lanes = { 6f, 10f, 14f, 26f, 30f, 34f };
            for (int i = 0; i < lanes.Length; i++)
            {
                float x = lanes[i];
                Box(t, "CheckoutCounter", new Vector3(x, 0.45f, -36.5f), new Vector3(0.9f, 0.9f, 3f), green);
                Box(t, "Conveyor", new Vector3(x, 0.91f, -36.9f), new Vector3(0.6f, 0.02f, 2.1f), conveyor, false);
                Box(t, "Till", new Vector3(x, 1.05f, -35.4f), new Vector3(0.4f, 0.25f, 0.35f), black, false);
                Box(t, "TillScreen", new Vector3(x - 0.3f, 1.3f, -35.4f), new Vector3(0.04f, 0.25f, 0.32f), tillGlow, false);
                Cyl(t, "LanePole", new Vector3(x + 0.38f, 1.2f, -38f), 0.05f, 2.4f, shelf, false);
                Box(t, "LaneLight", new Vector3(x + 0.38f, 2.5f, -38f), new Vector3(0.32f, 0.32f, 0.08f), laneLight, false);
                Label(t, "LaneNumber", (i + 1).ToString(), new Vector3(x + 0.38f, 2.5f, -38.05f), 0f, 0.035f, new Color(0.05f, 0.3f, 0.1f));
            }

            // --- Shelf aisles
            var productMats = new Material[10];
            for (int i = 0; i < productMats.Length; i++)
                productMats[i] = Palette.Get("Product" + i, Color.HSVToRGB(i / 10f, 0.65f, 0.9f), 0.45f);
            const float aisleZ0 = -55f, aisleZ1 = -41f;
            float aisleLen = aisleZ1 - aisleZ0, aisleMid = (aisleZ0 + aisleZ1) / 2f;
            for (int r = 0; r < 8; r++)
            {
                float x = 6.5f + r * 4f;
                var run = Group(t, "ShelfRun", new Vector3(x, 0f, aisleMid));
                Box(run, "Base", new Vector3(0f, 0.06f, 0f), new Vector3(1f, 0.12f, aisleLen), shelf);
                Box(run, "Spine", new Vector3(0f, 1.0f, 0f), new Vector3(0.05f, 1.9f, aisleLen), shelf);
                for (int s = -1; s <= 1; s += 2)
                    for (int lv = 0; lv < 4; lv++)
                    {
                        float sy = 0.15f + lv * 0.45f;
                        Box(run, "Shelf", new Vector3(0.27f * s, sy, 0f), new Vector3(0.48f, 0.03f, aisleLen), shelf, false);
                        for (int seg = 0; seg < 8; seg++)
                        {
                            float h = 0.22f + (float)rng.NextDouble() * 0.16f;
                            Box(run, "Products", new Vector3(0.27f * s, sy + 0.015f + h / 2f, -aisleLen / 2f + 0.875f + seg * 1.75f),
                                new Vector3(0.4f, h, 1.68f), productMats[rng.Next(productMats.Length)], false);
                        }
                    }
                Box(run, "EndCap", new Vector3(0f, 0.65f, aisleLen / 2f + 0.25f), new Vector3(1f, 1.3f, 0.5f), green);
                Label(run, "EndCapText", "SALE", new Vector3(0f, 0.95f, aisleLen / 2f + 0.52f), 180f, 0.035f, new Color(1f, 0.85f, 0.2f));
            }
            for (int a = 0; a < AisleNames.Length; a++)
            {
                float x = 8.5f + a * 4f;
                Box(t, "AisleSign", new Vector3(x, 3.4f, -42f), new Vector3(1.8f, 0.45f, 0.05f), green, false);
                Box(t, "AisleSignHanger", new Vector3(x, 4.7f, -42f), new Vector3(0.03f, 2.15f, 0.03f), shelf, false);
                Label(t, "AisleText", AisleNames[a], new Vector3(x, 3.4f, -41.97f), 180f, 0.022f, Color.white);
                Label(t, "AisleText", AisleNames[a], new Vector3(x, 3.4f, -42.03f), 0f, 0.022f, Color.white);
            }

            // --- Fridges along the back wall
            var fridgeGlow = Palette.Emissive("FridgeGlow", new Color(0.75f, 0.88f, 1f), 0.9f);
            for (int i = 0; i < 8; i++)
            {
                float x = 4.5f + i * 4.1f;
                Box(t, "Fridge", new Vector3(x, 1.1f, -61.4f), new Vector3(4f, 2.2f, 0.8f), white);
                Box(t, "FridgeGlass", new Vector3(x, 1.1f, -60.99f), new Vector3(3.7f, 1.8f, 0.02f), fridgeGlow, false);
                Box(t, "FridgeDoorBar", new Vector3(x, 1.1f, -60.97f), new Vector3(0.05f, 1.8f, 0.02f), shelf, false);
            }
            Label(t, "FridgeSign", "DAIRY", new Vector3(8.6f, 2.7f, -60.95f), 180f, 0.05f, green.color);
            Label(t, "FridgeSign", "MEAT & FISH", new Vector3(20f, 2.7f, -60.95f), 180f, 0.05f, green.color);
            Label(t, "FridgeSign", "FROZEN", new Vector3(31.5f, 2.7f, -60.95f), 180f, 0.05f, green.color);

            // --- Produce along the west wall
            var crate = Palette.Get("CrateWood", new Color(0.62f, 0.45f, 0.28f), 0.2f);
            (string name, Color color)[] produce =
            {
                ("APPLES", new Color(0.8f, 0.1f, 0.1f)), ("ORANGES", new Color(1f, 0.55f, 0.05f)),
                ("LEMONS", new Color(1f, 0.9f, 0.2f)), ("LIMES", new Color(0.4f, 0.75f, 0.15f)),
            };
            for (int p = 0; p < produce.Length; p++)
            {
                float z = -43.5f - p * 3.4f;
                Box(t, "ProduceTable", new Vector3(3.6f, 0.42f, z), new Vector3(1.6f, 0.84f, 2.8f), crate);
                var fruit = Palette.Get("Fruit_" + produce[p].name, produce[p].color, 0.6f);
                for (int i = 0; i < 4; i++)
                    for (int j = 0; j < 7; j++)
                        Ball(t, "Fruit", new Vector3(3.6f - 0.54f + i * 0.36f, 0.94f, z - 1.17f + j * 0.39f), Vector3.one * 0.2f, fruit, false);
                Label(t, "ProduceSign", produce[p].name, new Vector3(4.42f, 0.55f, z), -90f, 0.025f, Color.white);
            }

            // Baskets by the door
            var basket = Palette.Get("Basket", new Color(0.8f, 0.15f, 0.15f), 0.5f);
            for (int i = 0; i < 4; i++)
                Box(t, "Basket", new Vector3(17.3f, 0.12f + i * 0.2f, -33.2f), new Vector3(0.45f, 0.2f, 0.35f), basket, false);

            // Lighting
            var strip = Palette.Emissive("LightPanel", new Color(1f, 0.98f, 0.92f), 1.6f);
            for (float x = 4.5f; x < X1; x += 4f)
                NoShadows(Box(t, "LightStrip", new Vector3(x, H - 0.02f, cz), new Vector3(0.3f, 0.03f, Z1 - Z0 - 2f), strip, false));
            Props.PointLight(t, new Vector3(12f, 5f, -47f), 18f, 1f, Color.white);
            Props.PointLight(t, new Vector3(28f, 5f, -47f), 18f, 1f, Color.white);
            Props.PointLight(t, new Vector3(20f, 4.5f, -36f), 14f, 0.8f, Color.white);

            // --- Car park in front, trolleys by the door, pole sign
            Box(t, "Lot", new Vector3(cx, -0.075f, (Z1 - 25f) / 2f), new Vector3(X1 - X0, 0.15f, -25f - Z1), asphalt);
            Props.ParkingRow(t, X0 + 0.5f, 6, -29.3f, 5f, 0f, 180f, 0.6f, rng);
            Props.ParkingRow(t, 22.5f, 6, -29.3f, 5f, 0f, 180f, 0.6f, rng);
            Box(t, "Walkway", new Vector3((DoorX0 + DoorX1) / 2f, 0.004f, -28.5f), new Vector3(DoorX1 - DoorX0, 0.008f, 7f),
                Palette.Get("LinePaint", new Color(0.95f, 0.95f, 0.92f), 0.3f), false);
            for (int i = 0; i < 5; i++)
                Props.Trolley(t, new Vector3(21.1f, 0f, -31.2f + i * 0.35f), 180f);

            var pole = Group(t, "PoleSign", new Vector3(39.6f, -0.15f, -26.5f));
            Cyl(pole, "Pole", new Vector3(0f, 4f, 0f), 0.35f, 8f, shelf);
            Box(pole, "Sign", new Vector3(0f, 7.6f, 0f), new Vector3(4f, 1.4f, 0.4f), green);
            Label(pole, "SignText_N", "FRESHWAY", new Vector3(0f, 7.6f, 0.22f), 180f, 0.07f, Color.white);
            Label(pole, "SignText_S", "FRESHWAY", new Vector3(0f, 7.6f, -0.22f), 0f, 0.07f, Color.white);
        }

        static void Pane(Transform t, float x0, float x1, float top, Material glass)
        {
            var g = Box(t, "Glass", new Vector3((x0 + x1) / 2f, top / 2f, Z1 - 0.1f), new Vector3(x1 - x0, top, 0.04f), glass);
            g.layer = 2;
            NoShadows(g);
        }
    }
}
