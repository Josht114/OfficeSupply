using System.Collections.Generic;

namespace OfficeSupply
{
    public enum Ground { Road, Pavement, Paving, CarPark, Square, Water, Park }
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
        public const float SouthArmEndZ = -71f;                 // where the south arm meets Market Lane
        public const float NorthRoadZ = 61.5f, OfficeLaneZ = 31.5f;   // east–west roads in the north
        public const float MarketLaneZ = -67.5f, SouthRoadZ = -140f;  // east–west roads in the south
        public const float MarketStX = 14f;                           // north–south street east of the square
        public const float WestStreetX = -100f, HillRoadZ = -43.5f;
        public const float RoadMin = -175f, RoadMax = 110f, WestEdge = -160f;

        /// <summary>The fence around the playable town; roads that cross it are closed with roadblocks.</summary>
        public const float FenceX0 = -110f, FenceX1 = 48f, FenceZ0 = -148f, FenceZ1 = 70f;

        public const float NsW = RoundX - ArmW / 2f, NsE = RoundX + ArmW / 2f;   // north/south arms (x)
        public const float EwS = RoundZ - ArmW / 2f, EwN = RoundZ + ArmW / 2f;   // west/east arms (z)
        public const float MainW0 = MainX - MainW / 2f, MainE = MainX + MainW / 2f;
        public const float SpurW = SpurX - ArmW / 2f, SpurE = SpurX + ArmW / 2f;
        public const float WsW = WestStreetX - ArmW / 2f, WsE = WestStreetX + ArmW / 2f;
        public const float HrS = HillRoadZ - ArmW / 2f, HrN = HillRoadZ + ArmW / 2f;
        public const float NrS = NorthRoadZ - ArmW / 2f, NrN = NorthRoadZ + ArmW / 2f;   // North Road (z)
        public const float OlS = OfficeLaneZ - ArmW / 2f, OlN = OfficeLaneZ + ArmW / 2f; // Office Lane (z)
        public const float MlS = MarketLaneZ - ArmW / 2f, MlN = MarketLaneZ + ArmW / 2f; // Market Lane (z)
        public const float SrS = SouthRoadZ - ArmW / 2f, SrN = SouthRoadZ + ArmW / 2f;   // South Road (z)
        public const float MsW = MarketStX - ArmW / 2f, MsE = MarketStX + ArmW / 2f;     // Market Street (x)
        public const float Clip = 8.5f; // pavements stop this far from the roundabout centre

        // ---------------------------------------------------------------- buildings with fixed footprints
        public const float OfficeX0 = -12.2f, OfficeX1 = 12.2f, OfficeZ0 = -9.2f, OfficeZ1 = 9.2f;
        public const float MscpX0 = 14f, MscpX1 = 36f, MscpZ0 = -59f, MscpZ1 = -26f;

        // Shopping centre (between Main Road and the supermarket) and the riverside north of it
        public const float MallX0 = -53.5f, MallX1 = -36.5f, MallZ0 = -13.5f, MallZ1 = 48.5f, MallDoorZ = 25f;
        public const float NorthArmEndZ = 26f;                       // the north arm now stops at the gardens
        public const float RiverZ0 = 50.5f, RiverZ1 = 56f, RiverX0 = -53.5f, EastEdge = 50f;
        public const float GardenX0 = -36.5f, GardenX1 = -4f, GardenZ0 = 28.5f, GardenZ1 = 48.5f;
        public const float RiverLotX0 = -4f, RiverLotX1 = 34.5f;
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
            (MainX, MallDoorZ, true),     // west shops ↔ shopping centre, over the main road
        };

        public static readonly List<Area> Areas = new List<Area>();
        public static readonly List<Placement> Buildings = new List<Placement>();
        public static readonly List<Shop> Shops = new List<Shop>();

        /// <summary>Where roads cross the fence: the stretch of fence line (x0..x1, z0..z1) to close off.</summary>
        public static readonly List<Area> Roadblocks = new List<Area>();

        public static Placement Supermarket, Burger, Coffee, Gym, Tower, Office, MultiStorey, RoofPark, Mall;

        static TownPlan()
        {
            Roads();
            Pavements();
            EastSide();
            WestSide();
            SouthSide();
            FindRoadblocks();
        }

        /// <summary>Every road that crosses the fence gets a roadblock across its full width on the fence line.</summary>
        static void FindRoadblocks()
        {
            foreach (var a in Areas)
            {
                if (a.Kind != Ground.Road) continue;
                if (a.RunsAlongX)
                {
                    foreach (float fx in new[] { FenceX0, FenceX1 })
                        if (a.X0 < fx && a.X1 > fx)
                            Roadblocks.Add(new Area { Name = a.Name, Kind = Ground.Road, X0 = fx, X1 = fx, Z0 = a.Z0, Z1 = a.Z1, RunsAlongX = false });
                }
                else
                {
                    foreach (float fz in new[] { FenceZ0, FenceZ1 })
                        if (a.Z0 < fz && a.Z1 > fz)
                            Roadblocks.Add(new Area { Name = a.Name, Kind = Ground.Road, X0 = a.X0, X1 = a.X1, Z0 = fz, Z1 = fz, RunsAlongX = true });
                }
            }
        }

        /// <summary>
        /// One of the 4 x 2 hedged beds in the riverside gardens (column 0..3 west to east, row 0..1 south to north),
        /// leaving a 2 m path round the edge and 2.5 m paths between beds.
        /// </summary>
        public static (float x0, float x1, float z0, float z1) GardenBed(int col, int row)
        {
            const float edge = 2f, gap = 2.5f;
            float bw = (GardenX1 - GardenX0 - 2f * edge - 3f * gap) / 4f, bd = (GardenZ1 - GardenZ0 - 2f * edge - gap) / 2f;
            float x0 = GardenX0 + edge + col * (bw + gap), z0 = GardenZ0 + edge + row * (bd + gap);
            return (x0, x0 + bw, z0, z0 + bd);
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
            RoadZ("Roundabout North Arm", RoundX, ArmW, RoundZ + 7f, NorthArmEndZ);
            RoadZ("Roundabout South Arm", RoundX, ArmW, SouthArmEndZ, RoundZ - 7f);
            RoadX("Roundabout East Arm", RoundZ, ArmW, RoundX + 7f, SpurE);
            RoadZ("Car Park Spur", SpurX, ArmW, EwN, OlS);
            RoadX("Hill Road", HillRoadZ, ArmW, WestEdge, MainW0);
            RoadZ("West Street", WestStreetX, ArmW, HrN, RoadMax);
            RoadX("North Road", NorthRoadZ, ArmW, WsE, MainW0);
            RoadX("North Road", NorthRoadZ, ArmW, MainE, RoadMax);
            RoadX("Office Lane", OfficeLaneZ, ArmW, SpurW, RoadMax);
            RoadX("Market Lane", MarketLaneZ, ArmW, NsE, MsE);
            RoadZ("Market Street", MarketStX, ArmW, SrN, MlS);
            RoadX("South Road", SouthRoadZ, ArmW, MainE, MsE);
        }

        static void Pavements()
        {
            // Main road (west side split by Hill Road and North Road, east side by the roundabout's west arm,
            // North Road and South Road)
            WalkZ(MainW0 - Walk, MainW0, RoadMin, HrS);
            WalkZ(MainW0 - Walk, MainW0, HrN, NrS - Walk);
            WalkZ(MainW0 - Walk, MainW0, NrN + Walk, RoadMax);
            WalkZ(MainE, MainE + Walk, RoadMin, SrS - Walk);
            WalkZ(MainE, MainE + Walk, SrN, EwS);
            WalkZ(MainE, MainE + Walk, EwN, NrS - Walk);
            WalkZ(MainE, MainE + Walk, NrN + Walk, RoadMax);

            // Roundabout arms
            WalkX(EwN, EwN + Walk, MainE + Walk, RoundX - Clip);
            WalkX(EwS - Walk, EwS, MainE + Walk, RoundX - Clip);
            WalkZ(NsW - Walk, NsW, RoundZ + Clip, NorthArmEndZ);
            WalkZ(NsE, OfficeX0, RoundZ + Clip, NorthArmEndZ, (16f, 20f));
            WalkZ(NsW - Walk, NsW, -70f, RoundZ - Clip, (-66f, -62f), (-58f, -54f), (-44f, -40f), (-33f, -29f));
            WalkZ(NsE, NsE + Walk, MlN, RoundZ - Clip, (-61f, -58f));
            WalkX(EwN, EwN + Walk, RoundX + Clip, SpurW);
            WalkX(EwS - Walk, EwS, RoundX + Clip, SpurE + Walk, (MscpX0, MscpX0 + 6f));
            WalkZ(SpurW - Walk, SpurW, EwN + Walk, 33.5f, (-8f, -3f), (10f, 15f));
            Lot(SpurW - Walk, SpurW, 33.5f, OlN + Walk, "DroppedKerb");       // into the riverside car park
            WalkZ(SpurE, SpurE + Walk, EwN, OlS - Walk);

            // Hill Road and West Street
            WalkX(HrN, HrN + Walk, WestEdge, WsW);
            WalkX(HrN, HrN + Walk, WsE, MainW0 - Walk);
            WalkX(HrS - Walk, HrS, WestEdge, MainW0 - Walk, (RoofParkRampX0, RoofParkX0));
            WalkZ(WsW - Walk, WsW, HrN + Walk, RoadMax);
            WalkZ(WsE, WsE + Walk, HrN + Walk, NrS - Walk, (-20f, -16f), (28f, 32f));
            WalkZ(WsE, WsE + Walk, NrN + Walk, RoadMax);

            // North Road and Office Lane
            foreach (var (x0, x1) in new[] { (WsE, MainW0), (MainE, EastEdge) })
            {
                Walkway(x0, x1, NrS - Walk, NrS);
                Walkway(x0, x1, NrN, NrN + Walk);
            }
            Walkway(SpurE, EastEdge, OlS - Walk, OlS);
            Walkway(SpurW, EastEdge, OlN, OlN + Walk);

            // Market Lane, Market Street and South Road
            Walkway(MsE, MsE + Walk, MlS, MlN);                         // round the corner at the east end
            WalkZ(MsW - Walk, MsW, SrN + 2.5f, MlS);
            WalkZ(MsE, MsE + Walk, SrN, MlS);
            Walkway(MainE + Walk, MsW, SrN, SrN + 2.5f);               // also runs along the backs of the shops
            Walkway(MainE, MsE + Walk, SrS - Walk, SrS);
        }

        // ---------------------------------------------------------------- east of the main road (the original town)
        static void EastSide()
        {
            Office = Place("Office", Use.Office, 0f, 0f, 0f, OfficeX1 - OfficeX0, OfficeZ1 - OfficeZ0, 15f);

            // Shopping centre along Main Road, and a long narrow supermarket facing the north arm
            Mall = Place("Shopping centre", Use.Shop, (MallX0 + MallX1) / 2f, (MallZ0 + MallZ1) / 2f, 0f,
                MallX1 - MallX0, MallZ1 - MallZ0, 11f);
            Supermarket = Place("Supermarket", Use.Shop, -30.5f, 4.75f, 90f, 31.5f, 10f, 5.5f);
            Add("Supermarket Forecourt", Ground.Paving, -25.5f, NsW - Walk, EwN + Walk, 20.5f);

            // Riverside: the river along North Road, a path along its bank, formal gardens and a car park
            Add("River", Ground.Water, RiverX0, EastEdge, RiverZ0, RiverZ1, true);
            Add("Riverside Walk", Ground.Paving, MallX0, EastEdge, GardenZ1, RiverZ0);
            Add("Gardens", Ground.Park, GardenX0, GardenX1, GardenZ0, GardenZ1);
            Lot(RiverLotX0, RiverLotX1, GardenZ0, GardenZ1, "Riverside Car Park");
            Add("Garden Walk", Ground.Paving, NsW - Walk, SpurW - Walk, NorthArmEndZ, GardenZ0);

            // Office plaza, office car parks
            Add("Plaza", Ground.Paving, OfficeX0, OfficeX1, EwN + Walk, OfficeZ0);
            Walkway(OfficeX0, OfficeX1, OfficeZ1, 11f);
            Walkway(OfficeX1, 14f, EwN + Walk, 11f);
            Lot(OfficeX0, 14f, 11f, 26f);
            Lot(14f, SpurW - Walk, EwN + Walk, 26f);

            // Gym, multi-storey car park, south car park
            Gym = Place("Gym", Use.Leisure, 1f, (MscpZ0 + MscpZ1) / 2f, 0f, 18f, MscpZ1 - MscpZ0, 6.5f);
            MultiStorey = Place("Multi-storey car park", Use.Parking, (MscpX0 + MscpX1) / 2f, (MscpZ0 + MscpZ1) / 2f, 0f,
                MscpX1 - MscpX0, MscpZ1 - MscpZ0, 10f);
            Walkway(RoundX + Clip, MscpX0, -26f, EwS - Walk);
            Walkway(MscpX0 + 6f, MscpX1 + 1.5f, -26f, EwS - Walk);
            Lot(MscpX0, MscpX0 + 6f, -26f, EwS - Walk);
            Walkway(10f, MscpX0, MscpZ0, -26f);                        // path between gym and car park
            Walkway(MscpX1, MscpX1 + 1.5f, MscpZ0, -26f);
            Walkway(-8f, MscpX1 + 1.5f, MlN, MscpZ0);                  // behind both, along Market Lane
            Walkway(NsE + Walk, -8f, MlN, -62f);
            Lot(NsE + Walk, -8f, -62f, -52f);                          // small car park beside the gym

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
            Add("Terrace", Ground.Paving, MainE + Walk, -42.5f, -70f, -50.5f);
            Walkway(MainE + Walk, -52f, -50.5f, EwS - Walk);
        }

        // ---------------------------------------------------------------- west of the main road
        static void WestSide()
        {
            const float front = MainW0 - Walk - 1.5f; // shop fronts and the tower stand back behind a forecourt
            Walkway(front, MainW0 - Walk, HrN + Walk, NrS - Walk);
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
            Walkway(MainE + Walk, NsW, -74f, -70f);                          // along the backs of the parade
            Walkway(NsW, east, -74f, MlS);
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
        }
    }
}
