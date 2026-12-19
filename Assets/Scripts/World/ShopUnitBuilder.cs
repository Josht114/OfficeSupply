using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// A small high-street shop unit (see <see cref="Shop"/>): shopfront with a door, a fascia sign, and an interior
    /// fitted out for its type. Built around its own centre with the front on local +Z.
    /// </summary>
    public static class ShopUnitBuilder
    {
        static Material wall, black, steel, white, wood, darkWood, glass, tile, fascia;
        static Color textColour;
        static System.Random rng;

        public static void Build(Transform parent, Shop shop, System.Random random)
        {
            rng = random;
            var p = shop.At;
            float w = p.W, d = p.D, h = p.Height, hx = w / 2f, hz = d / 2f;
            var t = Group(parent, shop.Sign, new Vector3(p.X, 0f, p.Z), p.Yaw);

            var fasciaColour = Hex(shop.Colour);
            textColour = Hex(shop.TextColour);
            fascia = Palette.Get("Fascia_" + shop.Colour.TrimStart('#'), fasciaColour, 0.45f);
            string[] wallNames = { "Brick", "Render", "StoneClad" };
            Color[] wallColours = { new Color(0.55f, 0.3f, 0.22f), new Color(0.88f, 0.86f, 0.8f), new Color(0.66f, 0.64f, 0.6f) };
            int wi = Mathf.Abs(shop.Sign.GetHashCode()) % 3;
            wall = Palette.Get("ShopWall_" + wallNames[wi], wallColours[wi], 0.15f);
            if (shop.Wall != null) wall = Palette.Get("ShopWall_" + shop.Wall.TrimStart('#'), Hex(shop.Wall), 0.25f);
            black = Palette.Get("BlackPlastic", new Color(0.08f, 0.08f, 0.09f), 0.5f);
            steel = Palette.Get("Steel", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.9f);
            white = Palette.Get("White", new Color(0.93f, 0.93f, 0.92f), 0.5f);
            wood = Palette.Get("ShopWood", new Color(0.6f, 0.42f, 0.26f), 0.45f);
            darkWood = Palette.Get("DarkWood", new Color(0.25f, 0.15f, 0.09f), 0.5f);
            glass = Palette.Transparent("Glass", new Color(0.75f, 0.88f, 0.95f, 0.18f));
            bool warm = shop.Type == ShopType.Pub || shop.Type == ShopType.Restaurant;
            tile = warm ? darkWood : Palette.Get("ShopTile", new Color(0.82f, 0.82f, 0.8f), 0.6f);

            // --- Shell
            Box(t, "Floor", new Vector3(0f, -0.075f, 0f), new Vector3(w, 0.15f, d), tile);
            Box(t, "Wall_Back", new Vector3(0f, h / 2f, -hz + 0.1f), new Vector3(w, h, 0.2f), wall);
            Box(t, "Wall_L", new Vector3(-hx + 0.1f, h / 2f, 0f), new Vector3(0.2f, h, d), wall);
            Box(t, "Wall_R", new Vector3(hx - 0.1f, h / 2f, 0f), new Vector3(0.2f, h, d), wall);
            var inner = Palette.Get("ShopInterior", new Color(0.95f, 0.94f, 0.9f), 0.2f);
            Box(t, "InnerBack", new Vector3(0f, h / 2f, -hz + 0.21f), new Vector3(w - 0.4f, h, 0.02f), warm ? darkWood : inner, false);

            // Shopfront: stall riser, glazing, door on the left, fascia above
            const float riser = 0.45f, glassTop = 2.9f, doorW = 1.2f;
            float doorX0 = -hx + 0.6f, doorX1 = doorX0 + doorW;
            Box(t, "StallRiser", new Vector3((doorX1 + hx - 0.2f) / 2f, riser / 2f, hz - 0.1f), new Vector3(hx - 0.2f - doorX1, riser, 0.2f), fascia);
            Pane(t, doorX1, hx - 0.2f, riser, glassTop, hz);
            Pane(t, doorX0, doorX1, 2.4f, glassTop, hz);
            Box(t, "Pier_L", new Vector3((-hx + doorX0) / 2f, glassTop / 2f, hz - 0.1f), new Vector3(doorX0 + hx, glassTop, 0.22f), wall);
            Box(t, "Pier_R", new Vector3(hx - 0.1f, glassTop / 2f, hz - 0.1f), new Vector3(0.2f, glassTop, 0.22f), wall);
            foreach (float mx in new[] { doorX1, (doorX1 + hx) / 2f })
                Box(t, "Mullion", new Vector3(mx, glassTop / 2f, hz - 0.1f), new Vector3(0.08f, glassTop, 0.14f), black, mx != doorX1);
            Box(t, "DoorHead", new Vector3((doorX0 + doorX1) / 2f, 2.4f, hz - 0.1f), new Vector3(doorW, 0.08f, 0.14f), black, false);
            Box(t, "Fascia", new Vector3(0f, glassTop + 0.5f, hz - 0.05f), new Vector3(w, 1f, 0.3f), fascia);
            Box(t, "UpperWall", new Vector3(0f, (glassTop + 1f + h) / 2f, hz - 0.1f), new Vector3(w, h - glassTop - 1f, 0.2f), wall);
            float charSize = Mathf.Min(shop.Accent != null ? 0.12f : 0.065f, (w - 1.2f) / (shop.Sign.Length * 6.4f));
            Label(t, "FasciaText", shop.Sign, new Vector3(0f, glassTop + 0.5f, hz + 0.12f), 180f, charSize, textColour);

            if (shop.Roof)
            {
                NoShadows(Box(t, "Roof", new Vector3(0f, h + 0.075f, 0f), new Vector3(w, 0.15f, d), Palette.Get("RoofFelt", new Color(0.3f, 0.3f, 0.32f), 0.2f)));
                NoShadows(Box(t, "Coping", new Vector3(0f, h + 0.3f, hz - 0.1f), new Vector3(w, 0.3f, 0.25f), wall, false));
            }

            // Lights
            var panel = Palette.Emissive(warm ? "WarmPanel" : "LightPanel", warm ? new Color(1f, 0.85f, 0.6f) : new Color(1f, 0.98f, 0.92f), 1.5f);
            float ceiling = shop.Roof ? h : h - 0.3f;
            for (float z = -hz + 2.5f; z < hz - 1.5f; z += 3.5f)
                NoShadows(Box(t, "CeilingLight", new Vector3(0f, ceiling - 0.02f, z), new Vector3(Mathf.Min(3f, w - 2f), 0.03f, 0.6f), panel, false));
            Props.PointLight(t, new Vector3(0f, ceiling - 0.6f, 0f), Mathf.Max(w, d) * 0.9f, 0.9f, warm ? new Color(1f, 0.85f, 0.65f) : Color.white);

            if (shop.Accent != null) HouseStyle(t, shop, w, d, h);

            // --- Fit-out
            switch (shop.Type)
            {
                case ShopType.Takeaway: Takeaway(t, w, d); break;
                case ShopType.Restaurant: Restaurant(t, w, d); break;
                case ShopType.Salon: Salon(t, w, d, false); break;
                case ShopType.Barber: Salon(t, w, d, true); break;
                case ShopType.Pub: Pub(t, w, d, h); break;
                case ShopType.Gym: BoxingGym(t, w, d); break;
                case ShopType.Pharmacy: Retail(t, w, d, true); PharmacyCross(t, hx, hz); break;
                case ShopType.Laundrette: Laundrette(t, w, d); break;
                case ShopType.Bakery: Bakery(t, w, d); break;
                case ShopType.Desk: Desks(t, w, d); break;
                default: Retail(t, w, d, false); break;
            }
            var vendor = TownPlan.VendorIn(shop.Sign);
            if (vendor != Trade.None) LootBuilder.Corner(t, vendor, w, d);
        }

        /// <summary>
        /// A shop in its own colours: bands right round the building, a striped awning, the name on both end walls, a
        /// big sign on the roof, and the same colours on the counter inside.
        /// </summary>
        static void HouseStyle(Transform t, Shop shop, float w, float d, float h)
        {
            float hx = w / 2f, hz = d / 2f;
            var accent = Palette.Get("Accent_" + shop.Accent.TrimStart('#'), Hex(shop.Accent), 0.4f);
            string trade = shop.Type.ToString().ToUpperInvariant();

            // Back and ends: blue plinth, orange band, and the name on the ends
            foreach (var (centre, yaw, len, named) in new[]
            {
                (new Vector3(hx, 0f, 0f), 90f, d, true), (new Vector3(-hx, 0f, 0f), -90f, d, true), (new Vector3(0f, 0f, -hz), 180f, w, false),
            })
            {
                var side = Group(t, "Side", centre, yaw);
                Box(side, "Plinth", new Vector3(0f, 0.4f, 0.015f), new Vector3(len, 0.8f, 0.03f), fascia, false);
                Box(side, "Band", new Vector3(0f, 0.9f, 0.02f), new Vector3(len, 0.2f, 0.04f), accent, false);
                Box(side, "Band", new Vector3(0f, h - 0.15f, 0.02f), new Vector3(len, 0.3f, 0.04f), accent, false);
                if (!named) continue;
                Box(side, "SignPanel", new Vector3(0f, 3f, 0.05f), new Vector3(len * 0.75f, 1.9f, 0.1f), fascia, false);
                Box(side, "SignStripe", new Vector3(0f, 2.2f, 0.06f), new Vector3(len * 0.75f, 0.14f, 0.1f), accent, false);
                Label(side, "SignName", shop.Sign, new Vector3(0f, 3.25f, 0.12f), 180f, 0.15f, textColour);
                Label(side, "SignTrade", trade, new Vector3(0f, 2.5f, 0.12f), 180f, 0.06f, textColour);
            }
            Box(t, "FrontBand", new Vector3(0f, h - 0.15f, hz + 0.02f), new Vector3(w, 0.3f, 0.04f), accent, false);
            Box(t, "FasciaTrim", new Vector3(0f, 2.95f, hz + 0.11f), new Vector3(w, 0.1f, 0.03f), accent, false);
            Label(t, "Slogan", "BAKED FRESH EVERY MORNING", new Vector3(0f, 4.3f, hz + 0.02f), 180f, 0.045f, fascia.color);

            // Striped awning over the window
            int stripes = Mathf.RoundToInt(w / 0.7f);
            float sw = w / stripes;
            for (int i = 0; i < stripes; i++)
                NoShadows(Box(t, "Awning", new Vector3(-hx + (i + 0.5f) * sw, 2.68f, hz + 0.7f), new Vector3(sw, 0.05f, 1.25f), i % 2 == 0 ? accent : white, false,
                    Quaternion.Euler(16f, 0f, 0f)));

            // Roof sign, readable from both sides: an orange disc with a loaf on it, then the name
            var sign = Group(t, "RoofSign", new Vector3(0f, h + 1.35f, hz - 1f));
            Box(sign, "Panel", Vector3.zero, new Vector3(8f, 1.6f, 0.2f), fascia, false);
            Box(sign, "Stripe", new Vector3(0f, -0.7f, 0f), new Vector3(8f, 0.2f, 0.24f), accent, false);
            foreach (float x in new[] { -3f, 3f }) Box(sign, "Post", new Vector3(x, -1f, 0f), new Vector3(0.12f, 0.8f, 0.12f), steel, false);
            var bread = Palette.Get("Bread", new Color(0.78f, 0.55f, 0.28f), 0.3f);
            foreach (int e in new[] { -1, 1 })
            {
                Label(sign, "Name", shop.Sign, new Vector3(-e * 0.9f, 0.08f, e * 0.12f), e > 0 ? 180f : 0f, 0.16f, textColour);
                Cyl(sign, "Disc", new Vector3(e * 2.9f, 0.1f, e * 0.11f), 1.3f, 0.04f, accent, false, Quaternion.Euler(90f, 0f, 0f));
                Ball(sign, "Loaf", new Vector3(e * 2.9f, 0.1f, e * 0.14f), new Vector3(1f, 0.5f, 0.1f), bread, false);
            }

            // Inside: the counter front and a band along the back wall
            Box(t, "CounterFront", new Vector3(0f, 0.5f, -hz + 3.37f), new Vector3(w - 3f, 0.96f, 0.03f), fascia, false);
            Box(t, "CounterStripe", new Vector3(0f, 0.72f, -hz + 3.39f), new Vector3(w - 3f, 0.12f, 0.03f), accent, false);
            Box(t, "BackBoard", new Vector3(0f, 3.2f, -hz + 0.26f), new Vector3(w - 2f, 1.1f, 0.06f), fascia, false);
            Label(t, "BackText", "BREAD · CAKES · SANDWICHES", new Vector3(0f, 3.2f, -hz + 0.31f), 180f, 0.06f, textColour);
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.gray;

        static void Pane(Transform t, float x0, float x1, float y0, float y1, float hz)
        {
            var g = Box(t, "Glass", new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, hz - 0.1f), new Vector3(x1 - x0, y1 - y0, 0.04f), glass);
            g.layer = 2;
            NoShadows(g);
        }

        static void Counter(Transform t, float x, float z, float length, Material front, Material top)
        {
            Box(t, "Counter", new Vector3(x, 0.5f, z), new Vector3(length, 1f, 0.7f), front);
            Box(t, "CounterTop", new Vector3(x, 1.02f, z), new Vector3(length + 0.1f, 0.04f, 0.8f), top, false);
        }

        static void TableSet(Transform t, Vector3 pos, int seats, Material top, Material chair)
        {
            bool models = ModelShapes.Has("Table") && ModelShapes.Has("CushionedChair");
            if (models) ModelShapes.Furniture(t, "Table", pos, 0f, null, ("Wood", top));
            else Box(t, "Table", pos + new Vector3(0f, 0.74f, 0f), new Vector3(0.9f, 0.04f, 0.9f), top);
            if (!models) Box(t, "TableLeg", pos + new Vector3(0f, 0.37f, 0f), new Vector3(0.08f, 0.72f, 0.08f), black, false);
            for (int i = 0; i < seats; i++)
            {
                float a = i * Mathf.PI * 2f / seats;
                // Each chair faces the table: its local +Z points back towards the centre.
                if (models)
                {
                    ModelShapes.Furniture(t, "CushionedChair", pos + new Vector3(Mathf.Sin(a) * 0.75f, 0f, Mathf.Cos(a) * 0.75f), a * Mathf.Rad2Deg + 180f, null, ("Red", chair));
                    continue;
                }
                var c = Group(t, "Chair", pos + new Vector3(Mathf.Sin(a) * 0.75f, 0f, Mathf.Cos(a) * 0.75f), a * Mathf.Rad2Deg + 180f);
                Box(c, "Seat", new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.05f, 0.42f), chair, false);
                Box(c, "Back", new Vector3(0f, 0.72f, -0.2f), new Vector3(0.42f, 0.5f, 0.04f), chair, false);
                Box(c, "Legs", new Vector3(0f, 0.22f, 0f), new Vector3(0.36f, 0.44f, 0.36f), black);
            }
        }

        static void MenuBoards(Transform t, float w, float d, int count)
        {
            var glow = Palette.Emissive("MenuGlow", new Color(0.95f, 0.92f, 0.85f), 0.9f);
            float span = Mathf.Min(w - 2f, count * 1.6f);
            for (int i = 0; i < count; i++)
            {
                float x = -span / 2f + span * (i + 0.5f) / count;
                Box(t, "MenuBoard", new Vector3(x, 2.5f, -d / 2f + 0.25f), new Vector3(span / count - 0.15f, 0.8f, 0.05f), glow, false);
                Box(t, "MenuHeader", new Vector3(x, 2.83f, -d / 2f + 0.28f), new Vector3(span / count - 0.15f, 0.14f, 0.02f), fascia, false);
            }
        }

        // ---------------------------------------------------------------- fit-outs
        static void Takeaway(Transform t, float w, float d)
        {
            float hz = d / 2f, back = -hz + 0.6f;
            Counter(t, 0.4f, -hz + 3f, w - 2.6f, fascia, steel);
            Box(t, "Till", new Vector3(-1f, 1.17f, -hz + 3f), new Vector3(0.4f, 0.26f, 0.35f), black, false);
            // Kitchen line along the back wall
            Box(t, "KitchenUnits", new Vector3(0f, 0.45f, back), new Vector3(w - 1f, 0.9f, 0.7f), steel);
            for (int i = 0; i < 3; i++)
                Box(t, "Fryer", new Vector3(-w / 2f + 1.5f + i * 1f, 1.0f, back), new Vector3(0.7f, 0.2f, 0.6f), black, false);
            Box(t, "Extractor", new Vector3(0f, 2.9f, back), new Vector3(w - 2f, 0.5f, 0.8f), steel, false);
            MenuBoards(t, w, d, 3);
            Box(t, "DrinksFridge", new Vector3(w / 2f - 0.6f, 1f, -hz + 4.5f), new Vector3(0.8f, 2f, 0.7f),
                Palette.Emissive("FridgeGlow", new Color(0.75f, 0.88f, 1f), 0.9f));
            // Eat-in: a ledge in the window and a couple of stools
            Box(t, "WindowLedge", new Vector3(1f, 1.05f, hz - 0.5f), new Vector3(w - 3.5f, 0.05f, 0.4f), wood, false);
            for (float x = -1f; x < w / 2f - 1f; x += 1.2f)
            {
                Cyl(t, "Stool", new Vector3(x, 0.37f, hz - 1f), 0.06f, 0.74f, steel);
                Cyl(t, "StoolSeat", new Vector3(x, 0.76f, hz - 1f), 0.36f, 0.05f, black, false);
            }
            TableSet(t, new Vector3(-w / 2f + 1.6f, 0f, 1f), 2, wood, fascia);
        }

        static void Restaurant(Transform t, float w, float d)
        {
            float hz = d / 2f;
            Counter(t, w / 2f - 2f, -hz + 1.5f, 3f, darkWood, wood);
            Box(t, "KitchenWall", new Vector3(-1f, 1.5f, -hz + 2.5f), new Vector3(w - 5f, 3f, 0.2f), fascia);
            var cloth = Palette.Get("TableCloth", new Color(0.95f, 0.94f, 0.9f), 0.2f);
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 3; c++)
                    TableSet(t, new Vector3(-w / 2f + 2f + c * ((w - 4f) / 2f), 0f, -hz + 4.5f + r * 3f), 4, cloth, fascia);
            var lantern = Palette.Emissive("Lantern_" + ColorUtility.ToHtmlStringRGB(fascia.color), Color.Lerp(fascia.color, Color.white, 0.3f), 1.2f);
            for (int i = 0; i < 4; i++)
                NoShadows(Ball(t, "Lantern", new Vector3(-w / 2f + 2f + i * (w - 4f) / 3f, 2.9f, -hz + 6f), new Vector3(0.45f, 0.55f, 0.45f), lantern, false));
        }

        static void Salon(Transform t, float w, float d, bool barber)
        {
            float hx = w / 2f, hz = d / 2f;
            var mirror = Palette.Get("Mirror", new Color(0.8f, 0.85f, 0.88f), 0.98f, 1f);
            var seat = barber ? Palette.Get("BarberRed", new Color(0.6f, 0.05f, 0.05f), 0.6f) : Palette.Get("SalonSeat", new Color(0.95f, 0.85f, 0.88f), 0.3f);
            for (int i = 0; i < 3; i++)
            {
                float z = -hz + 2f + i * 2.2f;
                Box(t, "Mirror", new Vector3(-hx + 0.23f, 1.6f, z), new Vector3(0.03f, 1.2f, 1f), mirror, false);
                Box(t, "Shelf", new Vector3(-hx + 0.45f, 0.95f, z), new Vector3(0.45f, 0.05f, 1.2f), white, false);
                var c = Group(t, barber ? "BarberChair" : "SalonChair", new Vector3(-hx + 1.4f, 0f, z), -90f);
                Cyl(c, "Base", new Vector3(0f, 0.2f, 0f), 0.5f, 0.4f, steel);
                Box(c, "Seat", new Vector3(0f, 0.55f, 0f), new Vector3(0.55f, 0.15f, 0.55f), seat, false);
                Box(c, "Back", new Vector3(0f, 0.95f, -0.25f), new Vector3(0.55f, 0.7f, 0.1f), seat, false);
            }
            if (!barber)
                for (int i = 0; i < 2; i++)
                {
                    float z = -hz + 2.5f + i * 3f;
                    Box(t, "NailTable", new Vector3(hx - 1.4f, 0.75f, z), new Vector3(0.6f, 0.05f, 1.3f), white);
                    Cyl(t, "NailLamp", new Vector3(hx - 1.2f, 1.05f, z - 0.4f), 0.05f, 0.6f, steel, false);
                    Box(t, "Stool", new Vector3(hx - 0.7f, 0.25f, z), new Vector3(0.4f, 0.5f, 0.4f), seat);
                    Box(t, "Stool", new Vector3(hx - 2.1f, 0.25f, z), new Vector3(0.4f, 0.5f, 0.4f), seat);
                }
            else
                for (int i = 0; i < 3; i++)
                    Box(t, "WaitingChair", new Vector3(hx - 0.6f, 0.25f, -hz + 4f + i * 0.7f), new Vector3(0.5f, 0.5f, 0.5f), darkWood);
            Counter(t, hx - 1.5f, hz - 2.2f, 1.6f, fascia, white);

            if (barber)
            {
                // Striped pole beside the door
                var red = Palette.Get("BarberRed", new Color(0.6f, 0.05f, 0.05f), 0.6f);
                var blue = Palette.Get("BarberBlue", new Color(0.1f, 0.2f, 0.6f), 0.6f);
                for (int i = 0; i < 6; i++)
                    Cyl(t, "BarberPole", new Vector3(hx - 0.35f, 1.4f + i * 0.15f, hz + 0.2f), 0.18f, 0.15f, i % 3 == 0 ? red : i % 3 == 1 ? white : blue, false);
                Ball(t, "BarberPoleTop", new Vector3(hx - 0.35f, 2.35f, hz + 0.2f), Vector3.one * 0.2f, steel, false);
            }
        }

        static void Pub(Transform t, float w, float d, float h)
        {
            float hx = w / 2f, hz = d / 2f;
            // Bar along the right-hand wall, with a bottle shelf behind
            Box(t, "Bar", new Vector3(hx - 2.2f, 0.55f, -0.5f), new Vector3(0.7f, 1.1f, d - 5f), darkWood);
            Box(t, "BarTop", new Vector3(hx - 2.2f, 1.12f, -0.5f), new Vector3(0.85f, 0.05f, d - 4.9f), wood, false);
            Box(t, "BackBar", new Vector3(hx - 0.45f, 1.2f, -0.5f), new Vector3(0.5f, 2.4f, d - 5f), darkWood);
            var bottleMats = new[]
            {
                Palette.Get("BottleGreen", new Color(0.1f, 0.35f, 0.15f), 0.9f), Palette.Get("BottleAmber", new Color(0.55f, 0.3f, 0.05f), 0.9f),
                Palette.Get("BottleClear", new Color(0.8f, 0.85f, 0.85f), 0.9f),
            };
            for (float z = -hz + 2.8f; z < hz - 3f; z += 0.22f)
                for (int s = 0; s < 2; s++)
                    Cyl(t, "Bottle", new Vector3(hx - 0.75f, 1.55f + s * 0.5f, z), 0.08f, 0.28f, bottleMats[rng.Next(bottleMats.Length)], false);
            for (int i = 0; i < 4; i++)
            {
                float z = -3f + i * 1.2f;
                Cyl(t, "BeerPump", new Vector3(hx - 2.35f, 1.4f, z), 0.06f, 0.5f, steel, false);
                Box(t, "PumpClip", new Vector3(hx - 2.35f, 1.65f, z), new Vector3(0.04f, 0.16f, 0.1f), fascia, false);
            }
            for (int i = 0; i < 4; i++)
            {
                Cyl(t, "BarStool", new Vector3(hx - 3f, 0.38f, -3.5f + i * 1.3f), 0.06f, 0.76f, steel);
                Cyl(t, "BarStoolSeat", new Vector3(hx - 3f, 0.78f, -3.5f + i * 1.3f), 0.38f, 0.05f, darkWood, false);
            }
            var red = Palette.Get("PubRed", new Color(0.45f, 0.08f, 0.08f), 0.3f);
            for (int r = 0; r < 3; r++)
                TableSet(t, new Vector3(-hx + 1.8f + (r % 2) * 2.4f, 0f, -hz + 2.2f + r * 3.2f), 4, darkWood, red);
            // Dartboard
            Cyl(t, "Dartboard", new Vector3(-hx + 0.25f, 1.73f, hz - 2.5f), 0.45f, 0.04f, black, false, Quaternion.Euler(0f, 0f, 90f));
            Cyl(t, "DartboardFace", new Vector3(-hx + 0.28f, 1.73f, hz - 2.5f), 0.34f, 0.03f, red, false, Quaternion.Euler(0f, 0f, 90f));
            // Hanging sign on a bracket over the pavement
            var bracket = Group(t, "HangingSign", new Vector3(hx - 0.6f, 3.6f, hz + 0.1f));
            Box(bracket, "Bracket", new Vector3(0f, 0.5f, 0.45f), new Vector3(0.06f, 0.06f, 0.9f), black, false);
            Box(bracket, "Board", new Vector3(0f, 0f, 0.75f), new Vector3(0.06f, 0.9f, 0.7f), fascia, false);
            Label(bracket, "BoardText", "ALES\n& FOOD", new Vector3(0.04f, 0f, 0.75f), -90f, 0.018f, textColour);
            Label(bracket, "BoardText", "ALES\n& FOOD", new Vector3(-0.04f, 0f, 0.75f), 90f, 0.018f, textColour);
        }

        static void BoxingGym(Transform t, float w, float d)
        {
            float hx = w / 2f, hz = d / 2f;
            var canvas = Palette.Get("RingCanvas", new Color(0.15f, 0.25f, 0.55f), 0.2f);
            var rope = Palette.Get("RingRope", new Color(0.85f, 0.1f, 0.1f), 0.4f);
            var ring = Group(t, "BoxingRing", new Vector3(-0.5f, 0f, -hz + 3.8f));
            const float r = 2.6f;
            Box(ring, "Platform", new Vector3(0f, 0.3f, 0f), new Vector3(r * 2f, 0.6f, r * 2f), canvas);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Cyl(ring, "CornerPost", new Vector3(sx * (r - 0.1f), 1.15f, sz * (r - 0.1f)), 0.12f, 1.1f, steel, false);
            for (int k = 0; k < 3; k++)
            {
                float y = 0.95f + k * 0.3f;
                Box(ring, "Rope", new Vector3(0f, y, r - 0.1f), new Vector3(r * 2f - 0.2f, 0.04f, 0.04f), rope, false);
                Box(ring, "Rope", new Vector3(0f, y, -r + 0.1f), new Vector3(r * 2f - 0.2f, 0.04f, 0.04f), rope, false);
                Box(ring, "Rope", new Vector3(r - 0.1f, y, 0f), new Vector3(0.04f, 0.04f, r * 2f - 0.2f), rope, false);
                Box(ring, "Rope", new Vector3(-r + 0.1f, y, 0f), new Vector3(0.04f, 0.04f, r * 2f - 0.2f), rope, false);
            }
            var bag = Palette.Get("PunchBag", new Color(0.12f, 0.12f, 0.12f), 0.4f);
            for (int i = 0; i < 3; i++)
            {
                float z = -hz + 2f + i * 2.4f;
                Cyl(t, "BagChain", new Vector3(hx - 1.2f, 3.3f, z), 0.03f, 1.4f, steel, false);
                Cyl(t, "PunchBag", new Vector3(hx - 1.2f, 1.9f, z), 0.4f, 1.3f, bag);
            }
            Box(t, "Mats", new Vector3(0f, 0.005f, hz - 2.5f), new Vector3(w - 1f, 0.01f, 3f), Palette.Get("Gym_Mat", new Color(0.1f, 0.1f, 0.11f), 0.1f), false);
            for (int i = 0; i < 6; i++)
                Box(t, "Glove", new Vector3(-hx + 0.4f, 1.5f, -hz + 1.5f + i * 0.35f), new Vector3(0.15f, 0.22f, 0.25f), rope, false);
        }

        static void Retail(Transform t, float w, float d, bool pharmacy)
        {
            float hx = w / 2f, hz = d / 2f;
            var productMats = new Material[8];
            for (int i = 0; i < productMats.Length; i++)
                productMats[i] = Palette.Get("Product" + i, Color.HSVToRGB(i / 10f, 0.65f, 0.9f), 0.45f);
            var shelf = Palette.Get("ShelfMetal", new Color(0.82f, 0.83f, 0.84f), 0.5f, 0.4f);
            // Wall shelving down both sides
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * (hx - 0.45f);
                Box(t, "WallShelving", new Vector3(x, 1.1f, -0.5f), new Vector3(0.5f, 2.2f, d - 4f), pharmacy ? white : wood);
                for (int lv = 0; lv < 4; lv++)
                    for (float z = -hz + 2.3f; z < hz - 2.8f; z += 0.8f)
                        Box(t, "Products", new Vector3(x - s * 0.06f, 0.45f + lv * 0.5f, z), new Vector3(0.42f, 0.3f, 0.7f), productMats[rng.Next(productMats.Length)], false);
            }
            // Central island shelf
            Box(t, "Gondola", new Vector3(0f, 0.7f, -0.5f), new Vector3(1f, 1.4f, d * 0.4f), shelf);
            for (float z = -0.5f - d * 0.2f + 0.4f; z < -0.5f + d * 0.2f - 0.3f; z += 0.8f)
                for (int s = -1; s <= 1; s += 2)
                    Box(t, "Products", new Vector3(s * 0.38f, 1.0f, z), new Vector3(0.3f, 0.35f, 0.7f), productMats[rng.Next(productMats.Length)], false);
            // Till counter at the back
            Counter(t, 0f, -hz + 1.4f, Mathf.Min(4f, w - 3f), fascia, white);
            Box(t, "Till", new Vector3(0.8f, 1.17f, -hz + 1.4f), new Vector3(0.4f, 0.26f, 0.35f), black, false);
        }

        static void PharmacyCross(Transform t, float hx, float hz)
        {
            var green = Palette.Emissive("PharmacyCross", new Color(0.1f, 0.85f, 0.35f), 1.6f);
            var g = Group(t, "PharmacyCross", new Vector3(hx - 0.8f, 3.4f, hz + 0.45f));
            Box(g, "Arm", new Vector3(0f, 0f, 0.3f), new Vector3(0.06f, 0.06f, 0.6f), black, false);
            Box(g, "CrossV", new Vector3(0f, 0f, 0.75f), new Vector3(0.12f, 0.75f, 0.25f), green, false);
            Box(g, "CrossH", new Vector3(0f, 0f, 0.75f), new Vector3(0.12f, 0.25f, 0.75f), green, false);
        }

        static void Laundrette(Transform t, float w, float d)
        {
            float hx = w / 2f, hz = d / 2f;
            var porthole = Palette.Get("Porthole", new Color(0.15f, 0.2f, 0.25f), 0.95f, 0.3f);
            for (float z = -hz + 1f; z < hz - 2f; z += 0.9f)
            {
                Box(t, "Washer", new Vector3(-hx + 0.6f, 0.45f, z), new Vector3(0.75f, 0.9f, 0.8f), white);
                Cyl(t, "WasherDoor", new Vector3(-hx + 1.0f, 0.5f, z), 0.5f, 0.04f, porthole, false, Quaternion.Euler(0f, 0f, 90f));
                for (int s = 0; s < 2; s++)
                {
                    Box(t, "Dryer", new Vector3(hx - 0.6f, 0.45f + s * 0.95f, z), new Vector3(0.75f, 0.9f, 0.8f), steel);
                    Cyl(t, "DryerDoor", new Vector3(hx - 1.0f, 0.5f + s * 0.95f, z), 0.55f, 0.04f, porthole, false, Quaternion.Euler(0f, 0f, 90f));
                }
            }
            Box(t, "Bench", new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.5f, d * 0.4f), wood);
            Box(t, "FoldingTable", new Vector3(0f, 0.85f, -hz + 1.2f), new Vector3(w - 4f, 0.06f, 1f), white);
        }

        static void Bakery(Transform t, float w, float d)
        {
            float hx = w / 2f, hz = d / 2f;
            var bread = Palette.Get("Bread", new Color(0.78f, 0.55f, 0.28f), 0.3f);
            var cake = Palette.Get("Cake", new Color(0.9f, 0.75f, 0.55f), 0.3f);
            var pink = Palette.Get("Icing", new Color(0.95f, 0.7f, 0.8f), 0.4f);
            Counter(t, 0f, -hz + 3f, w - 3f, wood, white);
            Box(t, "DisplayGlass", new Vector3(0f, 1.3f, -hz + 3.2f), new Vector3(w - 3f, 0.5f, 0.4f),
                Palette.Transparent("CabinetGlass", new Color(0.9f, 0.95f, 1f, 0.25f)), false);
            for (float x = -hx + 2f; x < hx - 1.8f; x += 0.45f)
                Cyl(t, "Cake", new Vector3(x, 1.1f, -hz + 3f), 0.3f, 0.12f, rng.NextDouble() < 0.5 ? cake : pink, false);
            // Bread racks behind the counter
            Box(t, "BreadRack", new Vector3(0f, 1.1f, -hz + 0.6f), new Vector3(w - 2f, 2.2f, 0.6f), wood);
            for (int lv = 0; lv < 3; lv++)
                for (float x = -hx + 1.6f; x < hx - 1.4f; x += 0.55f)
                    Ball(t, "Loaf", new Vector3(x, 0.75f + lv * 0.6f, -hz + 0.85f), new Vector3(0.45f, 0.22f, 0.25f), bread, false);
            TableSet(t, new Vector3(-hx + 1.8f, 0f, hz - 2.2f), 2, wood, fascia);
            TableSet(t, new Vector3(hx - 1.8f, 0f, hz - 2.2f), 2, wood, fascia);
        }

        static void Desks(Transform t, float w, float d)
        {
            float hx = w / 2f, hz = d / 2f;
            var screenMat = Palette.Emissive("Screen", new Color(0.35f, 0.6f, 0.9f), 0.9f);
            var chairMat = Palette.Get("ChairFabric", new Color(0.18f, 0.2f, 0.24f), 0.2f);
            for (int i = 0; i < 3; i++)
            {
                float z = -hz + 2.5f + i * 2.6f;
                Box(t, "Desk", new Vector3(-1f, 0.74f, z), new Vector3(2f, 0.05f, 0.9f), white);
                Box(t, "DeskLegs", new Vector3(-1f, 0.36f, z), new Vector3(1.9f, 0.72f, 0.05f), steel);
                Box(t, "Monitor", new Vector3(-1.4f, 1.05f, z - 0.25f), new Vector3(0.6f, 0.38f, 0.04f), screenMat, false);
                Box(t, "Chair", new Vector3(-1f, 0.45f, z - 0.75f), new Vector3(0.5f, 0.1f, 0.5f), chairMat, false);
                Box(t, "ChairBack", new Vector3(-1f, 0.8f, z - 1f), new Vector3(0.5f, 0.6f, 0.08f), chairMat, false);
                Box(t, "VisitorChair", new Vector3(-1f, 0.25f, z + 0.8f), new Vector3(0.45f, 0.5f, 0.45f), fascia);
            }
            // Display boards facing the window (property cards, car offers, print samples)
            var card = Palette.Get("Paper", new Color(0.97f, 0.97f, 0.95f), 0.2f);
            for (float x = -hx + 2.5f; x < hx - 0.8f; x += 0.9f)
                for (int r = 0; r < 2; r++)
                    Box(t, "WindowCard", new Vector3(x, 1.2f + r * 0.8f, hz - 0.4f), new Vector3(0.6f, 0.6f, 0.02f), card, false);
            Box(t, "Cabinet", new Vector3(hx - 0.5f, 0.6f, -hz + 1.5f), new Vector3(0.6f, 1.2f, 2f), steel);
        }
    }
}
