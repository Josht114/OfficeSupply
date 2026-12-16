using System.Collections.Generic;
using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// Town layout, following the floor plan sketch (north = +Z, east = +X):
    ///
    ///   West block, ringed by roads on the north, west, south and east (the "middle road"):
    ///     office (north half) → paved path → supermarket (south half).
    ///   East block, beyond the middle road, from north to south:
    ///     multi-storey car park (entered at its north-west corner) → path → pavement → grass → fast food.
    ///
    /// Ground levels: pavements/floors at y = 0, roads at y = -0.12, grass at y = -0.15.
    /// </summary>
    public static class OutsideBuilder
    {
        public const float RoadW = 8f, RoadY = -0.12f;

        // Road centre lines
        public const float NorthRoadZ = 15.7f, SouthRoadZ = -36.2f, WestRoadX = -18.7f, MidRoadX = 18.7f;

        // West block (inside the ring road)
        public const float BlockX0 = -14.7f, BlockX1 = 14.7f, BlockZ0 = -32.2f, BlockZ1 = 11.7f;
        public const float PathZ0 = -14.2f, PathZ1 = -9.2f; // between office and supermarket

        // East block bands
        public const float EastX0 = 22.7f, EastX1 = 60f;
        public const float EastPathZ0 = -10.8f, EastPathZ1 = -6.8f;
        public const float EastWalkZ0 = -13.6f, EastWalkZ1 = -11.6f;
        public const float FastFoodPlotZ0 = -36.5f, FastFoodPlotZ1 = -18.2f, FastFoodPlotX1 = 44.8f;

        const float RoadMin = -98f, RoadMax = 70f;
        const float CrossingZ = -10f;

        static Material pavement, paving, asphalt, paint;

        /// <summary>Areas where random trees must not grow.</summary>
        static readonly Rect[] Keepouts =
        {
            Rect.MinMaxRect(BlockX0 - 1f, BlockZ0 - 1f, BlockX1 + 1f, BlockZ1 + 1f),     // west block
            Rect.MinMaxRect(WestRoadX - 5f, -150f, WestRoadX + 5f, 150f),                // west road
            Rect.MinMaxRect(MidRoadX - 5f, -150f, MidRoadX + 5f, 150f),                  // middle road
            Rect.MinMaxRect(-150f, NorthRoadZ - 5f, MidRoadX, NorthRoadZ + 5f),          // north road
            Rect.MinMaxRect(-150f, SouthRoadZ - 5f, MidRoadX, SouthRoadZ + 5f),          // south road
            Rect.MinMaxRect(EastX0 - 1f, -7.5f, 48.5f, 19f),                             // car park
            Rect.MinMaxRect(EastX0 - 1f, EastWalkZ0 - 1f, EastX1 + 1f, EastPathZ1 + 1f), // path + pavement
            Rect.MinMaxRect(EastX0 - 1f, FastFoodPlotZ0 - 1f, FastFoodPlotX1 + 4f, EastWalkZ0), // fast food + sign
        };

        public static void Build(Transform parent, System.Random rng)
        {
            var t = Group(parent, "Outside");
            var grass = Palette.Get("Grass", new Color(0.3f, 0.48f, 0.2f), 0.08f);
            pavement = Palette.Get("Pavement", new Color(0.68f, 0.67f, 0.64f), 0.2f);
            paving = Palette.Get("PathPaving", new Color(0.72f, 0.58f, 0.46f), 0.2f);
            asphalt = Palette.Get("Asphalt", new Color(0.17f, 0.17f, 0.19f), 0.3f);
            paint = Palette.Get("LinePaint", new Color(0.95f, 0.95f, 0.92f), 0.3f);

            Box(t, "Grass", new Vector3(0f, -0.25f, 0f), new Vector3(300f, 0.2f, 300f), grass);
            Roads(Group(t, "Roads"));
            WestBlock(Group(t, "West Block"), rng);
            EastBlock(Group(t, "East Block"), rng);
            StreetLights(Group(t, "Street Lights"));

            // A few cars on the roads
            Props.Car(t, new Vector3(WestRoadX + 2f, RoadY, -4f), 0f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(MidRoadX - 2f, RoadY, 34f), 180f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(-45f, RoadY, NorthRoadZ - 2f), 90f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(-55f, RoadY, SouthRoadZ + 2f), -90f, Props.RandomCarColor(rng));

            ScatterTrees(t, rng);
            Skyline(t, rng);
        }

        // ------------------------------------------------------------------ roads
        static void Roads(Transform t)
        {
            float h = RoadW / 2f;
            // Vertical roads run the full length; horizontal roads stop at them so nothing overlaps.
            RoadZ(t, WestRoadX, RoadMin, RoadMax);
            RoadZ(t, MidRoadX, RoadMin, RoadMax);
            RoadX(t, NorthRoadZ, RoadMin, WestRoadX - h);
            RoadX(t, NorthRoadZ, WestRoadX + h, MidRoadX - h);
            RoadX(t, SouthRoadZ, RoadMin, WestRoadX - h);
            RoadX(t, SouthRoadZ, WestRoadX + h, MidRoadX - h);

            // Zebra crossing over the middle road, linking the two paths
            for (int k = 0; k < 8; k++)
                Box(t, "Zebra", new Vector3(MidRoadX - h + 0.5f + k, RoadY + 0.006f, CrossingZ), new Vector3(0.5f, 0.01f, 3f), paint, false);
            CrossingBeacon(t, new Vector3(BlockX1 - 0.5f, 0f, CrossingZ - 2f));
            CrossingBeacon(t, new Vector3(EastX0 + 0.5f, 0f, CrossingZ + 2f));
        }

        static bool InJunction(float x, float z)
        {
            float h = RoadW / 2f + 0.5f;
            bool onVertical = Mathf.Abs(x - WestRoadX) < h || Mathf.Abs(x - MidRoadX) < h;
            bool onHorizontal = Mathf.Abs(z - NorthRoadZ) < h || Mathf.Abs(z - SouthRoadZ) < h;
            return onVertical && onHorizontal;
        }

        /// <summary>A road running north–south.</summary>
        static void RoadZ(Transform t, float x, float z0, float z1)
        {
            Box(t, "Road", new Vector3(x, RoadY - 0.05f, (z0 + z1) / 2f), new Vector3(RoadW, 0.1f, z1 - z0), asphalt);
            for (float z = z0 + 2f; z < z1 - 2f; z += 6f)
                if (!InJunction(x, z) && Mathf.Abs(z - CrossingZ) > 3f)
                    Box(t, "CentreDash", new Vector3(x, RoadY + 0.005f, z), new Vector3(0.15f, 0.01f, 3f), paint, false);
        }

        /// <summary>A road running east–west.</summary>
        static void RoadX(Transform t, float z, float x0, float x1)
        {
            Box(t, "Road", new Vector3((x0 + x1) / 2f, RoadY - 0.05f, z), new Vector3(x1 - x0, 0.1f, RoadW), asphalt);
            for (float x = x0 + 2f; x < x1 - 2f; x += 6f)
                Box(t, "CentreDash", new Vector3(x, RoadY + 0.005f, z), new Vector3(3f, 0.01f, 0.15f), paint, false);
        }

        static void Slab(Transform t, string name, float x0, float x1, float z0, float z1, Material mat)
            => Box(t, name, new Vector3((x0 + x1) / 2f, -0.075f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.15f, z1 - z0), mat);

        // ------------------------------------------------------------------ west block
        static void WestBlock(Transform t, System.Random rng)
        {
            const float ox = 12.2f, oz = 9.2f; // office outer walls
            // Pavements around the office and supermarket plot (no overlaps with building floors)
            Slab(t, "Pavement_N", BlockX0, BlockX1, oz, BlockZ1, pavement);
            Slab(t, "Pavement_W", BlockX0, -ox, BlockZ0, oz, pavement);
            Slab(t, "Pavement_E", ox, BlockX1, BlockZ0, oz, pavement);
            Slab(t, "Path", -ox, ox, PathZ0, PathZ1, paving);

            // Supermarket plot surround (building floor is x -11.2..11.2, z -31.2..-15.2)
            Slab(t, "Plot_N", -ox, ox, -15.2f, PathZ0, pavement);
            Slab(t, "Plot_S", -ox, ox, BlockZ0, -31.2f, pavement);
            Slab(t, "Plot_W", -ox, -11.2f, -31.2f, -15.2f, pavement);
            Slab(t, "Plot_E", 11.2f, ox, -31.2f, -15.2f, pavement);

            // Benches, planters and bins along the path
            foreach (float x in new[] { -9.5f, -7f, 6.5f, 9f })
                Props.Bench(t, new Vector3(x, 0f, PathZ0 + 0.6f), 0f);
            Props.Bin(t, new Vector3(-5.3f, 0f, PathZ0 + 0.5f), new Color(0.15f, 0.3f, 0.2f));
            Props.Bin(t, new Vector3(4.8f, 0f, PathZ0 + 0.5f), new Color(0.15f, 0.3f, 0.2f));
            foreach (float x in new[] { -11.2f, 11.2f })
            {
                Box(t, "Planter", new Vector3(x, 0.25f, -11.7f), new Vector3(1.4f, 0.5f, 1.4f), Palette.Get("Concrete", new Color(0.62f, 0.62f, 0.6f), 0.12f));
                Props.Tree(t, new Vector3(x, 0.5f, -11.7f), 0.75f, rng);
            }

            BusStop(t, new Vector3(-6f, 0f, BlockZ1 - 0.3f), 0f);
        }

        // ------------------------------------------------------------------ east block
        static void EastBlock(Transform t, System.Random rng)
        {
            // Strips around the car park (car park slab itself: x 23.5..45.5, z -6..18)
            Slab(t, "Pavement_CarPark_W", EastX0, CarParkBuilder.X0, CarParkBuilder.Z0, CarParkBuilder.Z1, pavement);
            Slab(t, "Pavement_CarPark_E", CarParkBuilder.X1, CarParkBuilder.X1 + 1.5f, CarParkBuilder.Z0, CarParkBuilder.Z1, pavement);
            Slab(t, "Pavement_CarPark_S", EastX0, CarParkBuilder.X1 + 1.5f, EastPathZ1, CarParkBuilder.Z0, pavement);

            Slab(t, "Path", EastX0, EastX1, EastPathZ0, EastPathZ1, paving);
            Slab(t, "Pavement", EastX0, EastX1, EastWalkZ0, EastWalkZ1, pavement);

            // Fast food plot surround (building floor is x 24..44, z -35.5..-19.5)
            Slab(t, "FF_Plot_N", EastX0, FastFoodPlotX1, -19.5f, FastFoodPlotZ1, pavement);
            Slab(t, "FF_Plot_S", EastX0, FastFoodPlotX1, FastFoodPlotZ0, -35.5f, pavement);
            Slab(t, "FF_Plot_W", EastX0, 24f, -35.5f, -19.5f, pavement);
            Slab(t, "FF_Plot_E", 44f, FastFoodPlotX1, -35.5f, -19.5f, pavement);
            Slab(t, "FF_Walk", 37f, 39f, FastFoodPlotZ1, EastWalkZ0, pavement); // pavement to the restaurant door

            // Trees and benches on the grass
            for (float x = 49f; x <= 58f; x += 4.5f)
                for (float z = -3f; z <= 15f; z += 6f)
                    Props.Tree(t, new Vector3(x, -0.15f, z), 0.8f + (float)rng.NextDouble() * 0.4f, rng);
            foreach (float x in new[] { 26f, 31f, 50f, 55f })
                Props.Tree(t, new Vector3(x, -0.15f, -16f), 0.7f, rng);
            for (float z = -33f; z <= -22f; z += 5.5f)
                Props.Tree(t, new Vector3(53f, -0.15f, z), 0.9f, rng);
            Props.Bench(t, new Vector3(30f, 0f, EastPathZ1 - 0.6f), 180f);
            Props.Bench(t, new Vector3(50f, 0f, EastPathZ1 - 0.6f), 180f);
        }

        // ------------------------------------------------------------------ street furniture
        static void StreetLights(Transform t)
        {
            // Lamps stand on the pavement with the arm reaching over the road.
            foreach (float z in new[] { -26f, -12f, 2f })
                Props.StreetLight(t, new Vector3(BlockX0 + 0.4f, 0f, z), -90f);   // west road, block side
            foreach (float z in new[] { -24f, -2f })
                Props.StreetLight(t, new Vector3(BlockX1 - 0.4f, 0f, z), 90f);    // middle road, block side
            foreach (float z in new[] { -2f, 12f })
                Props.StreetLight(t, new Vector3(EastX0 + 0.4f, 0f, z), -90f);    // middle road, car park side
            Props.StreetLight(t, new Vector3(EastX0 + 0.4f, 0f, -26f), -90f);     // middle road, fast food side
            foreach (float x in new[] { -9f, 4f })
                Props.StreetLight(t, new Vector3(x, 0f, BlockZ1 - 0.4f), 0f);     // north road
            foreach (float x in new[] { -6f, 6f })
                Props.StreetLight(t, new Vector3(x, 0f, BlockZ0 + 0.4f), 180f);   // south road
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
            while (placed < 80 && attempts < 3000)
            {
                attempts++;
                var p = new Vector2((float)rng.NextDouble() * 180f - 90f, (float)rng.NextDouble() * 150f - 90f);
                bool blocked = false;
                foreach (var r in Keepouts)
                    if (r.Contains(p)) { blocked = true; break; }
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

            for (float x = -100f; x <= 100f; x += 25f) Block(new Vector3(x, 0f, 85f));
            for (float x = -100f; x <= 100f; x += 25f) Block(new Vector3(x, 0f, -112f));
            for (float z = -85f; z <= 60f; z += 24f) { Block(new Vector3(-115f, 0f, z)); Block(new Vector3(115f, 0f, z)); }
        }
    }
}
