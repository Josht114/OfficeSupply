using System.Collections.Generic;
using UnityEngine;
using static OfficeSupply.Shapes;
using P = OfficeSupply.TownPlan;

namespace OfficeSupply
{
    /// <summary>
    /// Builds the town outside the office from <see cref="TownPlan"/>: the ground (roads, pavements, car parks,
    /// the square), the buildings placed on it, and the street furniture, trees and skyline.
    ///
    /// Ground levels: pavements/floors at y = 0, car parks at y = -0.06, roads at y = -0.12, grass at y = -0.15.
    /// </summary>
    public static class OutsideBuilder
    {
        public const float RoadY = -0.12f, LotY = -0.06f;

        static Material pavement, paving, asphalt, lot, paint, grass, squareStone, cobbles;
        static readonly List<Rect> occupied = new List<Rect>();

        public static void Build(Transform parent, System.Random rng)
        {
            occupied.Clear();
            var t = Group(parent, "Outside");
            grass = Palette.Get("Grass", new Color(0.3f, 0.48f, 0.2f), 0.08f);
            pavement = Palette.Get("Pavement", new Color(0.68f, 0.67f, 0.64f), 0.2f);
            paving = Palette.Get("PathPaving", new Color(0.72f, 0.58f, 0.46f), 0.2f);
            squareStone = Palette.Get("SquareStone", new Color(0.8f, 0.76f, 0.68f), 0.2f);
            cobbles = Palette.Get("Cobbles", new Color(0.5f, 0.46f, 0.41f), 0.25f);
            asphalt = Palette.Get("Asphalt", new Color(0.17f, 0.17f, 0.19f), 0.3f);
            lot = Palette.Get("LotAsphalt", new Color(0.24f, 0.24f, 0.26f), 0.25f);
            paint = Palette.Get("LinePaint", new Color(0.95f, 0.95f, 0.92f), 0.3f);

            Box(t, "Grass", new Vector3(-40f, -0.25f, 10f), new Vector3(500f, 0.2f, 500f), grass);
            Ground(Group(t, "Ground"));
            Roundabout(Group(t, "Roundabout"));
            Crossings(Group(t, "Crossings"));
            RiversideBuilder.Build(t, rng);
            OfficePlot(Group(t, "Office Plot"), rng);
            GymPlot(Group(t, "Gym Plot"), rng);
            DriveThrus(Group(t, "Drive Thrus"));
            WestSide(Group(t, "West Side"), rng);
            TownSquare(Group(t, "Town Square"), rng);
            StreetLights(Group(t, "Street Lights"));
            FenceBuilder.Build(Group(t, "Fence"), rng);
            Occupy(P.FenceX0 - 0.5f, P.FenceX1 + 0.5f, P.FenceZ1 - 0.5f, P.FenceZ1 + 0.5f);
            Occupy(P.FenceX0 - 0.5f, P.FenceX1 + 0.5f, P.FenceZ0 - 0.5f, P.FenceZ0 + 0.5f);
            Occupy(P.FenceX0 - 0.5f, P.FenceX0 + 0.5f, P.FenceZ0, P.FenceZ1);
            Occupy(P.FenceX1 - 0.5f, P.FenceX1 + 0.5f, P.FenceZ0, P.FenceZ1);
            foreach (var w in P.OldWalls())
                Occupy(w.x0 - 1f, w.x1 + 1f, w.z0 - 1f, w.z1 + 1f);

            // Buildings
            SupermarketBuilder.Build(parent, rng, P.Supermarket);
            ShoppingCentreBuilder.Build(parent, rng);
            foreach (var b in P.Buildings)
                if (b.Use == Use.Homes) FlatsBuilder.Build(parent, b, rng);
            OldTownBuilder.Build(parent, rng);
            PyramidBuilder.Build(parent, P.Pyramid, rng);
            FastFoodBuilder.Build(parent, Pos(P.Burger), P.Burger.Yaw);
            FastFoodBuilder.PoleSign(parent, new Vector3(-52.8f, 0f, -36f), 90f);
            CoffeeShopBuilder.Build(parent, Pos(P.Coffee), P.Coffee.Yaw);
            GymBuilder.Build(parent, P.Gym, rng);
            TowerBuilder.Build(parent, P.Tower, rng);
            RooftopCarParkBuilder.Build(parent, rng);
            var shops = Group(parent, "Shops");
            foreach (var shop in P.Shops)
                ShopUnitBuilder.Build(shops, shop, rng);
            foreach (var b in P.Buildings)
                Occupy(b.X0, b.X1, b.Z0, b.Z1);
            Occupy(P.RoofParkRampX0, P.RoofParkX1, P.RoofParkZ0, P.RoofParkZ1);

            BillboardBuilder.Build(parent);
            RideableBuilder.Scatter(t);

            // A few cars on the roads
            Props.Car(t, new Vector3(P.MainX - 2.2f, RoadY, -30f), 180f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(P.MainX + 2.2f, RoadY, 22f), 0f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(P.MainX + 2.2f, RoadY, -75f), 0f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(P.MainX - 2.2f, RoadY, -128f), 180f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(8f, RoadY, P.RoundZ - 1.75f), 90f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(P.RoundX - 1.75f, RoadY, 16f), 180f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(-82f, RoadY, P.HillRoadZ + 1.75f), -90f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(P.WestStreetX + 1.75f, RoadY, 10f), 0f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(-30f, RoadY, P.NorthRoadZ - 1.75f), 90f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(P.MarketStX - 1.75f, RoadY, -110f), 180f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(-25f, RoadY, P.SouthRoadZ + 1.75f), -90f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(P.WestWayX - 1.75f, RoadY, 150f), 0f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(-110f, RoadY, P.RingWestArmZ + 1.75f), 90f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(10f, RoadY, P.RingEastArmZ - 1.75f), -90f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(P.EastRoadX + 1.75f, RoadY, 100f), 180f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(0f, RoadY, P.HighRoadZ - 1.75f), -90f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(P.RingNwArmX - 1.75f, RoadY, 175f), 0f, Props.RandomCarColor(rng));

            ScatterTrees(t, rng);
            Skyline(t, rng);
        }

        static Vector3 Pos(Placement p) => new Vector3(p.X, 0f, p.Z);

        // ------------------------------------------------------------------ ground
        static void Occupy(float x0, float x1, float z0, float z1) => occupied.Add(Rect.MinMaxRect(x0, z0, x1, z1));

        static void Ground(Transform t)
        {
            foreach (var a in P.Areas)
            {
                if (a.Kind == global::OfficeSupply.Ground.Water || a.Kind == global::OfficeSupply.Ground.Park || a.Name.StartsWith("Bridge"))
                {
                    Occupy(a.X0, a.X1, a.Z0, a.Z1);                  // drawn by RiversideBuilder
                    continue;
                }
                Material mat; float top;
                switch (a.Kind)
                {
                    case global::OfficeSupply.Ground.Road: mat = asphalt; top = RoadY; break;
                    case global::OfficeSupply.Ground.CarPark: mat = lot; top = LotY; break;
                    case global::OfficeSupply.Ground.Paving: mat = paving; top = 0f; break;
                    case global::OfficeSupply.Ground.Square: mat = squareStone; top = 0f; break;
                    case global::OfficeSupply.Ground.Cobbles: mat = cobbles; top = 0f; break;
                    default: mat = pavement; top = 0f; break;
                }
                float thick = a.Kind == global::OfficeSupply.Ground.Road ? 0.1f : 0.15f;
                Box(t, a.Name, new Vector3((a.X0 + a.X1) / 2f, top - thick / 2f, (a.Z0 + a.Z1) / 2f), new Vector3(a.X1 - a.X0, thick, a.Z1 - a.Z0), mat);
                Occupy(a.X0, a.X1, a.Z0, a.Z1);
                if (a.Kind == global::OfficeSupply.Ground.Road) CentreDashes(t, a);
            }
        }

        static bool NearRoundabout(float x, float z)
        {
            foreach (var r in P.Rings)
                if (new Vector2(x - r.x, z - r.z).magnitude < r.r + 1.5f) return true;
            return false;
        }

        /// <summary>Dashed centre line, left out at junctions, crossings and the roundabout.</summary>
        static void CentreDashes(Transform t, Area road)
        {
            float cx = (road.X0 + road.X1) / 2f, cz = (road.Z0 + road.Z1) / 2f;
            float from = road.RunsAlongX ? road.X0 : road.Z0, to = road.RunsAlongX ? road.X1 : road.Z1;
            for (float v = from + 2f; v < to - 2f; v += 6f)
            {
                float x = road.RunsAlongX ? v : cx, z = road.RunsAlongX ? cz : v;
                if (NearRoundabout(x, z)) continue;
                bool skip = false;
                foreach (var other in P.Areas)
                    if (other != road && other.Kind == global::OfficeSupply.Ground.Road && other.Contains(x, z, 2f)) { skip = true; break; }
                foreach (var c in P.Crossings)
                    if (Mathf.Abs(c.x - x) < 5f && Mathf.Abs(c.z - z) < 3.5f) skip = true;
                if (skip) continue;
                var size = road.RunsAlongX ? new Vector3(3f, 0.01f, 0.15f) : new Vector3(0.15f, 0.01f, 3f);
                Box(t, "CentreDash", new Vector3(x, RoadY + 0.005f, z), size, paint, false);
            }
        }

        static void Roundabout(Transform t)
        {
            // The disc sits a hair above the arms so their ends don't flicker through it
            var kerb = Palette.Get("Kerb", new Color(0.75f, 0.74f, 0.72f), 0.2f);
            var treeRng = new System.Random(7);
            foreach (var ring in P.Rings)
            {
                var c = new Vector3(ring.x, 0f, ring.z);
                Cyl(t, "Roundabout", c + new Vector3(0f, RoadY - 0.046f, 0f), ring.r * 2f, 0.1f, asphalt);
                Occupy(ring.x - ring.r, ring.x + ring.r, ring.z - ring.r, ring.z + ring.r);
                Cyl(t, "IslandKerb", c, ring.island * 2f + 0.4f, 0.25f, kerb);
                Cyl(t, "Island", c + new Vector3(0f, 0.005f, 0f), ring.island * 2f, 0.26f, grass, false);

                // Lane dashes half way across the carriageway, roughly 1.4 m dashes with gaps
                float rr = (ring.r + ring.island) / 2f + 0.3f;
                int dashes = Mathf.Max(12, Mathf.RoundToInt(2f * Mathf.PI * rr / 3.2f / 2f) * 2);
                for (int k = 0; k < dashes; k += 2)
                {
                    float a = k * Mathf.PI * 2f / dashes;
                    Box(t, "RingDash", c + new Vector3(Mathf.Cos(a) * rr, RoadY + 0.009f, Mathf.Sin(a) * rr),
                        new Vector3(0.15f, 0.01f, 1.4f), paint, false, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
                }

                if (ring.island < 10f)
                    Props.Tree(t, c + new Vector3(0f, 0.13f, 0f), 1.1f, treeRng);
                else
                {
                    // A little wood on the big island, with a clearing in the middle
                    for (int i = 0; i < 40; i++)
                    {
                        float a = (float)treeRng.NextDouble() * Mathf.PI * 2f;
                        float d = 6f + (float)treeRng.NextDouble() * (ring.island - 9f);
                        Props.Tree(t, c + new Vector3(Mathf.Cos(a) * d, 0.13f, Mathf.Sin(a) * d), 0.9f + (float)treeRng.NextDouble() * 0.6f, treeRng);
                    }
                    var stone = Palette.Get("Coping", new Color(0.66f, 0.64f, 0.6f), 0.15f);
                    Cyl(t, "Plinth", c + new Vector3(0f, 0.6f, 0f), 3f, 1f, stone);
                    Cyl(t, "Obelisk", c + new Vector3(0f, 3.6f, 0f), 0.9f, 5f, stone);
                }
            }
        }

        static void Crossings(Transform t)
        {
            foreach (var c in P.Crossings)
            {
                float width = P.ArmW;
                foreach (var a in P.Areas)
                    if (a.Kind == global::OfficeSupply.Ground.Road && a.Contains(c.x, c.z))
                        width = c.crossAlongX ? a.X1 - a.X0 : a.Z1 - a.Z0;
                float half = width / 2f;
                for (float o = -half + 0.5f; o < half - 0.2f; o += 1f)
                {
                    if (c.crossAlongX)
                        Box(t, "Zebra", new Vector3(c.x + o, RoadY + 0.006f, c.z), new Vector3(0.5f, 0.01f, 3f), paint, false);
                    else
                        Box(t, "Zebra", new Vector3(c.x, RoadY + 0.006f, c.z + o), new Vector3(3f, 0.01f, 0.5f), paint, false);
                }
                if (c.crossAlongX)
                {
                    CrossingBeacon(t, new Vector3(c.x - half - 1f, 0f, c.z - 2f));
                    CrossingBeacon(t, new Vector3(c.x + half + 1f, 0f, c.z + 2f));
                }
                else
                {
                    CrossingBeacon(t, new Vector3(c.x - 2f, 0f, c.z + half + 1.5f));
                    CrossingBeacon(t, new Vector3(c.x + 2f, 0f, c.z - half - 1.5f));
                }
            }
        }

        // ------------------------------------------------------------------ plots (details on top of the ground)
        static void OfficePlot(Transform t, System.Random rng)
        {
            foreach (float x in new[] { -9.5f, -7f, 4f, 6.5f })
                Props.Bench(t, new Vector3(x, 0f, -12.6f), 180f);
            Props.Bin(t, new Vector3(-5.6f, 0f, -12.9f), new Color(0.15f, 0.3f, 0.2f));
            Props.Bin(t, new Vector3(8.4f, 0f, -12.9f), new Color(0.15f, 0.3f, 0.2f));
            var concrete = Palette.Get("Concrete", new Color(0.62f, 0.62f, 0.6f), 0.12f);
            foreach (float x in new[] { -11.2f, 11.2f })
            {
                Box(t, "Planter", new Vector3(x, 0.25f, -11.4f), new Vector3(1.4f, 0.5f, 1.4f), concrete);
                Props.Tree(t, new Vector3(x, 0.5f, -11.4f), 0.75f, rng);
            }
            BusStop(t, new Vector3(5f, 0f, -15.3f), 180f);

            Props.ParkingRow(t, -11.5f, 10, 13.5f, 5f, LotY, 180f, 0.7f, rng);
            Props.ParkingRow(t, -11.5f, 10, 23.5f, 5f, LotY, 0f, 0.6f, rng);
            Props.ParkingRow(t, 15f, 7, -11f, 5f, LotY, 180f, 0.6f, rng);
            Props.ParkingRow(t, 15f, 7, 0f, 5f, LotY, 0f, 0.6f, rng);
            Props.ParkingRow(t, 15f, 7, 7f, 5f, LotY, 180f, 0.6f, rng);
            Props.ParkingRow(t, 15f, 7, 18f, 5f, LotY, 0f, 0.5f, rng);
            var kerb = Palette.Get("Kerb", new Color(0.75f, 0.74f, 0.72f), 0.2f);
            Box(t, "IslandKerb", new Vector3(24.5f, 0.03f, 3.5f), new Vector3(19.4f, 0.18f, 2f), kerb);
            Box(t, "Island", new Vector3(24.5f, 0.06f, 3.5f), new Vector3(19f, 0.18f, 1.6f), grass, false);
            for (float x = 16.5f; x <= 33f; x += 4f)
                Props.Tree(t, new Vector3(x, 0.15f, 3.5f), 0.8f, rng);
        }

        static void GymPlot(Transform t, System.Random rng)
        {
            // Small car park beside the gym: parallel bays along the kerb
            for (float z = -61.5f; z + 5.5f <= -52f; z += 5.5f)
            {
                Box(t, "BayLine", new Vector3(-10.25f, LotY + 0.006f, z), new Vector3(2.4f, 0.01f, 0.08f), paint, false);
                if (rng.NextDouble() < 0.7) Props.Car(t, new Vector3(-10.25f, LotY, z + 2.75f), 0f, Props.RandomCarColor(rng));
            }
            for (float z = -48f; z <= -30f; z += 6f)
                Props.Tree(t, new Vector3(-10.3f, -0.15f, z), 0.8f, rng);
        }

        static void DriveThrus(Transform t)
        {
            for (int k = 0; k < 6; k++)
                Box(t, "Zebra", new Vector3(-34f, LotY + 0.006f, -27.75f + k * 0.6f), new Vector3(2.4f, 0.01f, 0.3f), paint, false);
            Label(t, "LaneText", "DRIVE THRU", new Vector3(-25.75f, LotY + 0.01f, -36f), 0f, 0.05f, paint.color).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int k = 0; k < 6; k++)
                Box(t, "Zebra", new Vector3(-42.25f + k * 0.6f, LotY + 0.006f, -62.8f), new Vector3(0.3f, 0.01f, 2.2f), paint, false);
        }

        /// <summary>Tower car park, the service yard behind the shops, and planting along West Street.</summary>
        static void WestSide(Transform t, System.Random rng)
        {
            const float lotX = -91.25f; // bays across the tower car park, cars nose-in towards the tower
            foreach (var (z0, z1) in new[] { (-35.5f, -21f), (-15f, 1.5f) })
                for (float z = z0; z + 2.5f <= z1; z += 2.5f)
                {
                    Box(t, "BayLine", new Vector3(lotX, LotY + 0.006f, z), new Vector3(5f, 0.01f, 0.08f), paint, false);
                    if (rng.NextDouble() < 0.6)
                        Props.Car(t, new Vector3(lotX, LotY, z + 1.25f), 90f, Props.RandomCarColor(rng));
                }

            // Service yard: bins, a skip and a parked van-sized car
            var skip = Palette.Get("Skip", new Color(0.85f, 0.55f, 0.1f), 0.3f);
            Box(t, "Skip", new Vector3(-90f, 0.7f, 20f), new Vector3(2f, 1.4f, 3.8f), skip);
            for (int i = 0; i < 4; i++)
                Box(t, "Wheelie bin", new Vector3(-81.2f, 0.55f, 8f + i * 12.5f), new Vector3(0.8f, 1.1f, 0.8f),
                    Palette.Get("BinBlack", new Color(0.12f, 0.12f, 0.13f), 0.3f));
            Props.Car(t, new Vector3(-87f, LotY, 44f), 180f, Props.RandomCarColor(rng));

            for (float z = -30f; z <= 60f; z += 9f)
                Props.Tree(t, new Vector3(P.WsW - P.Walk - 2f, -0.15f, z), 0.9f, rng);
        }

        /// <summary>The town square: patterned paving, a sculpture, trees, benches and a phone box.</summary>
        static void TownSquare(Transform t, System.Random rng)
        {
            var brick = Palette.Get("BrickPaving", new Color(0.62f, 0.3f, 0.22f), 0.25f);
            const float gx0 = -42f, gx1 = -9f, gz0 = -118f, gz1 = -92f, line = 0.35f;
            for (int i = 0; i <= 3; i++)
            {
                float x = Mathf.Lerp(gx0, gx1, i / 3f);
                Box(t, "PavingLine", new Vector3(x, 0.004f, (gz0 + gz1) / 2f), new Vector3(line, 0.008f, gz1 - gz0), brick, false);
            }
            for (int i = 0; i <= 4; i++)
            {
                float z = Mathf.Lerp(gz0, gz1, i / 4f);
                Box(t, "PavingLine", new Vector3((gx0 + gx1) / 2f, 0.004f, z), new Vector3(gx1 - gx0 + line, 0.008f, line), brick, false);
            }
            Box(t, "PavingBorder", new Vector3((gx0 + gx1) / 2f, 0.003f, gz1 + 1.2f), new Vector3(gx1 - gx0 + 3f, 0.006f, line), brick, false);
            Box(t, "PavingBorder", new Vector3((gx0 + gx1) / 2f, 0.003f, gz0 - 1.2f), new Vector3(gx1 - gx0 + 3f, 0.006f, line), brick, false);

            // Round feature with a sculpture
            var dark = Palette.Get("DarkPaving", new Color(0.45f, 0.43f, 0.4f), 0.25f);
            var bronze = Palette.Get("Bronze", new Color(0.45f, 0.32f, 0.18f), 0.7f, 0.8f);
            var stone = Palette.Get("Stone", new Color(0.7f, 0.68f, 0.63f), 0.2f);
            var c = new Vector3(-47.5f, 0f, -105f);
            Cyl(t, "FeatureRing", c + new Vector3(0f, 0.004f, 0f), 8f, 0.008f, dark, false);
            Cyl(t, "FeatureInner", c + new Vector3(0f, 0.006f, 0f), 6.6f, 0.008f, squareStone, false);
            Cyl(t, "Plinth", c + new Vector3(0f, 0.5f, 0f), 1.6f, 1f, stone);
            Box(t, "Sculpture", c + new Vector3(0f, 1.9f, 0f), new Vector3(0.5f, 1.8f, 0.5f), bronze, true, Quaternion.Euler(0f, 30f, 12f));
            Ball(t, "SculptureTop", c + new Vector3(0.25f, 3f, 0f), Vector3.one * 0.7f, bronze, false);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 45f, r = 4.6f;
                Props.Bench(t, c + new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * r, 0f, Mathf.Cos(a * Mathf.Deg2Rad) * r), a + 180f);
            }

            // Trees in grates at the top corners, benches and bins along the shop fronts
            var grate = Palette.Get("Iron", new Color(0.15f, 0.15f, 0.16f), 0.5f, 0.6f);
            foreach (var p in new[] { new Vector3(-50.5f, 0f, -91.5f), new Vector3(-7.5f, 0f, -91.5f) })
            {
                Box(t, "TreeGrate", p + new Vector3(0f, 0.005f, 0f), new Vector3(1.6f, 0.01f, 1.6f), grate, false);
                Props.Tree(t, p, 1.25f, rng);
            }
            foreach (float x in new[] { -30f, -16f })
            {
                Props.Bench(t, new Vector3(x, 0f, -91f), 0f);
                Props.Bench(t, new Vector3(x, 0f, -119f), 180f);
            }
            Props.Bin(t, new Vector3(-23f, 0f, -91f), new Color(0.15f, 0.3f, 0.2f));
            Props.Bin(t, new Vector3(-23f, 0f, -119.3f), new Color(0.15f, 0.3f, 0.2f));
            foreach (var p in new[] { new Vector3(-36f, 0f, -105f), new Vector3(-6f, 0f, -105f) })
                Props.StreetLight(t, p, -90f);

            // Red phone box in the south-west corner, facing the square
            var red = Palette.Get("PhoneRed", new Color(0.75f, 0.06f, 0.05f), 0.5f);
            var box = Group(t, "PhoneBox", new Vector3(-52.2f, 0f, -119.5f), 90f);
            Box(box, "Base", new Vector3(0f, 0.05f, 0f), new Vector3(1.05f, 0.1f, 1.05f), red);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Box(box, "Post", new Vector3(sx * 0.45f, 1.25f, sz * 0.45f), new Vector3(0.12f, 2.4f, 0.12f), red);
            var pane = Palette.Transparent("PhoneGlass", new Color(0.8f, 0.9f, 0.9f, 0.3f));
            Box(box, "Glass", new Vector3(0f, 1.3f, 0f), new Vector3(0.9f, 1.8f, 0.9f), pane, false);
            Box(box, "Roof", new Vector3(0f, 2.55f, 0f), new Vector3(1.05f, 0.3f, 1.05f), red);
            Ball(box, "Dome", new Vector3(0f, 2.7f, 0f), new Vector3(0.9f, 0.3f, 0.9f), red, false);
            Box(box, "SignBand", new Vector3(0f, 2.35f, 0.53f), new Vector3(0.7f, 0.14f, 0.02f), Palette.Emissive("PhoneSign", new Color(0.95f, 0.95f, 0.9f), 0.8f), false);
            Label(box, "SignText", "TELEPHONE", new Vector3(0f, 2.35f, 0.55f), 180f, 0.012f, Color.black);

            // Bollards along the main road edge of the square
            var bollard = Palette.Get("Bollard", new Color(0.12f, 0.12f, 0.13f), 0.4f);
            for (float z = -120f; z <= -90f; z += 3f)
                Cyl(t, "Bollard", new Vector3(P.SquareX0 + 0.4f, 0.45f, z), 0.18f, 0.9f, bollard);
        }

        // ------------------------------------------------------------------ street furniture
        static void StreetLights(Transform t)
        {
            // Lamps stand on the pavement with the arm reaching over the road (arm along local +Z).
            foreach (float z in new[] { -128f, -95f, -40f, -5f, 30f, 50f })
                Props.StreetLight(t, new Vector3(P.MainE + 0.5f, 0f, z), -90f);
            foreach (float z in new[] { -140f, -110f, -70f, -20f, 12f, 45f })
                Props.StreetLight(t, new Vector3(P.MainW0 - 0.5f, 0f, z), 90f);
            foreach (float x in new[] { -45f, -34f })
                Props.StreetLight(t, new Vector3(x, 0f, P.EwN + 0.5f), 180f);
            foreach (float x in new[] { 1f, 22f })
                Props.StreetLight(t, new Vector3(x, 0f, P.EwN + 1.5f), 180f);
            foreach (float x in new[] { 8f, 30f })
                Props.StreetLight(t, new Vector3(x, 0f, P.EwS - 0.5f), 0f);
            Props.StreetLight(t, new Vector3(P.NsW - 0.5f, 0f, 12f), 90f);
            Props.StreetLight(t, new Vector3(P.NsE + 0.5f, 0f, 22f), -90f);
            foreach (float z in new[] { -37f, -48f })
                Props.StreetLight(t, new Vector3(P.NsW - 0.5f, 0f, z), 90f);
            Props.StreetLight(t, new Vector3(P.NsE + 0.5f, 0f, -45f), -90f);
            foreach (float z in new[] { 5f, 20f })
                Props.StreetLight(t, new Vector3(P.SpurW - 0.5f, 0f, z), 90f);
            foreach (float z in new[] { -5f, 45f })
                Props.StreetLight(t, new Vector3(P.WsE + 0.5f, 0f, z), -90f);
            foreach (float x in new[] { -80f })
                Props.StreetLight(t, new Vector3(x, 0f, P.HrN + 0.5f), 180f);
            foreach (float x in new[] { -85f, -40f })
                Props.StreetLight(t, new Vector3(x, 0f, P.NrN + 0.5f), 180f);       // North Road
            foreach (float x in new[] { -20f, 15f, 40f })
                Props.StreetLight(t, new Vector3(x, 0f, P.NrN + 0.5f), 180f);       // North Road, along the river
            Props.StreetLight(t, new Vector3(4f, 0f, P.MlN + 0.5f), 180f);          // Market Lane
            foreach (float z in new[] { -85f, -115f })
                Props.StreetLight(t, new Vector3(P.MsE + 0.5f, 0f, z), -90f);       // Market Street
            foreach (float x in new[] { -40f, -5f })
                Props.StreetLight(t, new Vector3(x, 0f, P.SrS - 0.5f), 0f);         // South Road

            // Round the six-way roundabout
            foreach (float z in new[] { 95f, 130f, 165f })
                Props.StreetLight(t, new Vector3(P.WwE + 0.5f, 0f, z), -90f);       // West Way
            foreach (float x in new[] { -110f, 0f, 25f })
                Props.StreetLight(t, new Vector3(x, 0f, P.HiS - 0.5f), 0f);         // High Road
            foreach (float z in new[] { 85f, 160f })
                Props.StreetLight(t, new Vector3(P.ErE + 0.5f, 0f, z), -90f);       // East Road
            Props.StreetLight(t, new Vector3(P.GroveLaneX + 4f, 0f, 85f), -90f);    // Grove Lane
            foreach (float z in new[] { 75f, 88f })
                Props.StreetLight(t, new Vector3(P.MainE + 0.5f, 0f, z), -90f);     // Main Road up to the ring
            foreach (float x in new[] { -110f, -98f })
                Props.StreetLight(t, new Vector3(x, 0f, P.RingWestArmZ + 4f), 180f);
            foreach (float x in new[] { -15f, 20f })
                Props.StreetLight(t, new Vector3(x, 0f, P.RingEastArmZ - 4f), 0f);
            foreach (float z in new[] { 170f })
            {
                Props.StreetLight(t, new Vector3(P.RingNwArmX + 4f, 0f, z), -90f);
                Props.StreetLight(t, new Vector3(P.RingNeArmX - 4f, 0f, z), 90f);
            }
        }

        static void CrossingBeacon(Transform parent, Vector3 pos)
        {
            var g = Group(parent, "CrossingBeacon", pos);
            Cyl(g, "Pole", new Vector3(0f, 1.3f, 0f), 0.1f, 2.6f, Palette.Get("PoleStripe", new Color(0.9f, 0.9f, 0.9f), 0.4f));
            Ball(g, "Globe", new Vector3(0f, 2.75f, 0f), Vector3.one * 0.32f, Palette.Emissive("Beacon", new Color(1f, 0.6f, 0.05f), 1.8f), false);
        }

        /// <summary>Bus shelter; the open front faces local +Z.</summary>
        static void BusStop(Transform parent, Vector3 pos, float yaw)
        {
            var frame = Palette.Get("PoleGrey", new Color(0.35f, 0.37f, 0.4f), 0.5f, 0.6f);
            var glass = Palette.Transparent("Glass", new Color(0.75f, 0.88f, 0.95f, 0.18f));
            var g = Group(parent, "BusStop", pos, yaw);
            var back = Box(g, "BackPanel", new Vector3(0f, 1.25f, -1.2f), new Vector3(4f, 2.3f, 0.05f), glass);
            back.layer = 2;
            Box(g, "Roof", new Vector3(0f, 2.5f, -0.65f), new Vector3(4.2f, 0.1f, 1.3f), frame, false);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(g, "Post", new Vector3(2f * s, 1.25f, -1.2f), new Vector3(0.08f, 2.5f, 0.08f), frame);
                Box(g, "Post", new Vector3(2f * s, 1.25f, -0.1f), new Vector3(0.08f, 2.5f, 0.08f), frame);
            }
            Props.Bench(g, new Vector3(0f, 0f, -0.85f), 0f);
            Box(g, "Sign", new Vector3(0f, 2.5f, 0f), new Vector3(1.6f, 0.3f, 0.06f), Palette.Get("BusRed", new Color(0.7f, 0.1f, 0.1f), 0.4f), false);
            Label(g, "SignText", "BUS STOP", new Vector3(0f, 2.5f, 0.04f), 180f, 0.035f, Color.white);
        }

        static void ScatterTrees(Transform parent, System.Random rng)
        {
            var t = Group(parent, "Trees");
            int placed = 0, attempts = 0;
            var spots = new List<Vector2>();
            while (placed < 320 && attempts < 14000)
            {
                attempts++;
                var p = new Vector2((float)rng.NextDouble() * 260f - 170f, (float)rng.NextDouble() * 380f - 165f);
                bool blocked = false;
                foreach (var r in occupied)
                    if (p.x > r.xMin - 1.8f && p.x < r.xMax + 1.8f && p.y > r.yMin - 1.8f && p.y < r.yMax + 1.8f) { blocked = true; break; }
                if (!blocked)
                    foreach (var s in spots)
                        if ((s - p).sqrMagnitude < 25f) { blocked = true; break; }
                if (blocked) continue;
                spots.Add(p);
                Props.Tree(t, new Vector3(p.x, -0.15f, p.y), 0.8f + (float)rng.NextDouble() * 0.6f, rng);
                placed++;
            }
        }

        /// <summary>Simple blocks on the horizon, beyond where the roads end.</summary>
        static void Skyline(Transform parent, System.Random rng)
        {
            var t = Group(parent, "Skyline");
            var mats = new[]
            {
                Palette.Get("Skyline_A", new Color(0.55f, 0.58f, 0.63f), 0.3f),
                Palette.Get("Skyline_B", new Color(0.68f, 0.66f, 0.62f), 0.3f),
                Palette.Get("Skyline_C", new Color(0.4f, 0.45f, 0.52f), 0.4f),
            };
            var glass = Palette.Get("TowerGlass", new Color(0.1f, 0.16f, 0.22f), 0.95f, 0.6f);

            void Block(Vector3 basePos)
            {
                float w = 12f + (float)rng.NextDouble() * 10f, d = 12f + (float)rng.NextDouble() * 10f;
                float h = 15f + (float)rng.NextDouble() * 40f;
                Box(t, "Building", basePos + new Vector3(0f, h / 2f - 0.15f, 0f), new Vector3(w, h, d), mats[rng.Next(mats.Length)]);
                for (float y = 3f; y < h - 2f; y += 3.5f)
                    Box(t, "Windows", basePos + new Vector3(0f, y, 0f), new Vector3(w + 0.06f, 1.4f, d + 0.06f), glass, false);
            }

            // A ring of distant buildings beyond the fence, kept off the roads that run out to it
            bool OnRoad(float x, float z)
            {
                foreach (var a in P.Areas)
                    if (a.Kind == global::OfficeSupply.Ground.Road && a.Contains(x, z, 13f)) return true;
                return false;
            }
            for (float x = -175f; x <= 100f; x += 25f)
            {
                if (!OnRoad(x, 245f)) Block(new Vector3(x, 0f, 245f));
                if (!OnRoad(x, -190f)) Block(new Vector3(x, 0f, -190f));
            }
            for (float z = -170f; z <= 230f; z += 24f)
            {
                if (!OnRoad(-185f, z)) Block(new Vector3(-185f, 0f, z));
                if (!OnRoad(100f, z)) Block(new Vector3(100f, 0f, z));
            }
        }
    }
}
