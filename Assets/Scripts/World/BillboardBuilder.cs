using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// Advertising boards on the town's blank walls (all for businesses in the town). Each is placed by hand on a
    /// stretch of wall with no windows, doors or signs; the list gives the wall's surface and which way it faces.
    /// </summary>
    public static class BillboardBuilder
    {
        enum Pic { Loaf, Burger, Cup, Pyramid, Apple, Dumbbell, Bike, Bag, Briefcase, House }

        sealed class Ad
        {
            public string Head, Line;
            public Pic Pic;
            public Color Back, Text, Trim;
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);

        static readonly Ad Bakery = new Ad { Head = "GRAHAMS", Line = "BAKED FRESH EVERY MORNING", Pic = Pic.Loaf, Back = C(0.08f, 0.32f, 0.65f), Text = Color.white, Trim = C(0.96f, 0.5f, 0.05f) };
        static readonly Ad Burger = new Ad { Head = "BLAZE BURGER", Line = "BIGGER. HOTTER. FASTER.", Pic = Pic.Burger, Back = C(0.78f, 0.08f, 0.06f), Text = C(1f, 0.82f, 0.15f), Trim = C(1f, 0.76f, 0.05f) };
        static readonly Ad Coffee = new Ad { Head = "COFFEE HOUSE", Line = "YOUR DESK CAN WAIT", Pic = Pic.Cup, Back = C(0.3f, 0.19f, 0.12f), Text = C(0.98f, 0.92f, 0.78f), Trim = C(0.93f, 0.88f, 0.78f) };
        static readonly Ad Pyramid = new Ad { Head = "THE PYRAMID", Line = "REAL SNOW, ALL YEAR ROUND", Pic = Pic.Pyramid, Back = C(0.1f, 0.45f, 0.7f), Text = Color.white, Trim = C(0.85f, 0.68f, 0.25f) };
        static readonly Ad Freshway = new Ad { Head = "FRESHWAY", Line = "GOOD FOOD FOR LESS", Pic = Pic.Apple, Back = C(0.1f, 0.5f, 0.24f), Text = Color.white, Trim = C(0.55f, 0.85f, 0.3f) };
        static readonly Ad Gym = new Ad { Head = "FITNESS CENTRE", Line = "OPEN 24/7. NO EXCUSES.", Pic = Pic.Dumbbell, Back = C(0f, 0.5f, 0.5f), Text = Color.white, Trim = C(0.1f, 0.12f, 0.14f) };
        static readonly Ad Bikes = new Ad { Head = "GO ELECTRIC", Line = "BIKES & SCOOTERS ROUND TOWN", Pic = Pic.Bike, Back = C(0.93f, 0.93f, 0.9f), Text = C(0.1f, 0.12f, 0.15f), Trim = C(0.35f, 0.8f, 0.25f) };
        static readonly Ad Mall = new Ad { Head = "RIVERSIDE CENTRE", Line = "EVERYTHING UNDER ONE GLASS ROOF", Pic = Pic.Bag, Back = C(0.45f, 0.15f, 0.45f), Text = Color.white, Trim = C(0.95f, 0.6f, 0.75f) };
        static readonly Ad Office = new Ad { Head = "OFFICE SUPPLY CO.", Line = "WE MEAN PAPERWORK", Pic = Pic.Briefcase, Back = C(0.14f, 0.17f, 0.25f), Text = Color.white, Trim = C(0.85f, 0.35f, 0.2f) };
        static readonly Ad OldTown = new Ad { Head = "VISIT THE OLD TOWN", Line = "COBBLES, CAKES & CANDLES", Pic = Pic.House, Back = C(0.95f, 0.89f, 0.76f), Text = C(0.3f, 0.18f, 0.1f), Trim = C(0.55f, 0.27f, 0.2f) };

        const float N = 0f, E = 90f, S = 180f, W = -90f;
        static Material frameMat, steel;

        public static void Build(Transform parent)
        {
            var t = Group(parent, "Billboards");
            frameMat = Palette.Get("Mall_Dark", new Color(0.16f, 0.17f, 0.19f), 0.4f);
            steel = Palette.Get("Steel", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.9f);

            // Shopping centre: the west wall along Main Road, the east wall over the gardens
            Board(t, -53.54f, 1f, W, 3.3f, 9f, 3.6f, Burger);
            Board(t, -53.54f, 14.5f, W, 3.3f, 9f, 3.6f, Pyramid);
            Board(t, -53.54f, 37f, W, 3.3f, 9f, 3.6f, Bikes);
            Board(t, -36.46f, 35f, E, 3.5f, 10f, 3.8f, Coffee);
            // Gym's back wall on Market Lane; the car park's blank ramp wall, over the gym roof
            Board(t, 1f, -59.02f, S, 2.4f, 9f, 3f, Gym);
            Board(t, 13.9f, -42f, W, 8.2f, 14f, 3f, Office);
            // Coffee shop's back, beside the south arm
            Board(t, -29.48f, -60f, E, 1.65f, 6f, 2f, Bakery);
            // Hamilton House: podium wall on Hill Road and two on the car park behind
            Board(t, -78f, -36f, S, 3.8f, 13f, 4.6f, Mall);
            Board(t, -88f, -27f, W, 3.8f, 12f, 4.4f, Office);
            Board(t, -88f, -8f, W, 3.8f, 12f, 4.4f, OldTown);
            // West shops: the end wall on North Road, and the service yard
            Board(t, -74f, 56f, N, 2.4f, 9f, 2.8f, Freshway);
            Board(t, -80f, 26.5f, W, 2.6f, 9f, 2.6f, Burger);
            // Under the rooftop car park, on Hill Road
            Board(t, -88f, -51f, N, 2.2f, 10f, 3f, Bakery);
            Board(t, -74f, -51f, N, 2.2f, 9f, 3f, Gym);
            // Backs of the parade on Market Lane, and its ends
            Board(t, -47.75f, -74f, N, 2.2f, 9f, 2.8f, Pyramid);
            Board(t, -25.5f, -74f, N, 2.2f, 9f, 2.8f, Freshway);
            Board(t, 2f, -74f, N, 2.4f, 9f, 3f, Bakery);
            Board(t, -53.5f, -81f, W, 2.2f, 10f, 2.8f, OldTown);
            Board(t, 8f, -81f, E, 2.4f, 10f, 3f, Coffee);
            // Backs of the shops on Market Street and South Road, and the end wall on Main Road
            Board(t, 8f, -93.5f, E, 2.2f, 8f, 2.8f, Bikes);
            Board(t, 8f, -116f, E, 2.2f, 8f, 2.8f, Mall);
            Board(t, -35f, -134f, S, 2.2f, 9f, 2.8f, Coffee);
            Board(t, -10.75f, -134f, S, 2.2f, 9f, 2.8f, Burger);
            Board(t, -53.5f, -128f, W, 2.2f, 8.5f, 2.8f, Mall);
            // The Pyramid's sandstone storey: High Road, East Road and the front
            Board(t, -14f, 181.5f, N, 2.6f, 13f, 3.6f, Bikes);
            Board(t, 16f, 181.5f, N, 2.6f, 13f, 3.6f, Burger);
            Board(t, 33f, 163.5f, E, 2.6f, 13f, 3.6f, Office);
            Board(t, -21f, 145.5f, S, 2.6f, 12f, 3.4f, Bakery);
        }

        /// <summary>One board centred at (x, y, z) on a wall, its face towards local +Z (<paramref name="yaw"/>).</summary>
        static void Board(Transform parent, float x, float z, float yaw, float y, float w, float h, Ad ad)
        {
            var t = Group(parent, "Billboard " + ad.Head, new Vector3(x, y, z), yaw);
            var back = Palette.Get("Ad_" + ColorUtility.ToHtmlStringRGB(ad.Back), ad.Back, 0.35f);
            var trim = Palette.Get("Ad_" + ColorUtility.ToHtmlStringRGB(ad.Trim), ad.Trim, 0.35f);
            Box(t, "Frame", new Vector3(0f, 0f, 0.05f), new Vector3(w, h, 0.1f), frameMat);
            Box(t, "Panel", new Vector3(0f, 0f, 0.105f), new Vector3(w - 0.2f, h - 0.2f, 0.03f), back, false);
            Box(t, "Stripe", new Vector3(0f, -h / 2f + 0.22f, 0.125f), new Vector3(w - 0.2f, 0.18f, 0.02f), trim, false);

            // Picture on the left as you look at it (local +X), words on the right
            float pic = Mathf.Min(h - 0.7f, w * 0.28f);
            Picture(Group(t, "Picture", new Vector3(w / 2f - 0.3f - pic / 2f, 0.06f, 0.12f)), ad, pic, trim);
            float room = w - pic - 0.9f, cx = (-w / 2f + 0.3f + w / 2f - 0.6f - pic) / 2f;
            float Size(string s, float tallest) => Mathf.Min(tallest / 6.4f, room / (s.Length * 4.9f));
            Label(t, "Head", ad.Head, new Vector3(cx, h * 0.14f, 0.13f), 180f, Size(ad.Head, h * 0.42f), ad.Text);
            Label(t, "Line", ad.Line, new Vector3(cx, -h * 0.17f, 0.13f), 180f, Size(ad.Line, h * 0.2f), ad.Text);

            // Lamps on arms over the top
            for (float lx = -w / 2f + w / 6f; lx < w / 2f; lx += w / 3f)
            {
                Box(t, "LampArm", new Vector3(lx, h / 2f + 0.08f, 0.25f), new Vector3(0.04f, 0.04f, 0.5f), steel, false);
                NoShadows(Box(t, "LampHead", new Vector3(lx, h / 2f + 0.05f, 0.5f), new Vector3(0.4f, 0.07f, 0.12f), frameMat, false));
            }
        }

        // ------------------------------------------------------------------ pictures, about `s` across, flat on the board
        static void Picture(Transform t, Ad ad, float s, Material trim)
        {
            Material M(string name, float r, float g, float b) => Palette.Get("AdPic_" + name, new Color(r, g, b), 0.35f);
            void Oval(float x, float y, float w, float h, Material m, float z = 0.02f)
                => NoShadows(Ball(t, "Shape", new Vector3(x * s, y * s, z), new Vector3(w * s, h * s, 0.05f), m, false));
            void Rect(float x, float y, float w, float h, Material m, float z = 0.02f, float roll = 0f)
                => NoShadows(Box(t, "Shape", new Vector3(x * s, y * s, z), new Vector3(w * s, h * s, 0.03f), m, false, Quaternion.Euler(0f, 0f, roll)));
            void Disc(float x, float y, float d, Material m, float z = 0.02f)
                => NoShadows(Cyl(t, "Shape", new Vector3(x * s, y * s, z), d * s, 0.03f, m, false, Quaternion.Euler(90f, 0f, 0f)));

            var white = M("White", 0.97f, 0.97f, 0.95f);
            var dark = M("Dark", 0.12f, 0.12f, 0.14f);
            var crust = M("Crust", 0.78f, 0.5f, 0.2f);
            var red = M("Red", 0.8f, 0.12f, 0.1f);
            var leaf = M("Leaf", 0.35f, 0.7f, 0.2f);
            var brown = M("Brown", 0.35f, 0.2f, 0.1f);
            switch (ad.Pic)
            {
                case Pic.Loaf:
                    Disc(0f, 0f, 1f, trim, 0.005f);
                    Oval(0f, 0f, 0.82f, 0.4f, crust, 0.03f);
                    foreach (float x in new[] { -0.2f, 0f, 0.2f }) Rect(x, 0.04f, 0.04f, 0.2f, white, 0.05f, 25f);
                    break;
                case Pic.Burger:
                    Oval(0f, 0.14f, 0.9f, 0.5f, crust);
                    Rect(0f, 0.02f, 0.96f, 0.09f, leaf, 0.04f);
                    Rect(0f, -0.06f, 0.88f, 0.07f, trim, 0.045f);
                    Rect(0f, -0.16f, 0.9f, 0.14f, brown, 0.04f);
                    Rect(0f, -0.3f, 0.86f, 0.14f, crust, 0.04f);
                    break;
                case Pic.Cup:
                    Rect(0f, -0.08f, 0.5f, 0.7f, white);
                    Rect(0f, -0.08f, 0.54f, 0.28f, crust, 0.03f);
                    Rect(0f, 0.31f, 0.6f, 0.1f, dark, 0.03f);
                    break;
                case Pic.Pyramid:
                    for (int i = 0; i < 8; i++) Rect(0f, -0.36f + i * 0.1f, 1f - i * 0.125f, 0.102f, i > 4 ? white : trim);
                    break;
                case Pic.Apple:
                    Oval(-0.12f, -0.06f, 0.6f, 0.72f, red);
                    Oval(0.12f, -0.06f, 0.6f, 0.72f, red);
                    Rect(0f, 0.36f, 0.05f, 0.2f, brown, 0.03f, -10f);
                    Oval(-0.14f, 0.4f, 0.26f, 0.13f, leaf, 0.04f);
                    break;
                case Pic.Dumbbell:
                    Rect(0f, 0f, 0.9f, 0.08f, white);
                    foreach (int e in new[] { -1, 1 })
                    {
                        Rect(e * 0.28f, 0f, 0.1f, 0.6f, dark, 0.03f);
                        Rect(e * 0.39f, 0f, 0.08f, 0.42f, dark, 0.03f);
                    }
                    break;
                case Pic.Bike:
                    foreach (int e in new[] { -1, 1 })
                    {
                        Disc(e * 0.27f, -0.14f, 0.46f, dark, 0.01f);
                        Disc(e * 0.27f, -0.14f, 0.36f, white, 0.02f);
                    }
                    Rect(0.13f, 0.02f, 0.4f, 0.05f, trim, 0.04f, -48f);
                    Rect(-0.1f, 0.0f, 0.42f, 0.05f, trim, 0.045f, 40f);
                    Rect(0f, 0.16f, 0.4f, 0.05f, trim, 0.04f);
                    Rect(0.2f, 0.25f, 0.16f, 0.05f, dark, 0.04f);
                    Rect(-0.22f, 0.28f, 0.14f, 0.05f, dark, 0.04f);
                    break;
                case Pic.Bag:
                    Rect(0f, 0.3f, 0.34f, 0.26f, dark, 0.005f);
                    Rect(0f, 0.28f, 0.26f, 0.2f, trim, 0.01f);
                    Rect(0f, -0.1f, 0.66f, 0.62f, trim, 0.025f);
                    Rect(0f, -0.1f, 0.66f, 0.12f, white, 0.04f);
                    break;
                case Pic.Briefcase:
                    Rect(0f, 0.26f, 0.32f, 0.2f, dark, 0.005f);
                    Rect(0f, 0.24f, 0.22f, 0.12f, trim, 0.01f);
                    Rect(0f, -0.08f, 0.9f, 0.56f, brown, 0.025f);
                    Rect(0f, 0f, 0.9f, 0.04f, dark, 0.04f);
                    Rect(0f, -0.02f, 0.12f, 0.12f, trim, 0.05f);
                    break;
                case Pic.House:
                    Rect(0f, -0.15f, 0.64f, 0.5f, white);
                    for (int i = 0; i < 5; i++) Rect(0f, 0.13f + i * 0.07f, 0.8f - i * 0.17f, 0.072f, trim, 0.03f);
                    foreach (float x in new[] { -0.3f, 0f, 0.3f }) Rect(x, -0.15f, 0.04f, 0.5f, brown, 0.035f);
                    Rect(0f, -0.02f, 0.64f, 0.04f, brown, 0.036f);
                    Rect(0.15f, -0.27f, 0.16f, 0.26f, brown, 0.04f);
                    break;
            }
        }
    }
}
