using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// "Freshway" supermarket, sized by its <see cref="Placement"/>: a long, shallow store with the glass front along
    /// one long side (local +Z), checkouts beside the doors, two long shelf runs, fridges along the back wall and fruit
    /// at one end. Authored around its own centre: x across the front (W), z front to back (D).
    /// </summary>
    public static class SupermarketBuilder
    {
        const float H = 5f, DoorHalf = 1.5f, GlassTop = 3.2f;

        static readonly string[] AisleNames = { "1  BAKERY", "2  SNACKS", "3  DRINKS", "4  HOUSEHOLD" };

        public static void Build(Transform parent, System.Random rng, Placement plan)
        {
            float W = plan.W, D = plan.D, X0 = -W / 2f, X1 = W / 2f, Z0 = -D / 2f, Z1 = D / 2f;
            var t = Group(parent, "Freshway Supermarket", new Vector3(plan.X, 0f, plan.Z), plan.Yaw);
            var wall = Palette.Get("SM_Wall", new Color(0.9f, 0.9f, 0.88f), 0.2f);
            var green = Palette.Get("SM_Green", new Color(0.1f, 0.5f, 0.24f), 0.4f);
            var floor = Palette.Get("SM_Floor", new Color(0.88f, 0.88f, 0.86f), 0.7f);
            var shelf = Palette.Get("ShelfMetal", new Color(0.82f, 0.83f, 0.84f), 0.5f, 0.4f);
            var black = Palette.Get("BlackPlastic", new Color(0.08f, 0.08f, 0.09f), 0.5f);
            var glass = Palette.Transparent("Glass", new Color(0.75f, 0.88f, 0.95f, 0.18f));
            var white = Palette.Get("White", new Color(0.93f, 0.93f, 0.92f), 0.5f);

            // --- Shell
            Box(t, "Floor", new Vector3(0f, -0.075f, 0f), new Vector3(W, 0.15f, D), floor);
            Box(t, "Wall_Back", new Vector3(0f, H / 2f, Z0 + 0.1f), new Vector3(W, H, 0.2f), wall);
            Box(t, "Wall_End", new Vector3(X0 + 0.1f, H / 2f, 0f), new Vector3(0.2f, H, D), wall);
            Box(t, "Wall_End", new Vector3(X1 - 0.1f, H / 2f, 0f), new Vector3(0.2f, H, D), wall);
            foreach (float sx in new[] { X0 - 0.01f, X1 + 0.01f })
                Box(t, "OuterStripe", new Vector3(sx, 3.9f, 0f), new Vector3(0.02f, 0.5f, D), green, false);
            Box(t, "OuterStripe", new Vector3(0f, 3.9f, Z0 - 0.01f), new Vector3(W, 0.5f, 0.02f), green, false);

            Pane(t, X0 + 0.2f, -DoorHalf, Z1, glass);
            Pane(t, DoorHalf, X1 - 0.2f, Z1, glass);
            for (float px = X0 + 0.2f; px < -DoorHalf; px += 3.2f) Mullion(t, px, Z1, green);
            for (float px = X1 - 0.2f; px > DoorHalf; px -= 3.2f) Mullion(t, px, Z1, green);
            Mullion(t, -DoorHalf, Z1, green);
            Mullion(t, DoorHalf, Z1, green);
            Box(t, "DoorHeader", new Vector3(0f, (2.7f + GlassTop) / 2f, Z1 - 0.1f), new Vector3(DoorHalf * 2f, GlassTop - 2.7f, 0.2f), green);
            Box(t, "Fascia", new Vector3(0f, (GlassTop + H) / 2f, Z1 - 0.1f), new Vector3(W + 0.2f, H - GlassTop, 0.3f), green);
            Label(t, "Logo", "FRESHWAY", new Vector3(0f, 4.3f, Z1 + 0.07f), 180f, 0.14f, Color.white);
            Label(t, "LogoSub", "S U P E R M A R K E T", new Vector3(0f, 3.5f, Z1 + 0.07f), 180f, 0.035f, new Color(0.85f, 1f, 0.85f));
            Ball(t, "LogoLeaf", new Vector3(-5.4f, 4.3f, Z1 + 0.1f), new Vector3(0.7f, 1.1f, 0.1f),
                Palette.Get("LeafBright", new Color(0.55f, 0.85f, 0.3f), 0.4f), false);
            Label(t, "EntranceText", "ENTRANCE", new Vector3(0f, 2.95f, Z1 + 0.02f), 180f, 0.022f, Color.white);
            // The name again on the end walls, seen from the roundabout and the gardens
            Box(t, "EndSign", new Vector3(X1 + 0.06f, 4.3f, 0f), new Vector3(0.1f, 1.1f, D * 0.7f), green, false);
            Label(t, "EndSignText", "FRESHWAY", new Vector3(X1 + 0.12f, 4.3f, 0f), -90f, 0.09f, Color.white);
            Box(t, "EndSign", new Vector3(X0 - 0.06f, 4.3f, 0f), new Vector3(0.1f, 1.1f, D * 0.7f), green, false);
            Label(t, "EndSignText", "FRESHWAY", new Vector3(X0 - 0.12f, 4.3f, 0f), 90f, 0.09f, Color.white);

            NoShadows(Box(t, "Roof", new Vector3(0f, H + 0.075f, 0f), new Vector3(W, 0.15f, D), white));
            NoShadows(Box(t, "RoofEdge", new Vector3(0f, H + 0.3f, 0f), new Vector3(W + 0.3f, 0.3f, D + 0.3f), green, false));

            // --- Checkouts beside the doors
            var conveyor = Palette.Get("Conveyor", new Color(0.12f, 0.12f, 0.12f), 0.6f);
            var tillGlow = Palette.Emissive("TillScreen", new Color(0.3f, 0.8f, 0.5f), 0.8f);
            var laneLight = Palette.Emissive("LaneLight", new Color(0.4f, 1f, 0.5f), 1.4f);
            float[] lanes = { -7.5f, -4.5f, 4.5f, 7.5f };
            float cz = Z1 - 2.2f;
            for (int i = 0; i < lanes.Length; i++)
            {
                float x = lanes[i];
                Box(t, "CheckoutCounter", new Vector3(x, 0.45f, cz), new Vector3(0.9f, 0.9f, 2f), green);
                Box(t, "Conveyor", new Vector3(x, 0.91f, cz - 0.25f), new Vector3(0.6f, 0.02f, 1.3f), conveyor, false);
                Box(t, "Till", new Vector3(x, 1.05f, cz + 0.7f), new Vector3(0.4f, 0.25f, 0.35f), black, false);
                Box(t, "TillScreen", new Vector3(x - 0.3f, 1.3f, cz + 0.7f), new Vector3(0.04f, 0.25f, 0.32f), tillGlow, false);
                Cyl(t, "LanePole", new Vector3(x + 0.38f, 1.2f, cz - 1f), 0.05f, 2.4f, shelf, false);
                Box(t, "LaneLight", new Vector3(x + 0.38f, 2.5f, cz - 1f), new Vector3(0.32f, 0.32f, 0.08f), laneLight, false);
                Label(t, "LaneNumber", (i + 1).ToString(), new Vector3(x + 0.38f, 2.5f, cz - 1.05f), 0f, 0.035f, new Color(0.05f, 0.3f, 0.1f));
            }

            // --- Two long shelf runs parallel to the front, broken by a cross aisle in the middle
            var productMats = new Material[10];
            for (int i = 0; i < productMats.Length; i++)
                productMats[i] = Palette.Get("Product" + i, Color.HSVToRGB(i / 10f, 0.65f, 0.9f), 0.45f);
            float shelfX0 = X0 + 6f, shelfX1 = X1 - 2.5f;
            float[] runZ = { Z0 + 2.9f, Z0 + 5.4f };
            foreach (float rz in runZ)
                foreach (var (a, b) in new[] { (shelfX0, -1f), (1f, shelfX1) })
                    ShelfRun(t, (a + b) / 2f, rz, b - a, shelf, green, productMats, rng);
            for (int a = 0; a < AisleNames.Length; a++)
            {
                float x = shelfX0 + 2f + a * (shelfX1 - shelfX0 - 4f) / (AisleNames.Length - 1);
                float z = (runZ[0] + runZ[1]) / 2f;
                Box(t, "AisleSign", new Vector3(x, 3.0f, z), new Vector3(1.8f, 0.45f, 0.05f), green, false);
                Box(t, "AisleSignHanger", new Vector3(x, 4.1f, z), new Vector3(0.03f, 1.8f, 0.03f), shelf, false);
                Label(t, "AisleText", AisleNames[a], new Vector3(x, 3.0f, z + 0.03f), 180f, 0.022f, Color.white);
                Label(t, "AisleText", AisleNames[a], new Vector3(x, 3.0f, z - 0.03f), 0f, 0.022f, Color.white);
            }

            // --- Fridges along the back wall
            var fridgeGlow = Palette.Emissive("FridgeGlow", new Color(0.75f, 0.88f, 1f), 0.9f);
            int fridges = Mathf.FloorToInt((shelfX1 - shelfX0) / 4f);
            for (int i = 0; i < fridges; i++)
            {
                float x = shelfX0 + 2f + i * 4f;
                Box(t, "Fridge", new Vector3(x, 1.1f, Z0 + 0.6f), new Vector3(3.9f, 2.2f, 0.8f), white);
                Box(t, "FridgeGlass", new Vector3(x, 1.1f, Z0 + 1.01f), new Vector3(3.6f, 1.8f, 0.02f), fridgeGlow, false);
                Box(t, "FridgeDoorBar", new Vector3(x, 1.1f, Z0 + 1.03f), new Vector3(0.05f, 1.8f, 0.02f), shelf, false);
            }
            string[] fridgeSigns = { "DAIRY", "MEAT & FISH", "FROZEN" };
            for (int i = 0; i < fridgeSigns.Length; i++)
                Label(t, "FridgeSign", fridgeSigns[i], new Vector3(shelfX0 + 3f + i * (shelfX1 - shelfX0 - 6f) / 2f, 2.6f, Z0 + 1.05f), 180f, 0.045f, green.color);

            // --- Fruit and veg at the west end
            var crate = Palette.Get("CrateWood", new Color(0.62f, 0.45f, 0.28f), 0.2f);
            (string name, Color color)[] produce =
            {
                ("APPLES", new Color(0.8f, 0.1f, 0.1f)), ("ORANGES", new Color(1f, 0.55f, 0.05f)),
                ("LEMONS", new Color(1f, 0.9f, 0.2f)),
            };
            for (int p = 0; p < produce.Length; p++)
            {
                float z = Z0 + 1.6f + p * 2.4f;
                Box(t, "ProduceTable", new Vector3(X0 + 1.4f, 0.42f, z), new Vector3(1.6f, 0.84f, 2f), crate);
                var fruit = Palette.Get("Fruit_" + produce[p].name, produce[p].color, 0.6f);
                for (int i = 0; i < 4; i++)
                    for (int j = 0; j < 5; j++)
                        Ball(t, "Fruit", new Vector3(X0 + 1.4f - 0.54f + i * 0.36f, 0.94f, z - 0.8f + j * 0.4f), Vector3.one * 0.2f, fruit, false);
                Label(t, "ProduceSign", produce[p].name, new Vector3(X0 + 2.22f, 0.55f, z), -90f, 0.025f, Color.white);
            }

            var basket = Palette.Get("Basket", new Color(0.8f, 0.15f, 0.15f), 0.5f);
            for (int i = 0; i < 4; i++)
                Box(t, "Basket", new Vector3(2.3f, 0.12f + i * 0.2f, Z1 - 0.8f), new Vector3(0.45f, 0.2f, 0.35f), basket, false);

            // Lighting
            var strip = Palette.Emissive("LightPanel", new Color(1f, 0.98f, 0.92f), 1.6f);
            for (float z = Z0 + 1.8f; z < Z1 - 1f; z += 3f)
                NoShadows(Box(t, "LightStrip", new Vector3(0f, H - 0.02f, z), new Vector3(W - 2f, 0.03f, 0.3f), strip, false));
            for (float x = X0 + 5f; x < X1 - 2f; x += 10f)
                Props.PointLight(t, new Vector3(x, 4.2f, 0f), 11f, 0.9f, Color.white);

            // Trolleys outside, next to the doors
            for (int i = 0; i < 5; i++)
                Props.Trolley(t, new Vector3(2.6f + i * 0.35f, 0f, Z1 + 0.7f), 90f);
        }

        static void ShelfRun(Transform t, float x, float z, float len, Material shelf, Material green, Material[] productMats, System.Random rng)
        {
            var run = Group(t, "ShelfRun", new Vector3(x, 0f, z));
            int segments = Mathf.Max(2, Mathf.RoundToInt(len / 1.5f));
            float segLen = len / segments;
            Box(run, "Base", new Vector3(0f, 0.06f, 0f), new Vector3(len, 0.12f, 1f), shelf);
            Box(run, "Spine", new Vector3(0f, 1.0f, 0f), new Vector3(len, 1.9f, 0.05f), shelf);
            for (int s = -1; s <= 1; s += 2)
                for (int lv = 0; lv < 4; lv++)
                {
                    float sy = 0.15f + lv * 0.45f;
                    Box(run, "Shelf", new Vector3(0f, sy, 0.27f * s), new Vector3(len, 0.03f, 0.48f), shelf, false);
                    for (int seg = 0; seg < segments; seg++)
                    {
                        float h = 0.22f + (float)rng.NextDouble() * 0.16f;
                        Box(run, "Products", new Vector3(-len / 2f + segLen / 2f + seg * segLen, sy + 0.015f + h / 2f, 0.27f * s),
                            new Vector3(segLen - 0.07f, h, 0.4f), productMats[rng.Next(productMats.Length)], false);
                    }
                }
            foreach (int e in new[] { -1, 1 })
            {
                Box(run, "EndCap", new Vector3(e * (len / 2f + 0.25f), 0.65f, 0f), new Vector3(0.5f, 1.3f, 1f), green);
                Label(run, "EndCapText", "SALE", new Vector3(e * (len / 2f + 0.52f), 0.95f, 0f), e > 0 ? -90f : 90f, 0.035f, new Color(1f, 0.85f, 0.2f));
            }
        }

        static void Mullion(Transform t, float x, float z1, Material m)
            => Box(t, "Mullion", new Vector3(x, GlassTop / 2f, z1 - 0.1f), new Vector3(0.1f, GlassTop, 0.14f), m);

        static void Pane(Transform t, float x0, float x1, float z1, Material glass)
        {
            var g = Box(t, "Glass", new Vector3((x0 + x1) / 2f, GlassTop / 2f, z1 - 0.1f), new Vector3(x1 - x0, GlassTop, 0.04f), glass);
            g.layer = 2;
            NoShadows(g);
        }
    }
}
