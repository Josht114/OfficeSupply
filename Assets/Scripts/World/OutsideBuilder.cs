using System.Collections.Generic;
using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// Town layout, following the aerial photo (north = +Z, east = +X). A main road runs north–south down
    /// the west edge. A side road leaves it eastwards to a roundabout, which has three more arms:
    ///
    ///   north arm: supermarket and its car park to the west, the office and its car parks to the east;
    ///   east arm:  runs past the office's front door, with the gym and the multi-storey car park south of it,
    ///              then turns north into the office's tree-lined car park;
    ///   south arm: the burger restaurant and the coffee shop (both drive-thrus) to the west, a car park to the east.
    ///
    /// Ground levels: pavements/floors at y = 0, car parks at y = -0.06, roads at y = -0.12, grass at y = -0.15.
    /// </summary>
    public static class OutsideBuilder
    {
        public const float RoadY = -0.12f, LotY = -0.06f;
        const float ArmW = 7f, MainW = 9f, Walk = 2f;
        const float MainX = -60f;                          // main road centre line
        static readonly Vector2 C = new Vector2(-18f, -19f); // roundabout centre (x, z)
        const float RoundR = 9f, IslandR = 4f;
        const float SpurX = 40f, SpurEndZ = 24f;           // east arm turns north here
        const float RoadMin = -110f, RoadMax = 70f;

        // Derived road edges
        const float NsW = -21.5f, NsE = -14.5f;            // north/south arms (x)
        const float EwS = -22.5f, EwN = -15.5f;            // west/east arms (z)
        const float MainW0 = MainX - MainW / 2f, MainE = MainX + MainW / 2f;
        const float SpurW = SpurX - ArmW / 2f, SpurE = SpurX + ArmW / 2f;
        const float Clip = 8.5f;                           // pavements stop this far from the roundabout centre

        static Material pavement, paving, asphalt, lot, paint, grass;
        static readonly List<Rect> occupied = new List<Rect>();

        public static void Build(Transform parent, System.Random rng)
        {
            occupied.Clear();
            var t = Group(parent, "Outside");
            grass = Palette.Get("Grass", new Color(0.3f, 0.48f, 0.2f), 0.08f);
            pavement = Palette.Get("Pavement", new Color(0.68f, 0.67f, 0.64f), 0.2f);
            paving = Palette.Get("PathPaving", new Color(0.72f, 0.58f, 0.46f), 0.2f);
            asphalt = Palette.Get("Asphalt", new Color(0.17f, 0.17f, 0.19f), 0.3f);
            lot = Palette.Get("LotAsphalt", new Color(0.24f, 0.24f, 0.26f), 0.25f);
            paint = Palette.Get("LinePaint", new Color(0.95f, 0.95f, 0.92f), 0.3f);

            Box(t, "Grass", new Vector3(0f, -0.25f, 0f), new Vector3(400f, 0.2f, 400f), grass);
            Roads(Group(t, "Roads"));
            Pavements(Group(t, "Pavements"));
            SupermarketPlot(Group(t, "Supermarket Plot"), rng);
            OfficePlot(Group(t, "Office Plot"), rng);
            GymPlot(Group(t, "Gym Plot"), rng);
            DriveThrus(Group(t, "Drive Thrus"));
            StreetLights(Group(t, "Street Lights"));

            // Buildings placed by this layout
            SupermarketBuilder.Build(parent, rng, new Vector3(-40f, 0f, 16f), 180f);
            Occupy(-51.2f, -28.8f, 8f, 24f);
            FastFoodBuilder.Build(parent, new Vector3(-38f, 0f, -36f), 0f);
            FastFoodBuilder.PoleSign(parent, new Vector3(-52.8f, -0.15f, -36f), 90f);
            CoffeeShopBuilder.Build(parent, new Vector3(-34f, 0f, -60f), -90f);
            GymBuilder.Build(parent, new Vector3(1f, 0f, -38f), 0f, rng);
            Occupy(-8f, 10f, -50f, -26f);
            Occupy(CarParkBuilder.X0, CarParkBuilder.X1, CarParkBuilder.Z0, CarParkBuilder.Z1);
            Occupy(-12.2f, 12.2f, -9.2f, 9.2f); // office

            // A few cars on the roads
            Props.Car(t, new Vector3(MainX - 2.2f, RoadY, -30f), 180f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(MainX + 2.2f, RoadY, 22f), 0f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(MainX + 2.2f, RoadY, -75f), 0f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(8f, RoadY, C.y - 1.75f), 90f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(C.x - 1.75f, RoadY, 30f), 180f, Props.RandomCarColor(rng));

            ScatterTrees(t, rng);
            Skyline(t, rng);
        }

        // ------------------------------------------------------------------ helpers
        static void Occupy(float x0, float x1, float z0, float z1) => occupied.Add(Rect.MinMaxRect(x0, z0, x1, z1));

        /// <summary>A flat slab whose top is at <paramref name="topY"/>.</summary>
        static void Slab(Transform t, string name, float x0, float x1, float z0, float z1, Material mat, float topY = 0f)
        {
            Box(t, name, new Vector3((x0 + x1) / 2f, topY - 0.075f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.15f, z1 - z0), mat);
            Occupy(x0, x1, z0, z1);
        }

        static void Walkway(Transform t, float x0, float x1, float z0, float z1) => Slab(t, "Pavement", x0, x1, z0, z1, pavement);
        static void Lot(Transform t, float x0, float x1, float z0, float z1) => Slab(t, "CarPark", x0, x1, z0, z1, lot, LotY);

        /// <summary>
        /// A north–south pavement from z0 to z1, broken by dropped kerbs (car park entrances) given as
        /// (from, to) pairs in z. The gaps are filled at car park level.
        /// </summary>
        static void WalkZ(Transform t, float x0, float x1, float z0, float z1, params Vector2[] gaps)
        {
            float z = z0;
            foreach (var g in gaps)
            {
                Walkway(t, x0, x1, z, g.x);
                Lot(t, x0, x1, g.x, g.y);
                z = g.y;
            }
            Walkway(t, x0, x1, z, z1);
        }

        /// <summary>An east–west pavement from x0 to x1 with dropped kerbs at the (from, to) x ranges.</summary>
        static void WalkX(Transform t, float z0, float z1, float x0, float x1, params Vector2[] gaps)
        {
            float x = x0;
            foreach (var g in gaps)
            {
                Walkway(t, x, g.x, z0, z1);
                Lot(t, g.x, g.y, z0, z1);
                x = g.y;
            }
            Walkway(t, x, x1, z0, z1);
        }

        static bool NearRoundabout(float x, float z) => new Vector2(x - C.x, z - C.y).magnitude < RoundR + 1.5f;

        // ------------------------------------------------------------------ roads
        static void Roads(Transform t)
        {
            RoadZ(t, MainX, MainW, RoadMin, RoadMax);
            RoadX(t, C.y, ArmW, MainE, C.x - 7f);                   // west arm
            RoadZ(t, C.x, ArmW, C.y + 7f, RoadMax);                 // north arm
            RoadZ(t, C.x, ArmW, RoadMin, C.y - 7f);                 // south arm
            RoadX(t, C.y, ArmW, C.x + 7f, SpurE);                   // east arm (to the far side of the spur)
            RoadZ(t, SpurX, ArmW, EwN, SpurEndZ);                   // spur north into the office car park

            // Roundabout: the disc sits a hair above the arms so their ends don't flicker through it
            Cyl(t, "Roundabout", new Vector3(C.x, RoadY - 0.046f, C.y), RoundR * 2f, 0.1f, asphalt);
            Occupy(C.x - RoundR, C.x + RoundR, C.y - RoundR, C.y + RoundR);
            var kerb = Palette.Get("Kerb", new Color(0.75f, 0.74f, 0.72f), 0.2f);
            Cyl(t, "IslandKerb", new Vector3(C.x, 0f, C.y), IslandR * 2f + 0.4f, 0.25f, kerb);
            Cyl(t, "Island", new Vector3(C.x, 0.005f, C.y), IslandR * 2f, 0.26f, grass, false);
            Props.Tree(t, new Vector3(C.x, 0.13f, C.y), 1.1f, new System.Random(7));
            for (int k = 0; k < 24; k++)
            {
                float a = k * Mathf.PI * 2f / 24f, r = (RoundR + IslandR) / 2f + 0.3f;
                if (k % 2 == 0)
                    Box(t, "RingDash", new Vector3(C.x + Mathf.Cos(a) * r, RoadY + 0.009f, C.y + Mathf.Sin(a) * r),
                        new Vector3(0.15f, 0.01f, 1.4f), paint, false, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
            }

            // Zebra crossings: office front ↔ gym over the east arm, and supermarket ↔ office over the north arm
            for (int k = 0; k < 7; k++)
                Box(t, "Zebra", new Vector3(-3.2f, RoadY + 0.006f, EwS + 0.5f + k), new Vector3(3f, 0.01f, 0.5f), paint, false);
            CrossingBeacon(t, new Vector3(-5.2f, 0f, EwN + 1.5f));
            CrossingBeacon(t, new Vector3(-1.2f, 0f, EwS - 1.5f));
            for (int k = 0; k < 7; k++)
                Box(t, "Zebra", new Vector3(NsW + 0.5f + k, RoadY + 0.006f, 2f), new Vector3(0.5f, 0.01f, 3f), paint, false);
            CrossingBeacon(t, new Vector3(NsW - 1f, 0f, 0f));
            CrossingBeacon(t, new Vector3(NsE + 1f, 0f, 4f));
        }

        static bool SkipDash(float x, float z)
            => NearRoundabout(x, z)
               || (Mathf.Abs(x - (-3.2f)) < 2.5f && z < EwN && z > EwS)       // zebra on the east arm
               || (Mathf.Abs(z - 2f) < 2.5f && x > NsW && x < NsE)            // zebra on the north arm
               || (x > SpurW - 1f && z < EwN + 1f)                           // spur corner
               || (Mathf.Abs(x - MainX) < 1f && z > EwS - 1f && z < EwN + 1f); // junction with the west arm

        /// <summary>A road running north–south.</summary>
        static void RoadZ(Transform t, float x, float w, float z0, float z1)
        {
            Box(t, "Road", new Vector3(x, RoadY - 0.05f, (z0 + z1) / 2f), new Vector3(w, 0.1f, z1 - z0), asphalt);
            Occupy(x - w / 2f, x + w / 2f, z0, z1);
            for (float z = z0 + 2f; z < z1 - 2f; z += 6f)
                if (!SkipDash(x, z))
                    Box(t, "CentreDash", new Vector3(x, RoadY + 0.005f, z), new Vector3(0.15f, 0.01f, 3f), paint, false);
        }

        /// <summary>A road running east–west.</summary>
        static void RoadX(Transform t, float z, float w, float x0, float x1)
        {
            Box(t, "Road", new Vector3((x0 + x1) / 2f, RoadY - 0.05f, z), new Vector3(x1 - x0, 0.1f, w), asphalt);
            Occupy(x0, x1, z - w / 2f, z + w / 2f);
            for (float x = x0 + 2f; x < x1 - 2f; x += 6f)
                if (!SkipDash(x, z))
                    Box(t, "CentreDash", new Vector3(x, RoadY + 0.005f, z), new Vector3(3f, 0.01f, 0.15f), paint, false);
        }

        // ------------------------------------------------------------------ pavements along the roads
        static void Pavements(Transform t)
        {
            // Main road
            WalkZ(t, MainW0 - Walk, MainW0, RoadMin, RoadMax);
            WalkZ(t, MainE, MainE + Walk, RoadMin, EwS);
            WalkZ(t, MainE, MainE + Walk, EwN, RoadMax);

            // West arm
            WalkX(t, EwN, EwN + Walk, MainE + Walk, C.x - Clip);
            WalkX(t, EwS - Walk, EwS, MainE + Walk, C.x - Clip);

            // North arm: supermarket car park entrance on the west, office car park entrance on the east
            WalkZ(t, NsW - Walk, NsW, C.y + Clip, RoadMax, new Vector2(-7f, -3f));
            WalkZ(t, NsE, -12.2f, C.y + Clip, RoadMax, new Vector2(16f, 20f));

            // South arm: two drive-thrus on the west, a car park on the east
            WalkZ(t, NsW - Walk, NsW, RoadMin, C.y - Clip,
                new Vector2(-66f, -62f), new Vector2(-58f, -54f), new Vector2(-44f, -40f), new Vector2(-33f, -29f));
            WalkZ(t, NsE, NsE + Walk, RoadMin, C.y - Clip, new Vector2(-61f, -58f));

            // East arm: the multi-storey car park entrance on the south side
            WalkX(t, EwN, EwN + Walk, C.x + Clip, SpurW);
            WalkX(t, EwS - Walk, EwS, C.x + Clip, SpurE + Walk, new Vector2(CarParkBuilder.X0, CarParkBuilder.X0 + 6f));

            // Spur: entrances into the tree-lined car park's two aisles
            WalkZ(t, SpurW - Walk, SpurW, EwN + Walk, SpurEndZ, new Vector2(-8f, -3f), new Vector2(10f, 15f));
            WalkZ(t, SpurE, SpurE + Walk, EwN, SpurEndZ);
            Walkway(t, SpurW - Walk, SpurE + Walk, SpurEndZ, SpurEndZ + Walk);
        }

        // ------------------------------------------------------------------ plots
        /// <summary>Supermarket (x -51.2..-28.8, z 8..24, entrance south) and its car park in front.</summary>
        static void SupermarketPlot(Transform t, System.Random rng)
        {
            Walkway(t, -51.2f, NsW - Walk, 3.5f, 8f);  // apron in front of the doors
            Lot(t, -51.2f, NsW - Walk, EwN + Walk, 3.5f);
            Props.ParkingRow(t, -50.5f, 9, -11f, 5f, LotY, 180f, 0.6f, rng);
            Props.ParkingRow(t, -50.5f, 9, 0.5f, 5f, LotY, 0f, 0.6f, rng);
            Box(t, "AisleArrow", new Vector3(-25.5f, LotY + 0.006f, -5f), new Vector3(2.5f, 0.01f, 0.3f), paint, false);
            for (float x = -49f; x <= -31f; x += 6f)
                Props.Tree(t, new Vector3(x, -0.15f, 27f), 0.9f, rng);
        }

        /// <summary>The office's front plaza, its car park to the north and the tree-lined car park to the east.</summary>
        static void OfficePlot(Transform t, System.Random rng)
        {
            const float ox = 12.2f, oz = 9.2f;
            Slab(t, "Plaza", -ox, ox, EwN + Walk, -oz, paving);
            Walkway(t, -ox, ox, oz, 11f);
            Walkway(t, ox, 14f, EwN + Walk, 11f);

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

            // North car park
            Lot(t, -ox, 14f, 11f, 26f);
            Props.ParkingRow(t, -11.5f, 10, 13.5f, 5f, LotY, 180f, 0.7f, rng);
            Props.ParkingRow(t, -11.5f, 10, 23.5f, 5f, LotY, 0f, 0.6f, rng);

            // Tree-lined car park east of the office, reached from the spur
            Lot(t, 14f, SpurW - Walk, EwN + Walk, 26f);
            Props.ParkingRow(t, 15f, 7, -11f, 5f, LotY, 180f, 0.6f, rng);
            Props.ParkingRow(t, 15f, 7, 0f, 5f, LotY, 0f, 0.6f, rng);
            Props.ParkingRow(t, 15f, 7, 7f, 5f, LotY, 180f, 0.6f, rng);
            Props.ParkingRow(t, 15f, 7, 18f, 5f, LotY, 0f, 0.5f, rng);
            var kerb = Palette.Get("Kerb", new Color(0.75f, 0.74f, 0.72f), 0.2f);
            Box(t, "IslandKerb", new Vector3(24.5f, 0.03f, 3.5f), new Vector3(19.4f, 0.18f, 2f), kerb);
            Box(t, "Island", new Vector3(24.5f, 0.06f, 3.5f), new Vector3(19f, 0.18f, 1.6f), grass, false);
            for (float x = 16.5f; x <= 33f; x += 4f)
                Props.Tree(t, new Vector3(x, 0.15f, 3.5f), 0.8f, rng);
            for (float x = 16.5f; x <= 33f; x += 4f)
                Props.Tree(t, new Vector3(x, -0.15f, 28f), 0.9f, rng);
        }

        /// <summary>Gym (x -8..10, z -50..-26), the multi-storey car park beside it and a car park to the south.</summary>
        static void GymPlot(Transform t, System.Random rng)
        {
            Walkway(t, C.x + Clip, CarParkBuilder.X0, -26f, EwS - Walk);      // gym forecourt
            Walkway(t, CarParkBuilder.X0 + 6f, CarParkBuilder.X1 + 1.5f, -26f, EwS - Walk);
            Lot(t, CarParkBuilder.X0, CarParkBuilder.X0 + 6f, -26f, EwS - Walk); // drive into the car park
            Walkway(t, 10f, CarParkBuilder.X0, -50f, -26f);                    // path between gym and car park
            Walkway(t, CarParkBuilder.X1, CarParkBuilder.X1 + 1.5f, -50f, -26f);
            Walkway(t, NsE + Walk, CarParkBuilder.X1 + 1.5f, -52f, -50f);      // path behind both

            Lot(t, NsE + Walk, 12f, -67f, -52f);
            Props.ParkingRow(t, -11.5f, 9, -54.5f, 5f, LotY, 0f, 0.6f, rng);
            Props.ParkingRow(t, -11.5f, 9, -64.5f, 5f, LotY, 180f, 0.6f, rng);
            for (float z = -48f; z <= -30f; z += 6f)
                Props.Tree(t, new Vector3(-10.3f, -0.15f, z), 0.8f, rng);
        }

        /// <summary>Drive-thru lanes around the burger restaurant and the coffee shop, plus the café terrace.</summary>
        static void DriveThrus(Transform t)
        {
            // Burger restaurant: building x -48..-28, z -44..-28; lane 4 m wide all round, entered from the south arm
            float e = NsW - Walk; // -23.5
            Lot(t, -52f, e, -28f, EwS - Walk);
            Lot(t, -52f, e, -48f, -44f);
            Lot(t, -52f, -48f, -44f, -28f);
            Lot(t, -28f, e, -44f, -28f);
            for (int k = 0; k < 6; k++)
                Box(t, "Zebra", new Vector3(-34f, LotY + 0.006f, -27.75f + k * 0.6f), new Vector3(2.4f, 0.01f, 0.3f), paint, false);
            Walkway(t, -52f, e, -50.5f, -48f);
            Label(t, "LaneText", "DRIVE THRU", new Vector3(-25.75f, LotY + 0.01f, -36f), 0f, 0.05f, paint.color).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Coffee shop: building x -38.5..-29.5, z -66..-54 (front faces west onto the terrace)
            Lot(t, -42.5f, e, -54f, -50.5f);
            Lot(t, -42.5f, e, -70f, -66f);
            Lot(t, -42.5f, -38.5f, -66f, -54f);
            Lot(t, -29.5f, e, -66f, -54f);
            for (int k = 0; k < 6; k++)
                Box(t, "Zebra", new Vector3(-42.25f + k * 0.6f, LotY + 0.006f, -62.8f), new Vector3(0.3f, 0.01f, 2.2f), paint, false);
            Slab(t, "Terrace", MainE + Walk, -42.5f, -70f, -50.5f, paving);
            Walkway(t, MainE + Walk, -52f, -50.5f, EwS - Walk); // between the main road and the burger lane
            Occupy(-38.5f, -29.5f, -66f, -54f);
            Occupy(-48f, -28f, -44f, -28f);
        }

        // ------------------------------------------------------------------ street furniture
        static void StreetLights(Transform t)
        {
            // Lamps stand on the pavement with the arm reaching over the road (arm along local +Z).
            foreach (float z in new[] { -95f, -40f, -5f, 30f, 60f })
                Props.StreetLight(t, new Vector3(MainE + 0.5f, 0f, z), -90f);
            foreach (float z in new[] { -70f, -20f, 12f, 45f })
                Props.StreetLight(t, new Vector3(MainW0 - 0.5f, 0f, z), 90f);
            foreach (float x in new[] { -45f, -34f })
                Props.StreetLight(t, new Vector3(x, 0f, EwN + 0.5f), 180f);
            foreach (float x in new[] { 1f, 22f })
                Props.StreetLight(t, new Vector3(x, 0f, EwN + 1.5f), 180f);
            foreach (float x in new[] { 8f, 30f })
                Props.StreetLight(t, new Vector3(x, 0f, EwS - 0.5f), 0f);
            foreach (float z in new[] { 10f, 40f })
                Props.StreetLight(t, new Vector3(NsW - 0.5f, 0f, z), 90f);
            Props.StreetLight(t, new Vector3(NsE + 0.5f, 0f, 28f), -90f);
            foreach (float z in new[] { -37f, -48f, -80f })
                Props.StreetLight(t, new Vector3(NsW - 0.5f, 0f, z), 90f);
            foreach (float z in new[] { -45f, -75f })
                Props.StreetLight(t, new Vector3(NsE + 0.5f, 0f, z), -90f);
            foreach (float z in new[] { 5f, 20f })
                Props.StreetLight(t, new Vector3(SpurW - 0.5f, 0f, z), 90f);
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
            while (placed < 140 && attempts < 6000)
            {
                attempts++;
                var p = new Vector2((float)rng.NextDouble() * 200f - 110f, (float)rng.NextDouble() * 180f - 115f);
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

            for (float x = -125f; x <= 100f; x += 25f)
                if (Mathf.Abs(x - MainX) > 12f && Mathf.Abs(x - C.x) > 10f)
                {
                    Block(new Vector3(x, 0f, 85f));
                    Block(new Vector3(x, 0f, -128f));
                }
            for (float z = -110f; z <= 70f; z += 24f) { Block(new Vector3(-130f, 0f, z)); Block(new Vector3(100f, 0f, z)); }
        }
    }
}
