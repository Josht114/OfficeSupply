using System.Collections.Generic;

namespace OfficeSupply
{
    public enum Ground { Road, Pavement, Paving, CarPark, Square }
    public enum Use { Office, Shop, Food, Leisure, Parking }

    public enum ShopType
    {
        Takeaway, Restaurant, Salon, Barber, Pub, Gym, Pharmacy, Laundrette, Bakery, Desk, Retail,
    }

    /// <summary>A flat rectangle of ground (x0..x1 east–west, z0..z1 south–north).</summary>
    public sealed class Area
    {
        public string Name;
        public Ground Kind;
        public float X0, X1, Z0, Z1;
        public bool RunsAlongX; // roads: true for east–west roads
        public bool Contains(float x, float z, float margin = 0f)
            => x > X0 - margin && x < X1 + margin && z > Z0 - margin && z < Z1 + margin;
    }

    /// <summary>
    /// Where a building goes. <see cref="W"/> is its width along the frontage (local X) and <see cref="D"/> its depth
    /// (local Z); the front faces local +Z, turned by <see cref="Yaw"/> (0 = north, 90 = east, 180 = south, -90 = west).
    /// </summary>
    public sealed class Placement
    {
        public string Label;
        public Use Use;
        public float X, Z, Yaw, W, D, Height;

        bool Turned => ((int)System.Math.Round(Yaw / 90f) & 1) != 0;
        public float SizeX => Turned ? D : W;
        public float SizeZ => Turned ? W : D;
        public float X0 => X - SizeX / 2f;
        public float X1 => X + SizeX / 2f;
        public float Z0 => Z - SizeZ / 2f;
        public float Z1 => Z + SizeZ / 2f;
    }

    /// <summary>One unit in a row of small shops.</summary>
    public sealed class Shop
    {
        public Placement At;
        public ShopType Type;
        public string Sign;
        public string Colour;     // fascia colour, "#RRGGBB"
        public string TextColour; // sign lettering
        public bool Roof = true;  // false when something is built on top (the rooftop car park)
    }

    /// <summary>
    /// The town's layout as plain data (no Unity types), shared by the 3D builders and the 2D map export
    /// (<see cref="TownMapSvg"/>). North = +Z, east = +X, the office sits at the origin.
    /// </summary>
    public static class TownPlan
    {
        // ---------------------------------------------------------------- roads
        public const float ArmW = 7f, MainW = 9f, Walk = 2f;
        public const float MainX = -60f;
        public const float RoundX = -18f, RoundZ = -19f, RoundR = 9f, IslandR = 4f;
        public const float SpurX = 40f, SpurEndZ = 24f;
        public const float SouthArmEndZ = -70f;
        public const float WestStreetX = -100f, HillRoadZ = -43.5f;
        public const float RoadMin = -160f, RoadMax = 70f, WestEdge = -160f;

        public const float NsW = RoundX - ArmW / 2f, NsE = RoundX + ArmW / 2f;   // north/south arms (x)
        public const float EwS = RoundZ - ArmW / 2f, EwN = RoundZ + ArmW / 2f;   // west/east arms (z)
        public const float MainW0 = MainX - MainW / 2f, MainE = MainX + MainW / 2f;
        public const float SpurW = SpurX - ArmW / 2f, SpurE = SpurX + ArmW / 2f;
        public const float WsW = WestStreetX - ArmW / 2f, WsE = WestStreetX + ArmW / 2f;
        public const float HrS = HillRoadZ - ArmW / 2f, HrN = HillRoadZ + ArmW / 2f;
        public const float Clip = 8.5f; // pavements stop this far from the roundabout centre

        // ---------------------------------------------------------------- buildings with fixed footprints
        public const float OfficeX0 = -12.2f, OfficeX1 = 12.2f, OfficeZ0 = -9.2f, OfficeZ1 = 9.2f;
        public const float MscpX0 = 14f, MscpX1 = 36f, MscpZ0 = -50f, MscpZ1 = -26f;
        public const float RoofParkX0 = -96f, RoofParkX1 = -68f, RoofParkZ0 = -90f, RoofParkZ1 = -51f;
        public const float RoofParkRampX0 = -100f, RoofParkH = 4.5f;
        public const float SquareX0 = MainE + Walk, SquareX1 = -4f, SquareZ0 = -122f, SquareZ1 = -88f;
        public const float AlleyX0 = -20f, AlleyX1 = -16f;

        /// <summary>Zebra crossings: position and whether pedestrians cross along X (over a north–south road).</summary>
        public static readonly (float x, float z, bool crossAlongX)[] Crossings =
        {
            (-3.2f, RoundZ, false),       // office front ↔ gym, over the east arm
            (RoundX, 2f, true),           // supermarket ↔ office, over the north arm
            (MainX, -100f, true),         // square ↔ rooftop car park, over the main road
            (MainX, 25f, true),           // west shops ↔ supermarket, over the main road
        };

        public static readonly List<Area> Areas = new List<Area>();
        public static readonly List<Placement> Buildings = new List<Placement>();
        public static readonly List<Shop> Shops = new List<Shop>();

        public static Placement Supermarket, Burger, Coffee, Gym, Tower, Office, MultiStorey, RoofPark;

        static TownPlan()
        {
            Roads();
            Pavements();
            EastSide();
            WestSide();
            SouthSide();
        }

        // ---------------------------------------------------------------- helpers
        static void Add(string name, Ground kind, float x0, float x1, float z0, float z1, bool alongX = false)
            => Areas.Add(new Area { Name = name, Kind = kind, X0 = x0, X1 = x1, Z0 = z0, Z1 = z1, RunsAlongX = alongX });

        static void Walkway(float x0, float x1, float z0, float z1) => Add("Pavement", Ground.Pavement, x0, x1, z0, z1);
        static void Lot(float x0, float x1, float z0, float z1, string name = "CarPark") => Add(name, Ground.CarPark, x0, x1, z0, z1);
        static void RoadZ(string name, float x, float w, float z0, float z1) => Add(name, Ground.Road, x - w / 2f, x + w / 2f, z0, z1);
        static void RoadX(string name, float z, float w, float x0, float x1) => Add(name, Ground.Road, x0, x1, z - w / 2f, z + w / 2f, true);

        /// <summary>A north–south pavement broken by dropped kerbs (car park entrances) at the given (from, to) z ranges.</summary>
        static void WalkZ(float x0, float x1, float z0, float z1, params (float a, float b)[] gaps)
        {
            float z = z0;
            foreach (var g in gaps) { Walkway(x0, x1, z, g.a); Lot(x0, x1, g.a, g.b, "DroppedKerb"); z = g.b; }
            Walkway(x0, x1, z, z1);
        }

        /// <summary>An east–west pavement broken by dropped kerbs at the given (from, to) x ranges.</summary>
        static void WalkX(float z0, float z1, float x0, float x1, params (float a, float b)[] gaps)
        {
            float x = x0;
            foreach (var g in gaps) { Walkway(x, g.a, z0, z1); Lot(g.a, g.b, z0, z1, "DroppedKerb"); x = g.b; }
            Walkway(x, x1, z0, z1);
        }

        static Placement Place(string label, Use use, float x, float z, float yaw, float w, float d, float h)
        {
            var p = new Placement { Label = label, Use = use, X = x, Z = z, Yaw = yaw, W = w, D = d, Height = h };
            Buildings.Add(p);
            return p;
        }

        static void AddShop(string sign, ShopType type, string colour, string text, float x, float z, float yaw, float w, float d,
            float h = 4.2f, bool roof = true)
        {
            var use = type == ShopType.Takeaway || type == ShopType.Restaurant || type == ShopType.Pub || type == ShopType.Bakery
                ? Use.Food : type == ShopType.Gym ? Use.Leisure : Use.Shop;
            Shops.Add(new Shop
            {
                At = Place(sign, use, x, z, yaw, w, d, h), Type = type, Sign = sign, Colour = colour, TextColour = text, Roof = roof,
            });
        }

        // ---------------------------------------------------------------- roads
        static void Roads()
        {
            RoadZ("Main Road", MainX, MainW, RoadMin, RoadMax);
            RoadX("Roundabout West Arm", RoundZ, ArmW, MainE, RoundX - 7f);
            RoadZ("Roundabout North Arm", RoundX, ArmW, RoundZ + 7f, RoadMax);
            RoadZ("Roundabout South Arm", RoundX, ArmW, SouthArmEndZ, RoundZ - 7f);
            RoadX("Roundabout East Arm", RoundZ, ArmW, RoundX + 7f, SpurE);
            RoadZ("Car Park Spur", SpurX, ArmW, EwN, SpurEndZ);
            RoadX("Hill Road", HillRoadZ, ArmW, WestEdge, MainW0);
            RoadZ("West Street", WestStreetX, ArmW, HrN, RoadMax);
        }

        static void Pavements()
        {
            // Main road (west side split by Hill Road, east side by the roundabout's west arm)
            WalkZ(MainW0 - Walk, MainW0, RoadMin, HrS);
            WalkZ(MainW0 - Walk, MainW0, HrN, RoadMax);
            WalkZ(MainE, MainE + Walk, RoadMin, EwS);
            WalkZ(MainE, MainE + Walk, EwN, RoadMax);

            // Roundabout arms
            WalkX(EwN, EwN + Walk, MainE + Walk, RoundX - Clip);
            WalkX(EwS - Walk, EwS, MainE + Walk, RoundX - Clip);
            WalkZ(NsW - Walk, NsW, RoundZ + Clip, RoadMax, (-7f, -3f));
            WalkZ(NsE, OfficeX0, RoundZ + Clip, RoadMax, (16f, 20f));
            WalkZ(NsW - Walk, NsW, SouthArmEndZ, RoundZ - Clip, (-66f, -62f), (-58f, -54f), (-44f, -40f), (-33f, -29f));
            WalkZ(NsE, NsE + Walk, SouthArmEndZ, RoundZ - Clip, (-61f, -58f));
            WalkX(EwN, EwN + Walk, RoundX + Clip, SpurW);
            WalkX(EwS - Walk, EwS, RoundX + Clip, SpurE + Walk, (MscpX0, MscpX0 + 6f));
            WalkZ(SpurW - Walk, SpurW, EwN + Walk, SpurEndZ, (-8f, -3f), (10f, 15f));
            WalkZ(SpurE, SpurE + Walk, EwN, SpurEndZ);
            Walkway(SpurW - Walk, SpurE + Walk, SpurEndZ, SpurEndZ + Walk);

            // Hill Road and West Street
            WalkX(HrN, HrN + Walk, WestEdge, WsW);
            WalkX(HrN, HrN + Walk, WsE, MainW0 - Walk);
            WalkX(HrS - Walk, HrS, WestEdge, MainW0 - Walk, (RoofParkRampX0, RoofParkX0));
            WalkZ(WsW - Walk, WsW, HrN + Walk, RoadMax);
            WalkZ(WsE, WsE + Walk, HrN + Walk, RoadMax, (-20f, -16f), (28f, 32f));
        }

        // ---------------------------------------------------------------- east of the main road (the original town)
        static void EastSide()
        {
            Office = Place("Office", Use.Office, 0f, 0f, 0f, OfficeX1 - OfficeX0, OfficeZ1 - OfficeZ0, 15f);

            // Supermarket (entrance south) and its car park
            Supermarket = Place("Supermarket", Use.Shop, -40f, 16f, 180f, 22.4f, 16f, 5.5f);
            Walkway(-51.2f, NsW - Walk, 3.5f, 8f);
            Lot(-51.2f, NsW - Walk, EwN + Walk, 3.5f);

            // Office plaza, office car parks
            Add("Plaza", Ground.Paving, OfficeX0, OfficeX1, EwN + Walk, OfficeZ0);
            Walkway(OfficeX0, OfficeX1, OfficeZ1, 11f);
            Walkway(OfficeX1, 14f, EwN + Walk, 11f);
            Lot(OfficeX0, 14f, 11f, 26f);
            Lot(14f, SpurW - Walk, EwN + Walk, 26f);

            // Gym, multi-storey car park, south car park
            Gym = Place("Gym", Use.Leisure, 1f, -38f, 0f, 18f, 24f, 6.5f);
            MultiStorey = Place("Multi-storey car park", Use.Parking, (MscpX0 + MscpX1) / 2f, (MscpZ0 + MscpZ1) / 2f, 0f,
                MscpX1 - MscpX0, MscpZ1 - MscpZ0, 10f);
            Walkway(RoundX + Clip, MscpX0, -26f, EwS - Walk);
            Walkway(MscpX0 + 6f, MscpX1 + 1.5f, -26f, EwS - Walk);
            Lot(MscpX0, MscpX0 + 6f, -26f, EwS - Walk);
            Walkway(10f, MscpX0, -50f, -26f);
            Walkway(MscpX1, MscpX1 + 1.5f, -50f, -26f);
            Walkway(NsE + Walk, MscpX1 + 1.5f, -52f, -50f);
            Lot(NsE + Walk, 12f, -67f, -52f);

            // Burger restaurant and coffee shop with their drive-thru lanes
            Burger = Place("Burger restaurant", Use.Food, -38f, -36f, 0f, 20f, 16f, 5f);
            float e = NsW - Walk;
            Lot(-52f, e, -28f, EwS - Walk, "DriveThru");
            Lot(-52f, e, -48f, -44f, "DriveThru");
            Lot(-52f, -48f, -44f, -28f, "DriveThru");
            Lot(-28f, e, -44f, -28f, "DriveThru");
            Walkway(-52f, e, -50.5f, -48f);
            Coffee = Place("Coffee shop", Use.Food, -34f, -60f, -90f, 12f, 9f, 3.9f);
            Lot(-42.5f, e, -54f, -50.5f, "DriveThru");
            Lot(-42.5f, e, -70f, -66f, "DriveThru");
            Lot(-42.5f, -38.5f, -66f, -54f, "DriveThru");
            Lot(-29.5f, e, -66f, -54f, "DriveThru");
            Add("Terrace", Ground.Paving, MainE + Walk, -42.5f, SouthArmEndZ, -50.5f);
            Walkway(MainE + Walk, -52f, -50.5f, EwS - Walk);
        }

        // ---------------------------------------------------------------- west of the main road
        static void WestSide()
        {
            const float front = MainW0 - Walk - 1.5f; // shop fronts and the tower stand back behind a forecourt
            Walkway(front, MainW0 - Walk, HrN + Walk, RoadMax);
            Walkway(front, MainW0 - Walk, RoofParkZ0 - 2f, HrS - Walk);

            // Office tower on a two-storey podium, with its car park behind
            Tower = Place("Office tower", Use.Office, front - 10f, -17f, 90f, 38f, 20f, 48f);
            Lot(WsE + Walk, front - 20f, -36f, 2f);

            // Row of shops facing the main road, with a service yard behind
            AddShop("JAPANESE RESTAURANT", ShopType.Restaurant, "#1E1E1E", "#E53935", front - 6f, 11f, 90f, 12f, 12f);
            AddShop("BEAUTY & NAILS", ShopType.Salon, "#D86A9A", "#FFFFFF", front - 6f, 24f, 90f, 12f, 12f);
            AddShop("CHINESE TAKEAWAY", ShopType.Takeaway, "#9E1B1B", "#FFD54F", front - 6f, 37f, 90f, 12f, 12f);
            AddShop("LAUNDRETTE", ShopType.Laundrette, "#2E6DB4", "#FFFFFF", front - 6f, 50f, 90f, 12f, 12f);
            Lot(WsE + Walk, front - 12f, 4f, 56f, "ServiceYard");

            // Rooftop car park over a row of shops, with a ramp up its west side from Hill Road
            // (The map footprint is the storage block behind the shops; the deck covers both.)
            RoofPark = Place("Rooftop car park", Use.Parking, (RoofParkX0 + front - 12f) / 2f, (RoofParkZ0 + RoofParkZ1) / 2f, 0f,
                front - 12f - RoofParkX0, RoofParkZ1 - RoofParkZ0, RoofParkH);
            Placement ramp = Place("Ramp", Use.Parking, (RoofParkRampX0 + RoofParkX0) / 2f, (RoofParkZ0 + RoofParkZ1) / 2f, 0f,
                RoofParkX0 - RoofParkRampX0, RoofParkZ1 - RoofParkZ0, RoofParkH);
            ramp.Label = "";
            Lot(RoofParkRampX0, RoofParkX0, RoofParkZ1, HrS - Walk, "RampEntry");
            Walkway(RoofParkX0, front, RoofParkZ1, HrS - Walk);
            AddShop("CAR HIRE", ShopType.Desk, "#2E7D32", "#FFFFFF", front - 6f, -57f, 90f, 12f, 12f, 4.2f, false);
            AddShop("PRINT & COPY", ShopType.Retail, "#1565C0", "#FFFFFF", front - 6f, -70f, 90f, 12f, 12f, 4.2f, false);
            AddShop("FRIED CHICKEN", ShopType.Takeaway, "#D32F2F", "#FFFFFF", front - 6f, -83.5f, 90f, 13f, 12f, 4.2f, false);
        }

        // ---------------------------------------------------------------- south: shop parade, town square, shops
        static void SouthSide()
        {
            const float east = 8f;
            Walkway(MainE + Walk, east, -74f, SouthArmEndZ);                 // along the backs of the parade
            Add("Alley", Ground.Paving, AlleyX0, AlleyX1, -88f, -74f);       // passage through to the square

            // Parade along the north side of the square, facing south onto it
            AddShop("BOXING GYM", ShopType.Gym, "#212121", "#FFC107", -47.75f, -81f, 180f, 11.5f, 14f);
            AddShop("SANDWICH BAR", ShopType.Takeaway, "#1B5E20", "#FFEB3B", -36.5f, -81f, 180f, 11f, 14f);
            AddShop("PHARMACY", ShopType.Pharmacy, "#00897B", "#FFFFFF", -25.5f, -81f, 180f, 11f, 14f);
            AddShop("NAIL STUDIO", ShopType.Salon, "#8E24AA", "#FFFFFF", -10f, -81f, 180f, 12f, 14f);
            AddShop("THE RED LION", ShopType.Pub, "#3E2723", "#FFC107", 2f, -81f, 180f, 12f, 14f, 5f);

            Add("Town Square", Ground.Square, SquareX0, SquareX1, SquareZ0, SquareZ1);

            // East side of the square, facing west
            AddShop("BARBERS", ShopType.Barber, "#0D47A1", "#FFFFFF", 2f, -93.5f, -90f, 11f, 12f);
            AddShop("BOOKSHOP", ShopType.Retail, "#4E342E", "#FFE0B2", 2f, -104.5f, -90f, 11f, 12f);
            AddShop("ESTATE AGENTS", ShopType.Desk, "#37474F", "#FFFFFF", 2f, -116f, -90f, 12f, 12f);

            // South side of the square, facing north
            AddShop("BAKERY", ShopType.Bakery, "#F5DEB3", "#5D4037", -47.25f, -128f, 0f, 12.5f, 12f);
            AddShop("PIZZA", ShopType.Takeaway, "#C62828", "#FFFFFF", -35f, -128f, 0f, 12f, 12f);
            AddShop("CURRY HOUSE", ShopType.Restaurant, "#6A1B9A", "#FFD54F", -23f, -128f, 0f, 12f, 12f);
            AddShop("NEWSAGENT", ShopType.Retail, "#1565C0", "#FFFFFF", -10.75f, -128f, 0f, 12.5f, 12f);
            AddShop("CHARITY SHOP", ShopType.Retail, "#2E7D32", "#FFFFFF", 1.75f, -128f, 0f, 12.5f, 12f);
            Walkway(MainE + Walk, east, -136f, -134f);
        }
    }
}
