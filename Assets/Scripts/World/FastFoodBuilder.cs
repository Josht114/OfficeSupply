using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// "Blaze Burger": a red-and-yellow drive-thru fast food restaurant (20 x 16 m).
    /// The layout is authored in its own coordinates (building x -38..-18, z -48..-32, shop front on +Z)
    /// and re-centred, so <see cref="Build"/> can place and rotate it anywhere.
    /// </summary>
    public static class FastFoodBuilder
    {
        const float X0 = -38f, X1 = -18f, Z0 = -48f, Z1 = -32f, H = 4.5f;
        const float DoorX0 = -25f, DoorX1 = -23f;
        static readonly Vector3 LayoutCenter = new Vector3((X0 + X1) / 2f, 0f, (Z0 + Z1) / 2f);

        /// <summary>Builds the restaurant centred on <paramref name="center"/>; yaw 0 puts the shop front on +Z.</summary>
        public static void Build(Transform parent, Vector3 center, float yaw)
        {
            var root = Group(parent, "Blaze Burger", center, yaw);
            var t = Group(root, "Layout", -LayoutCenter);
            var red = Palette.Get("BB_Red", new Color(0.78f, 0.08f, 0.06f), 0.35f);
            var yellow = Palette.Get("BB_Yellow", new Color(1f, 0.76f, 0.05f), 0.4f);
            var floor = Palette.Get("BB_Floor", new Color(0.93f, 0.88f, 0.78f), 0.55f);
            var redTile = Palette.Get("BB_RedTile", new Color(0.7f, 0.1f, 0.08f), 0.6f);
            var white = Palette.Get("White", new Color(0.93f, 0.93f, 0.92f), 0.5f);
            var steel = Palette.Get("Steel", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.9f);
            var black = Palette.Get("BlackPlastic", new Color(0.08f, 0.08f, 0.09f), 0.5f);
            var glass = Palette.Transparent("Glass", new Color(0.75f, 0.88f, 0.95f, 0.18f));
            float cx = (X0 + X1) / 2f, cz = (Z0 + Z1) / 2f;

            // --- Shell
            Box(t, "Floor", new Vector3(cx, -0.075f, cz), new Vector3(X1 - X0, 0.15f, Z1 - Z0), floor);
            Box(t, "CounterRunway", new Vector3(-28f, 0.002f, -41.1f), new Vector3(12f, 0.004f, 1.4f), redTile, false);
            Box(t, "Wall_Back", new Vector3(cx, H / 2f, Z0 + 0.1f), new Vector3(X1 - X0, H, 0.2f), red);
            Box(t, "Wall_West", new Vector3(X0 + 0.1f, H / 2f, cz), new Vector3(0.2f, H, Z1 - Z0), red);
            Box(t, "Wall_East", new Vector3(X1 - 0.1f, H / 2f, cz), new Vector3(0.2f, H, Z1 - Z0), red);
            Box(t, "InnerStripe_W", new Vector3(X0 + 0.21f, 1.0f, cz), new Vector3(0.02f, 0.15f, Z1 - Z0 - 0.4f), yellow, false);
            Box(t, "InnerStripe_E", new Vector3(X1 - 0.21f, 1.0f, cz), new Vector3(0.02f, 0.15f, Z1 - Z0 - 0.4f), yellow, false);

            // Glass shop front with a door gap, red fascia above
            const float glassTop = 3.2f;
            GlassPane(t, X0 + 0.2f, DoorX0, glassTop, glass);
            GlassPane(t, DoorX1, X1 - 0.2f, glassTop, glass);
            foreach (float px in new[] { X0 + 0.2f, -33f, -29f, DoorX0, DoorX1, -20.5f, X1 - 0.2f })
                Box(t, "Mullion", new Vector3(px, glassTop / 2f, Z1 - 0.1f), new Vector3(0.1f, glassTop, 0.14f), red);
            Box(t, "DoorHeader", new Vector3((DoorX0 + DoorX1) / 2f, (2.5f + glassTop) / 2f, Z1 - 0.1f), new Vector3(DoorX1 - DoorX0, glassTop - 2.5f, 0.2f), red);
            Box(t, "Fascia", new Vector3(cx, (glassTop + H) / 2f, Z1 - 0.1f), new Vector3(X1 - X0 + 0.2f, H - glassTop, 0.3f), red);
            Box(t, "FasciaStripe", new Vector3(cx, glassTop + 0.08f, Z1 + 0.07f), new Vector3(X1 - X0 + 0.25f, 0.14f, 0.04f), yellow, false);
            Label(t, "FasciaText", "BLAZE BURGER", new Vector3(cx, 3.9f, Z1 + 0.08f), 180f, 0.11f, new Color(1f, 0.8f, 0.1f));

            // Roof (white ceiling inside) with a yellow parapet
            NoShadows(Box(t, "Roof", new Vector3(cx, H + 0.075f, cz), new Vector3(X1 - X0, 0.15f, Z1 - Z0), white));
            NoShadows(Box(t, "Parapet_N", new Vector3(cx, H + 0.4f, Z1), new Vector3(X1 - X0 + 0.3f, 0.65f, 0.3f), yellow, false));
            NoShadows(Box(t, "Parapet_S", new Vector3(cx, H + 0.4f, Z0), new Vector3(X1 - X0 + 0.3f, 0.65f, 0.3f), yellow, false));
            NoShadows(Box(t, "Parapet_W", new Vector3(X0, H + 0.4f, cz), new Vector3(0.3f, 0.65f, Z1 - Z0), yellow, false));
            NoShadows(Box(t, "Parapet_E", new Vector3(X1, H + 0.4f, cz), new Vector3(0.3f, 0.65f, Z1 - Z0), yellow, false));
            Burger(t, new Vector3(cx, H + 0.15f, Z1 - 2f), 1.6f);

            // --- Counter and tills
            Box(t, "Counter", new Vector3(-28f, 0.52f, -42f), new Vector3(12f, 1.04f, 0.8f), red);
            Box(t, "CounterTop", new Vector3(-28f, 1.06f, -42f), new Vector3(12.1f, 0.04f, 0.9f), steel);
            Box(t, "CounterStripe", new Vector3(-28f, 0.8f, -41.59f), new Vector3(12f, 0.1f, 0.02f), yellow, false);
            var till = Palette.Emissive("TillScreen", new Color(0.3f, 0.8f, 0.5f), 0.8f);
            foreach (float x in new[] { -32f, -28f, -24f })
            {
                Box(t, "TillBase", new Vector3(x, 1.12f, -42.1f), new Vector3(0.35f, 0.08f, 0.3f), black, false);
                Box(t, "TillScreen", new Vector3(x, 1.32f, -42.05f), new Vector3(0.34f, 0.24f, 0.04f), black, false, Quaternion.Euler(-15f, 180f, 0f));
                Box(t, "TillGlow", new Vector3(x, 1.32f, -42.025f), new Vector3(0.3f, 0.2f, 0.005f), till, false, Quaternion.Euler(-15f, 180f, 0f));
            }

            // Menu boards over the counter (read from the dining room, looking south)
            var board = Palette.Get("MenuBoard", new Color(0.12f, 0.04f, 0.03f), 0.5f);
            Box(t, "MenuBulkhead", new Vector3(-28f, 3.1f, -42.4f), new Vector3(12.4f, 1.7f, 0.15f), board);
            string[] menus =
            {
                "Blaze Classic   4.99\nDouble Blaze   6.49\nChick'n Stack   5.49\nVeggie Flame   4.79",
                "Fries   2.29\nOnion Rings   2.79\nNuggets (6)   3.49\nSide Salad   2.99",
                "Cola   1.99\nShakes   3.29\nLemonade   1.99\nCoffee   1.49",
            };
            string[] heads = { "BURGERS", "SIDES", "DRINKS" };
            for (int i = 0; i < 3; i++)
            {
                float x = -32f + i * 4f;
                Label(t, "MenuHead", heads[i], new Vector3(x, 3.65f, -42.32f), 180f, 0.05f, new Color(1f, 0.78f, 0.1f));
                Label(t, "MenuItems", menus[i], new Vector3(x, 2.95f, -42.32f), 180f, 0.024f, Color.white);
            }

            // --- Kitchen
            var oil = Palette.Emissive("FryerOil", new Color(0.9f, 0.55f, 0.1f), 0.6f);
            foreach (float x in new[] { -36.5f, -35.5f })
            {
                Box(t, "Fryer", new Vector3(x, 0.45f, -47.4f), new Vector3(0.9f, 0.9f, 0.8f), steel);
                Box(t, "FryerOil", new Vector3(x, 0.905f, -47.4f), new Vector3(0.65f, 0.01f, 0.6f), oil, false);
            }
            Box(t, "Grill", new Vector3(-32.5f, 0.45f, -47.4f), new Vector3(2.4f, 0.9f, 0.8f), steel);
            Box(t, "Hotplate", new Vector3(-32.5f, 0.91f, -47.4f), new Vector3(2.3f, 0.02f, 0.7f), black, false);
            Box(t, "Extractor", new Vector3(-34.5f, 3.4f, -47.4f), new Vector3(5f, 0.6f, 1f), steel, false);
            Box(t, "PrepTable", new Vector3(-28f, 0.45f, -45.3f), new Vector3(3.5f, 0.9f, 0.8f), steel);
            Box(t, "Tray", new Vector3(-28.6f, 0.92f, -45.3f), new Vector3(0.45f, 0.03f, 0.35f), red, false);
            Burger(t, new Vector3(-28.6f, 0.94f, -45.3f), 0.1f);
            Box(t, "FriesBox", new Vector3(-28.35f, 1.0f, -45.3f), new Vector3(0.09f, 0.12f, 0.06f), red, false);
            Box(t, "Fries", new Vector3(-28.35f, 1.08f, -45.3f), new Vector3(0.08f, 0.06f, 0.05f), yellow, false);
            Box(t, "DrinkCabinet", new Vector3(-21.5f, 0.45f, -47.5f), new Vector3(1.6f, 0.9f, 0.6f), steel);
            Box(t, "DrinkFountain", new Vector3(-21.5f, 1.3f, -47.6f), new Vector3(1.5f, 0.8f, 0.45f), black);
            for (int i = 0; i < 4; i++)
                Box(t, "Nozzle", new Vector3(-22.1f + i * 0.4f, 1.0f, -47.35f), new Vector3(0.05f, 0.1f, 0.05f), steel, false);
            Box(t, "HeatLamps", new Vector3(-28f, 1.85f, -42.3f), new Vector3(8f, 0.08f, 0.3f),
                Palette.Emissive("HeatLamp", new Color(1f, 0.45f, 0.15f), 1.5f), false);
            Box(t, "KitchenTiles", new Vector3(cx, 1.1f, Z0 + 0.21f), new Vector3(X1 - X0 - 0.4f, 2.2f, 0.02f), white, false);
            Box(t, "Shelf", new Vector3(-24.5f, 1.7f, -47.75f), new Vector3(3f, 0.04f, 0.3f), steel, false);
            for (int i = 0; i < 6; i++)
                Box(t, "Packaging", new Vector3(-25.7f + i * 0.48f, 1.87f, -47.75f), new Vector3(0.38f, 0.3f, 0.25f), i % 2 == 0 ? red : yellow, false);

            // --- Dining room
            foreach (float z in new[] { -35.3f, -38.6f })
                foreach (float x in new[] { -35.5f, -31.5f, -27.5f })
                    DiningTable(t, new Vector3(x, 0f, z), red, yellow, steel);

            var kiosk = Palette.Emissive("KioskScreen", new Color(0.95f, 0.75f, 0.2f), 0.9f);
            foreach (float z in new[] { -34.3f, -36.8f })
            {
                Box(t, "KioskStand", new Vector3(-18.6f, 0.5f, z), new Vector3(0.35f, 1f, 0.5f), black);
                Box(t, "KioskScreen", new Vector3(-18.7f, 1.45f, z), new Vector3(0.06f, 0.9f, 0.6f), kiosk, false);
                Label(t, "KioskText", "ORDER\nHERE", new Vector3(-18.74f, 1.45f, z), 90f, 0.02f, new Color(0.6f, 0.05f, 0.05f));
            }
            Box(t, "BinStation", new Vector3(-18.6f, 0.5f, -40f), new Vector3(0.6f, 1f, 1.2f), yellow);
            Box(t, "BinStationTop", new Vector3(-18.6f, 1.02f, -40f), new Vector3(0.62f, 0.04f, 1.22f), black, false);
            Label(t, "BinText", "THANK YOU!", new Vector3(-18.92f, 0.7f, -40f), 90f, 0.025f, new Color(0.6f, 0.05f, 0.05f));
            Label(t, "WallSlogan", "FLAME GRILLED SINCE 1987", new Vector3(X0 + 0.23f, 2.6f, -37f), -90f, 0.04f, new Color(1f, 0.8f, 0.1f));

            // Ceiling lights
            var panel = Palette.Emissive("LightPanel", new Color(1f, 0.98f, 0.92f), 1.6f);
            for (float x = -35f; x <= -20f; x += 3.5f)
                for (float z = -46f; z <= -34f; z += 3.5f)
                    NoShadows(Box(t, "CeilingLight", new Vector3(x, H - 0.015f, z), new Vector3(1.2f, 0.03f, 0.6f), panel, false));
            Props.PointLight(t, new Vector3(-28f, 3.8f, -37f), 13f, 1.1f, new Color(1f, 0.93f, 0.82f));
            Props.PointLight(t, new Vector3(-28f, 3.8f, -45f), 12f, 1f, new Color(1f, 0.93f, 0.82f));

            // Drive-thru hatch in the kitchen wall
            Box(t, "DriveThruFrame", new Vector3(-30f, 1.25f, Z0 - 0.03f), new Vector3(1.6f, 1.2f, 0.06f), yellow, false);
            Box(t, "DriveThruGlass", new Vector3(-30f, 1.25f, Z0 - 0.065f), new Vector3(1.3f, 0.9f, 0.02f),
                Palette.Get("TowerGlass", new Color(0.1f, 0.16f, 0.22f), 0.95f, 0.6f), false);
            Label(t, "DriveThruText", "DRIVE THRU", new Vector3(-30f, 2.2f, Z0 - 0.04f), 0f, 0.035f, new Color(1f, 0.8f, 0.1f));
        }

        /// <summary>Tall roadside sign with a burger on top; the sign faces local ±Z.</summary>
        public static void PoleSign(Transform parent, Vector3 pos, float yaw)
        {
            var red = Palette.Get("BB_Red", new Color(0.78f, 0.08f, 0.06f), 0.35f);
            var yellow = Palette.Get("BB_Yellow", new Color(1f, 0.76f, 0.05f), 0.4f);
            var pole = Group(parent, "BlazeBurger_PoleSign", pos, yaw);
            Cyl(pole, "Pole", new Vector3(0f, 4.5f, 0f), 0.4f, 9f, yellow);
            Box(pole, "SignBorder", new Vector3(0f, 8.6f, 0f), new Vector3(4.4f, 2.0f, 0.4f), yellow);
            Box(pole, "Sign", new Vector3(0f, 8.6f, 0f), new Vector3(4.2f, 1.8f, 0.46f), red, false);
            Label(pole, "SignText_N", "BLAZE\nBURGER", new Vector3(0f, 8.6f, 0.24f), 180f, 0.09f, new Color(1f, 0.8f, 0.1f));
            Label(pole, "SignText_S", "BLAZE\nBURGER", new Vector3(0f, 8.6f, -0.24f), 0f, 0.09f, new Color(1f, 0.8f, 0.1f));
            Burger(pole, new Vector3(0f, 9.65f, 0f), 1.5f);
        }

        static void GlassPane(Transform t, float x0, float x1, float top, Material glass)
        {
            var g = Box(t, "Glass", new Vector3((x0 + x1) / 2f, top / 2f, Z1 - 0.1f), new Vector3(x1 - x0, top, 0.04f), glass);
            g.layer = 2;
            NoShadows(g);
        }

        static void DiningTable(Transform parent, Vector3 pos, Material seat, Material top, Material steel)
        {
            var g = Group(parent, "Table", pos);
            Box(g, "Top", new Vector3(0f, 0.75f, 0f), new Vector3(1.4f, 0.05f, 0.8f), top);
            Cyl(g, "Pedestal", new Vector3(0f, 0.37f, 0f), 0.1f, 0.72f, steel, false);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(g, "Seat", new Vector3(0f, 0.23f, 0.78f * s), new Vector3(1.4f, 0.46f, 0.45f), seat);
                Box(g, "SeatBack", new Vector3(0f, 0.75f, 1.0f * s), new Vector3(1.4f, 0.6f, 0.1f), seat);
            }
        }

        /// <summary>A stacked burger: buns, patty, cheese and lettuce. <paramref name="size"/> is the bun diameter.</summary>
        static void Burger(Transform parent, Vector3 basePos, float size)
        {
            var bun = Palette.Get("Bun", new Color(0.85f, 0.55f, 0.25f), 0.45f);
            var patty = Palette.Get("Patty", new Color(0.3f, 0.16f, 0.08f), 0.3f);
            var cheese = Palette.Get("Cheese", new Color(1f, 0.78f, 0.15f), 0.5f);
            var lettuce = Palette.Get("Lettuce", new Color(0.35f, 0.7f, 0.2f), 0.4f);
            var g = Group(parent, "Burger", basePos);
            float s = size;
            Cyl(g, "BunBottom", new Vector3(0f, 0.1f * s, 0f), s, 0.2f * s, bun, false);
            Cyl(g, "Patty", new Vector3(0f, 0.26f * s, 0f), 1.06f * s, 0.13f * s, patty, false);
            Box(g, "Cheese", new Vector3(0f, 0.34f * s, 0f), new Vector3(0.78f * s, 0.03f * s, 0.78f * s), cheese, false, Quaternion.Euler(0f, 45f, 0f));
            Cyl(g, "Lettuce", new Vector3(0f, 0.38f * s, 0f), 1.1f * s, 0.04f * s, lettuce, false);
            Ball(g, "BunTop", new Vector3(0f, 0.42f * s, 0f), new Vector3(s, 0.5f * s, s), bun, false);
        }
    }
}
