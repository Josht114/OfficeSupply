using System.Collections.Generic;

namespace OfficeSupply
{
    public enum Ground { Road, Pavement, Paving, CarPark, Square, Water, Park, Cobbles }
    public enum Use { Office, Shop, Food, Leisure, Parking, Homes }

    public enum ShopType
    {
        Takeaway, Restaurant, Salon, Barber, Pub, Gym, Pharmacy, Laundrette, Bakery, Desk, Retail,
    }

    /// <summary>What someone sells from behind the counter of a shop, besides the shop's own trade.</summary>
    public enum Trade { None, Guns, Armour, Melee }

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

    /// <summary>A timber-framed house in the old town: its plot, what it sells, its sign and its render colour.</summary>
    public sealed class OldHouse
    {
        public Placement At;
        public ShopType Type;
        public string Sign, Render;
    }

    /// <summary>One unit in a row of small shops.</summary>
    public sealed class Shop
    {
        public Placement At;
        public ShopType Type;
        public string Sign;
        public string Colour;     // fascia colour, "#RRGGBB"
        public string TextColour; // sign lettering
        public string Wall, Accent; // optional wall and trim colours; a shop with an accent gets the full house style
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
        public const float FenceX0 = -142f, FenceX1 = 48f, FenceZ0 = -148f, FenceZ1 = 205f;

        // The six-way roundabout north of North Road, and the roads round its district
        public const float BigX = MainX, BigZ = 126f, BigR = 34f, BigIslandR = 25f;
        public const float WestWayX = -132f, WestWayLinkZ = 72f, HighRoadZ = 189f, EastRoadX = SpurX;
        public const float RingWestArmZ = 112f, RingEastArmZ = 138f, RingSouthEastArmZ = 104f, GroveLaneX = RoundX;
        public const float RingNwArmX = -78f, RingNeArmX = -42f, RidgeLaneZ = 196.5f, NorthRoadsEnd = RidgeLaneZ + ArmW / 2f;
        public const float WwW = WestWayX - ArmW / 2f, WwE = WestWayX + ArmW / 2f;         // West Way (x)
        public const float HiS = HighRoadZ - ArmW / 2f, HiN = HighRoadZ + ArmW / 2f;       // High Road (z)
        public const float ErW = EastRoadX - ArmW / 2f, ErE = EastRoadX + ArmW / 2f;       // East Road (x)

        // The walled old town, south of the rooftop car park
        public const float OldX0 = -107f, OldX1 = -68f, OldZ0 = -145f, OldZ1 = -92.5f, OldGateZ = -103f;
        public const float MarketPlaceX0 = -97f, MarketPlaceX1 = -77f, MarketPlaceZ0 = -129f, MarketPlaceZ1 = -112f;

        /// <summary>Every roundabout: centre, outer radius of the carriageway, radius of the central island.</summary>
        public static readonly (float x, float z, float r, float island)[] Rings =
        {
            (RoundX, RoundZ, RoundR, IslandR),
            (BigX, BigZ, BigR, BigIslandR),
        };

        /// <summary>
        /// How far from the big roundabout's centre, along an arm, its disc still covers the whole width of an arm
        /// whose far edge is <paramref name="offset"/> off the centre line: arms run in to there so no grass shows.
        /// </summary>
        static float RingReach(float offset) => (float)System.Math.Sqrt(BigR * BigR - offset * offset) - 0.5f;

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
        // East Road's bridge over the river: it humps up from BridgeZ0 to North Road, footways included
        public const float BridgeZ0 = 44f, BridgeRise = 0.6f, BridgeX0 = SpurX - ArmW / 2f - Walk, BridgeX1 = SpurX + ArmW / 2f + Walk;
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

        /// <summary>Shops with a vendor in them. They have to be ones with a till at the back (Retail or Pharmacy).</summary>
        public static readonly (string shop, Trade sells)[] Vendors =
        {
            ("PRINT & COPY", Trade.Guns), ("NEWSAGENT", Trade.Guns),
            ("CHARITY SHOP", Trade.Armour), ("PHARMACY", Trade.Armour),
            ("BOOKSHOP", Trade.Melee),
        };

        public static Trade VendorIn(string shop)
        {
            foreach (var v in Vendors) if (v.shop == shop) return v.sells;
            return Trade.None;
        }

        /// <summary>The old town's timber-framed houses, with their signs and colours.</summary>
        public static readonly List<OldHouse> OldTown = new List<OldHouse>();

        /// <summary>Where roads cross the fence: the stretch of fence line (x0..x1, z0..z1) to close off.</summary>
        public static readonly List<Area> Roadblocks = new List<Area>();

        public static Placement Supermarket, Burger, Coffee, Gym, Tower, Office, MultiStorey, RoofPark, Mall, Guildhall, Pyramid;

        static TownPlan()
        {
            Roads();
            Pavements();
            EastSide();
            WestSide();
            SouthSide();
            RingDistrict();
            OldTownPlan();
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

        // ---------------------------------------------------------------- six-way roundabout district
        static void RingDistrict()
        {
            // Blocks of flats in the spaces between the roundabout's arms
            (string name, float x0, float x1, float z0, float z1, float yaw, float h)[] flats =
            {
                ("Elm Court", -91.5f, -69.5f, 71f, 89f, 180f, 15f),
                ("Oak House", -50f, -27f, 71f, 91f, 180f, 12f),
                ("Ash Court", -123f, -97f, 81f, 103f, 0f, 18f),
                ("Birch House", -123f, -99f, 121f, 147f, -90f, 15f),
                ("Cedar Court", -123f, -99f, 153f, 180f, -90f, 21f),
                ("Hazel House", -70f, -50f, 168f, 190f, 180f, 12f),
                ("Rowan Court", -20f, 32f, 113f, 130f, 0f, 21f),
                ("Poplar House", -10f, 32f, 70f, 105f, 180f, 18f),
            };
            // A giant glass pyramid with an indoor snow slope and a skatepark, facing the east arm
            Pyramid = Place("The Pyramid", Use.Leisure, 1f, 163.5f, 0f, 64f, 36f, 35f);

            foreach (var f in flats)
            {
                bool sideways = System.Math.Abs(f.yaw) == 90f;
                float sx = f.x1 - f.x0, sz = f.z1 - f.z0;
                Place(f.name, Use.Homes, (f.x0 + f.x1) / 2f, (f.z0 + f.z1) / 2f, f.yaw, sideways ? sz : sx, sideways ? sx : sz, f.h);
            }
        }

        // ---------------------------------------------------------------- the old town
        static void OldTownPlan()
        {
            // Cobbled High Street from the gate, a lane down to the Market Place
            Add("High Street", Ground.Cobbles, OldX0 + 2.5f, MainW0 - Walk, OldGateZ - 3f, OldGateZ + 3f, true);
            Add("Church Lane", Ground.Cobbles, -90f, -84f, MarketPlaceZ1, OldGateZ - 3f);
            Add("Market Place", Ground.Cobbles, MarketPlaceX0, MarketPlaceX1, MarketPlaceZ0, MarketPlaceZ1);

            // North side of High Street (fronts face south)
            (string sign, ShopType type, string render)[] north =
            {
                ("TEA ROOM", ShopType.Restaurant, "#F4E9D8"), ("ANTIQUES", ShopType.Retail, "#E8C9C9"),
                ("FUDGE SHOP", ShopType.Bakery, "#F2E2A6"), ("OLD BOOKS", ShopType.Retail, "#CFE0E8"),
                ("GALLERY", ShopType.Retail, "#FFFFFF"),
            };
            float fz = OldGateZ + 3f;
            for (int i = 0; i < north.Length; i++)
                House(north[i].sign, north[i].type, north[i].render, OldX0 + 6f + i * 7f, fz + 3.25f, 180f, 7f, 6.5f);
            // South side of High Street (fronts face north), either side of Church Lane
            float sz = OldGateZ - 3f;
            House("CHEESE SHOP", ShopType.Bakery, "#F2E2A6", -100.875f, sz - 3f, 0f, 7.25f, 6f);
            House("TOY SHOP", ShopType.Retail, "#D7E8D0", -93.625f, sz - 3f, 0f, 7.25f, 6f);
            House("CANDLE MAKER", ShopType.Retail, "#E8C9C9", -80.375f, sz - 3f, 0f, 7.25f, 6f);
            House("THE OLD INN", ShopType.Pub, "#F4E9D8", -73.125f, sz - 3f, 0f, 7.25f, 6f);
            // Market Place: west side faces east, east side faces west
            float mz = (MarketPlaceZ0 + MarketPlaceZ1) / 2f, half = (MarketPlaceZ1 - MarketPlaceZ0) / 4f;
            House("BUTCHER", ShopType.Retail, "#FFFFFF", MarketPlaceX0 - 3.75f, mz + half, 90f, 8.5f, 7.5f);
            House("FLORIST", ShopType.Retail, "#D7E8D0", MarketPlaceX0 - 3.75f, mz - half, 90f, 8.5f, 7.5f);
            House("BAKEHOUSE", ShopType.Bakery, "#F2E2A6", MarketPlaceX1 + 3.75f, mz + half, -90f, 8.5f, 7.5f);
            House("APOTHECARY", ShopType.Pharmacy, "#CFE0E8", MarketPlaceX1 + 3.75f, mz - half, -90f, 8.5f, 7.5f);
            // The guildhall closes the south side of the Market Place
            Guildhall = Place("Guildhall", Use.Leisure, (MarketPlaceX0 + MarketPlaceX1) / 2f, MarketPlaceZ0 - 4.5f, 0f, 16f, 9f, 9f);
        }

        /// <summary>The old town's stone wall as thin rectangles (x0, x1, z0, z1), leaving the gate on High Street open.</summary>
        public static IEnumerable<(float x0, float x1, float z0, float z1)> OldWalls()
        {
            const float t = 0.8f;
            yield return (OldX0, OldX1, OldZ1 - t, OldZ1);                         // north
            yield return (OldX0, OldX1, OldZ0, OldZ0 + t);                         // south
            yield return (OldX0, OldX0 + t, OldZ0, OldZ1);                         // west
            yield return (OldX1 - t, OldX1, OldZ0, OldGateZ - 3f);                 // east, south of the gate
            yield return (OldX1 - t, OldX1, OldGateZ + 3f, OldZ1);                 // east, north of the gate
        }

        static void House(string sign, ShopType type, string render, float x, float z, float yaw, float w, float d)
        {
            var use = type == ShopType.Restaurant || type == ShopType.Bakery || type == ShopType.Pub ? Use.Food : Use.Shop;
            OldTown.Add(new OldHouse { At = Place(sign, use, x, z, yaw, w, d, 7f), Type = type, Sign = sign, Render = render });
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
            RoadZ("Main Road", MainX, MainW, RoadMin, BigZ - RingReach(MainW / 2f));
            RoadX("Roundabout West Arm", RoundZ, ArmW, MainE, RoundX - 7f);
            RoadZ("Roundabout North Arm", RoundX, ArmW, RoundZ + 7f, NorthArmEndZ);
            RoadZ("Roundabout South Arm", RoundX, ArmW, SouthArmEndZ, RoundZ - 7f);
            RoadX("Roundabout East Arm", RoundZ, ArmW, RoundX + 7f, SpurE);
            RoadZ("Car Park Spur", SpurX, ArmW, EwN, OlS);
            RoadX("Hill Road", HillRoadZ, ArmW, WestEdge, MainW0);
            RoadZ("West Street", WestStreetX, ArmW, HrN, WestWayLinkZ + ArmW / 2f);
            RoadX("North Road", NorthRoadZ, ArmW, WsE, MainW0);
            RoadX("North Road", NorthRoadZ, ArmW, MainE, RoadMax);
            RoadX("Office Lane", OfficeLaneZ, ArmW, SpurW, RoadMax);
            RoadX("Market Lane", MarketLaneZ, ArmW, NsE, MsE);
            RoadZ("Market Street", MarketStX, ArmW, SrN, MlS);
            RoadX("South Road", SouthRoadZ, ArmW, MainE, MsE);

            // Round the six-way roundabout: West Way loops from West Street up the west side to High Road; East Road
            // runs north from North Road; Grove Lane comes up from North Road and turns into the ring
            RoadX("West Way", WestWayLinkZ, ArmW, WwE, WsW);
            RoadZ("West Way", WestWayX, ArmW, WestWayLinkZ - ArmW / 2f, HiN);
            RoadX("High Road", HighRoadZ, ArmW, WwE, RingNwArmX - ArmW / 2f);
            RoadX("High Road", HighRoadZ, ArmW, RingNeArmX + ArmW / 2f, ErW);
            RoadZ("East Road", EastRoadX, ArmW, NrN, HiN);
            RoadZ("East Road", EastRoadX, ArmW, OlN, BridgeZ0);                  // from Office Lane to the bridge
            RoadZ("Bridge Road", EastRoadX, ArmW, BridgeZ0, NrS);
            RoadZ("Grove Lane", GroveLaneX, ArmW, NrN, RingSouthEastArmZ - ArmW / 2f);
            float far = ArmW / 2f;
            RoadX("Ring South-East Arm", RingSouthEastArmZ, ArmW, BigX + RingReach(BigZ - RingSouthEastArmZ + far), GroveLaneX + far);
            RoadX("Ring West Arm", RingWestArmZ, ArmW, WwE, BigX - RingReach(BigZ - RingWestArmZ + far));
            RoadX("Ring East Arm", RingEastArmZ, ArmW, BigX + RingReach(RingEastArmZ - BigZ + far), ErW);
            RoadZ("Ring North-West Arm", RingNwArmX, ArmW, BigZ + RingReach(BigX - RingNwArmX + far), NorthRoadsEnd);
            RoadZ("Ring North-East Arm", RingNeArmX, ArmW, BigZ + RingReach(RingNeArmX - BigX + far), NorthRoadsEnd);
            // Ridge Lane joins the tops of the two north arms, so they no longer run off the map
            RoadX("Ridge Lane", RidgeLaneZ, ArmW, RingNwArmX + ArmW / 2f, RingNeArmX - ArmW / 2f);
        }

        static void Pavements()
        {
            // Main road (west side split by Hill Road and North Road, east side by the roundabout's west arm,
            // North Road and South Road)
            WalkZ(MainW0 - Walk, MainW0, RoadMin, HrS);
            WalkZ(MainW0 - Walk, MainW0, HrN, NrS - Walk);
            WalkZ(MainW0 - Walk, MainW0, NrN + Walk, 90f);
            WalkZ(MainE, MainE + Walk, RoadMin, SrS - Walk);
            WalkZ(MainE, MainE + Walk, SrN, EwS);
            WalkZ(MainE, MainE + Walk, EwN, NrS - Walk);
            WalkZ(MainE, MainE + Walk, NrN + Walk, 90f);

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
            WalkZ(WsW - Walk, WsW, HrN + Walk, WestWayLinkZ - ArmW / 2f - Walk);
            WalkZ(WsE, WsE + Walk, HrN + Walk, NrS - Walk, (-20f, -16f), (28f, 32f));
            WalkZ(WsE, WsE + Walk, NrN + Walk, WestWayLinkZ + ArmW / 2f);

            // North Road and Office Lane
            Walkway(WsE, MainW0, NrS - Walk, NrS);
            Walkway(WsE, MainW0, NrN, NrN + Walk);
            Walkway(MainE, BridgeX0, NrS - Walk, NrS);
            Walkway(BridgeX1, EastEdge, NrS - Walk, NrS);
            Walkway(MainE, GroveLaneX - ArmW / 2f, NrN, NrN + Walk);                // broken by Grove Lane and East Road
            Walkway(GroveLaneX + ArmW / 2f, ErW, NrN, NrN + Walk);
            Walkway(ErE, EastEdge, NrN, NrN + Walk);
            Walkway(SpurE, EastEdge, OlS - Walk, OlS);
            Walkway(SpurE, EastEdge, OlN, OlN + Walk);
            // East Road from Office Lane over the bridge
            Walkway(BridgeX0, SpurW, OlN + Walk, BridgeZ0);
            Walkway(SpurE, BridgeX1, OlN + Walk, BridgeZ0);
            Add("Bridge Footway", Ground.Pavement, BridgeX0, SpurW, BridgeZ0, NrS);
            Add("Bridge Footway", Ground.Pavement, SpurE, BridgeX1, BridgeZ0, NrS);

            // Market Lane, Market Street and South Road
            Walkway(MsE, MsE + Walk, MlS, MlN);                         // round the corner at the east end
            WalkZ(MsW - Walk, MsW, SrN + 2.5f, MlS);
            WalkZ(MsE, MsE + Walk, SrN, MlS);
            Walkway(MainE + Walk, MsW, SrN, SrN + 2.5f);               // also runs along the backs of the shops
            Walkway(MainE, MsE + Walk, SrS - Walk, SrS);

            RingPavements();
        }

        /// <summary>Pavements along the roads round the six-way roundabout (they stop short of its disc).</summary>
        static void RingPavements()
        {
            float lz0 = WestWayLinkZ - ArmW / 2f, lz1 = WestWayLinkZ + ArmW / 2f;
            float wz0 = RingWestArmZ - ArmW / 2f, wz1 = RingWestArmZ + ArmW / 2f;
            float ez0 = RingEastArmZ - ArmW / 2f, ez1 = RingEastArmZ + ArmW / 2f;
            float sz0 = RingSouthEastArmZ - ArmW / 2f, sz1 = RingSouthEastArmZ + ArmW / 2f;
            float nwW = RingNwArmX - ArmW / 2f, nwE = RingNwArmX + ArmW / 2f, neW = RingNeArmX - ArmW / 2f, neE = RingNeArmX + ArmW / 2f;
            float gW = GroveLaneX - ArmW / 2f, gE = GroveLaneX + ArmW / 2f;
            const float top = NorthRoadsEnd, rS = RidgeLaneZ - ArmW / 2f;

            // West Way: the link from West Street, then up the west side to High Road
            Walkway(WwW - Walk, WsW, lz0 - Walk, lz0);
            Walkway(WwE, WsE + Walk, lz1, lz1 + Walk);
            Walkway(WwW - Walk, WwW, lz0, HiN);
            Walkway(WwE, WwE + Walk, lz1 + Walk, wz0 - Walk);
            Walkway(WwE, WwE + Walk, wz1 + Walk, HiS - Walk);
            // Ring west arm
            Walkway(WwE, -91f, wz0 - Walk, wz0);
            Walkway(WwE, -93f, wz1, wz1 + Walk);
            // High Road, west part, and the north-west arm
            Walkway(WwE, nwW - Walk, HiS - Walk, HiS);
            Walkway(WwW - Walk, nwW - Walk, HiN, HiN + Walk);
            Walkway(nwW - Walk, nwW, 153f, HiS);
            Walkway(nwW - Walk, nwW, HiN, top);
            Walkway(nwE, nwE + Walk, 158f, rS - Walk);
            // North-east arm, High Road east part, East Road
            Walkway(neW - Walk, neW, 158f, rS - Walk);
            // Ridge Lane
            Walkway(nwE, neW, rS - Walk, rS);
            Walkway(nwW - Walk, neE + Walk, top, top + Walk);
            Walkway(neE, neE + Walk, 153f, HiS);
            Walkway(neE, neE + Walk, HiN, top);
            Walkway(neE + Walk, ErW, HiS - Walk, HiS);
            Walkway(neE + Walk, ErE + Walk, HiN, HiN + Walk);
            Walkway(ErW - Walk, ErW, NrN + Walk, ez0 - Walk);
            Walkway(ErW - Walk, ErW, ez1 + Walk, HiS - Walk);
            Walkway(ErE, ErE + Walk, NrN + Walk, HiN);
            // Ring east arm
            Walkway(-25.5f, ErW - Walk, ez0 - Walk, ez0);
            Walkway(-29.5f, ErW - Walk, ez1, ez1 + Walk);
            // Grove Lane and the ring's south-east arm
            Walkway(gW - Walk, gW, NrN + Walk, sz0 - Walk);
            Walkway(gE, gE + Walk, NrN + Walk, sz1);
            Walkway(-37.5f, gW, sz0 - Walk, sz0);
            Walkway(-30f, gE + Walk, sz1, sz1 + Walk);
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
            Add("River", Ground.Water, RiverX0, BridgeX0, RiverZ0, RiverZ1, true);
            Add("River", Ground.Water, BridgeX1, EastEdge, RiverZ0, RiverZ1, true);
            Add("Riverside Walk", Ground.Paving, MallX0, BridgeX0, GardenZ1, RiverZ0);
            Add("Riverside Walk", Ground.Paving, BridgeX1, EastEdge, GardenZ1, RiverZ0);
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

            // Hamilton House: an office tower on a two-storey podium, with its car park behind
            Tower = Place("Hamilton House", Use.Office, front - 10f, -17f, 90f, 38f, 20f, 48f);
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

            // Grahams, across Market Street from the backs of those shops, in blue, white and orange
            AddShop("GRAHAMS", ShopType.Bakery, "#1552A6", "#FFFFFF", MsE + Walk + 6f, -100f, -90f, 14f, 12f, 5f);
            Shops[Shops.Count - 1].Wall = "#FFFFFF";
            Shops[Shops.Count - 1].Accent = "#F57C00";

            // South side of the square, facing north
            AddShop("BAKERY", ShopType.Bakery, "#F5DEB3", "#5D4037", -47.25f, -128f, 0f, 12.5f, 12f);
            AddShop("PIZZA", ShopType.Takeaway, "#C62828", "#FFFFFF", -35f, -128f, 0f, 12f, 12f);
            AddShop("CURRY HOUSE", ShopType.Restaurant, "#6A1B9A", "#FFD54F", -23f, -128f, 0f, 12f, 12f);
            AddShop("NEWSAGENT", ShopType.Retail, "#1565C0", "#FFFFFF", -10.75f, -128f, 0f, 12.5f, 12f);
            AddShop("CHARITY SHOP", ShopType.Retail, "#2E7D32", "#FFFFFF", 1.75f, -128f, 0f, 12.5f, 12f);
        }
    }
}
