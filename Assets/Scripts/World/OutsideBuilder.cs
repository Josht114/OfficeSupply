using System.Collections.Generic;
using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// The town around the office: grass, a two-lane road with a zebra crossing outside the office door,
    /// pavements, street lights, trees, benches, a bus stop and distant buildings.
    /// Ground levels: pavements/floors at y = 0, road at y = -0.12, grass at y = -0.15.
    /// </summary>
    public static class OutsideBuilder
    {
        public const float RoadZ0 = -22f, RoadZ1 = -14f;
        public const float RoadY = -0.12f;

        /// <summary>Areas where random trees must not grow (x0, x1, z0, z1).</summary>
        static readonly Rect[] Keepouts =
        {
            Rect.MinMaxRect(-14f, -11f, 14f, 11f),    // office
            Rect.MinMaxRect(-150f, -27f, 150f, -8f),  // road, pavements
            Rect.MinMaxRect(11f, -11f, 50f, 27f),     // side walk + car park
            Rect.MinMaxRect(-40f, -50f, -13f, -24f),  // burger restaurant
            Rect.MinMaxRect(0f, -64f, 42f, -24f),     // supermarket
        };

        public static void Build(Transform parent, System.Random rng)
        {
            var t = Group(parent, "Outside");
            var grass = Palette.Get("Grass", new Color(0.3f, 0.48f, 0.2f), 0.08f);
            var pavement = Palette.Get("Pavement", new Color(0.68f, 0.67f, 0.64f), 0.2f);
            var asphalt = Palette.Get("Asphalt", new Color(0.17f, 0.17f, 0.19f), 0.3f);
            var paint = Palette.Get("LinePaint", new Color(0.95f, 0.95f, 0.92f), 0.3f);

            Box(t, "Grass", new Vector3(0f, -0.25f, 0f), new Vector3(300f, 0.2f, 300f), grass);
            Box(t, "Road", new Vector3(0f, RoadY - 0.05f, (RoadZ0 + RoadZ1) / 2f), new Vector3(300f, 0.1f, RoadZ1 - RoadZ0), asphalt);
            Box(t, "Pavement_North", new Vector3(0f, -0.075f, (RoadZ1 - 9.2f) / 2f), new Vector3(120f, 0.15f, -9.2f - RoadZ1), pavement);
            Box(t, "Pavement_South", new Vector3(0f, -0.075f, RoadZ0 - 1.5f), new Vector3(120f, 0.15f, 3f), pavement);
            Box(t, "Pavement_SideStreet", new Vector3(16.1f, -0.075f, 7.9f), new Vector3(7.8f, 0.15f, 34.2f), pavement);
            Box(t, "Path_Park", new Vector3(-3f, -0.075f, 33.4f), new Vector3(3f, 0.15f, 41.2f), pavement);
            Box(t, "Path_Office", new Vector3(3.85f, -0.075f, 11.3f), new Vector3(16.7f, 0.15f, 3f), pavement);

            // Road markings
            for (float x = -147f; x < 150f; x += 6f)
                if (Mathf.Abs(x - OfficeBuilder.DoorX) > 3.5f)
                    Box(t, "CentreDash", new Vector3(x, RoadY + 0.005f, (RoadZ0 + RoadZ1) / 2f), new Vector3(3f, 0.01f, 0.15f), paint, false);
            Box(t, "EdgeLine", new Vector3(0f, RoadY + 0.005f, RoadZ1 - 0.35f), new Vector3(300f, 0.01f, 0.12f), paint, false);
            Box(t, "EdgeLine", new Vector3(0f, RoadY + 0.005f, RoadZ0 + 0.35f), new Vector3(300f, 0.01f, 0.12f), paint, false);
            for (int k = 0; k < 8; k++)
                Box(t, "Zebra", new Vector3(OfficeBuilder.DoorX, RoadY + 0.006f, RoadZ0 + 0.5f + k), new Vector3(3f, 0.01f, 0.5f), paint, false);
            CrossingBeacon(t, new Vector3(OfficeBuilder.DoorX - 2f, 0f, RoadZ1 + 0.5f));
            CrossingBeacon(t, new Vector3(OfficeBuilder.DoorX + 2f, 0f, RoadZ0 - 0.5f));

            // Street lights along both pavements
            for (int k = 0; k < 8; k++)
            {
                float x = -52.5f + k * 15f;
                Props.StreetLight(t, new Vector3(x, 0f, RoadZ1 + 0.4f), 180f);
                Props.StreetLight(t, new Vector3(x + 7.5f, 0f, RoadZ0 - 0.4f), 0f);
            }

            // Trees along the north pavement
            for (float x = -56f; x <= 56f; x += 8f)
                if (Mathf.Abs(x - OfficeBuilder.DoorX) > 4f)
                    Props.Tree(t, new Vector3(x, 0f, -12.4f), 0.9f, rng);

            // Benches and bins in front of the office
            foreach (float x in new[] { -9f, -2f, 10f })
            {
                Props.Bench(t, new Vector3(x, 0f, -10.3f), 180f);
                Props.Bin(t, new Vector3(x + 1.4f, 0f, -10.2f), new Color(0.15f, 0.3f, 0.2f));
            }

            BusStop(t, new Vector3(-8f, 0f, RoadZ0 - 1.5f));

            // Cars on the road
            Props.Car(t, new Vector3(-31f, RoadY, -16f), 90f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(-62f, RoadY, -16f), 90f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(46f, RoadY, -20f), -90f, Props.RandomCarColor(rng));
            Props.Car(t, new Vector3(72f, RoadY, -20f), -90f, Props.RandomCarColor(rng));

            // Park behind the office
            for (int i = 0; i < 6; i++)
                Props.Bench(t, new Vector3(-1.1f, -0.15f, 16f + i * 7f), -90f);

            ScatterTrees(t, rng);
            Skyline(t, rng);
        }

        static void CrossingBeacon(Transform parent, Vector3 pos)
        {
            var g = Group(parent, "CrossingBeacon", pos);
            Cyl(g, "Pole", new Vector3(0f, 1.3f, 0f), 0.1f, 2.6f, Palette.Get("PoleStripe", new Color(0.9f, 0.9f, 0.9f), 0.4f));
            Ball(g, "Globe", new Vector3(0f, 2.75f, 0f), Vector3.one * 0.32f, Palette.Emissive("Beacon", new Color(1f, 0.6f, 0.05f), 1.8f), false);
        }

        static void BusStop(Transform parent, Vector3 pos)
        {
            var frame = Palette.Get("PoleGrey", new Color(0.35f, 0.37f, 0.4f), 0.5f, 0.6f);
            var glass = Palette.Transparent("Glass", new Color(0.75f, 0.88f, 0.95f, 0.18f));
            var g = Group(parent, "BusStop", pos);
            var back = Box(g, "BackPanel", new Vector3(0f, 1.25f, -1.2f), new Vector3(4f, 2.3f, 0.05f), glass);
            back.layer = 2;
            Box(g, "Roof", new Vector3(0f, 2.5f, -0.65f), new Vector3(4.2f, 0.1f, 1.3f), frame, false);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(g, "Post", new Vector3(2f * s, 1.25f, -1.2f), new Vector3(0.08f, 2.5f, 0.08f), frame);
                Box(g, "Post", new Vector3(2f * s, 1.25f, -0.1f), new Vector3(0.08f, 2.5f, 0.08f), frame);
            }
            Props.Bench(g, new Vector3(0f, 0f, -0.85f), 0f);
            Box(g, "Sign", new Vector3(0f, 2.5f, -0.0f), new Vector3(1.6f, 0.3f, 0.06f), Palette.Get("BusRed", new Color(0.7f, 0.1f, 0.1f), 0.4f), false);
            Label(g, "SignText", "BUS STOP", new Vector3(0f, 2.5f, 0.04f), 180f, 0.035f, Color.white);
        }

        static void ScatterTrees(Transform parent, System.Random rng)
        {
            var t = Group(parent, "Trees");
            int placed = 0, attempts = 0;
            var spots = new List<Vector2>();
            while (placed < 80 && attempts < 2000)
            {
                attempts++;
                var p = new Vector2((float)rng.NextDouble() * 180f - 90f, (float)rng.NextDouble() * 150f - 90f);
                bool blocked = false;
                foreach (var r in Keepouts)
                    if (r.Contains(p)) { blocked = true; break; }
                if (!blocked && Mathf.Abs(p.x + 3f) < 3f && p.y > 9f) blocked = true; // keep the park path clear
                if (!blocked)
                    foreach (var s in spots)
                        if ((s - p).sqrMagnitude < 25f) { blocked = true; break; }
                if (blocked) continue;
                spots.Add(p);
                Props.Tree(t, new Vector3(p.x, -0.15f, p.y), 0.8f + (float)rng.NextDouble() * 0.6f, rng);
                placed++;
            }
        }

        /// <summary>Simple blocks on the horizon so the town doesn't end in empty grass.</summary>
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

            for (float x = -100f; x <= 100f; x += 25f) Block(new Vector3(x, 0f, 80f));
            for (float x = -100f; x <= 100f; x += 25f) Block(new Vector3(x, 0f, -105f));
            for (float z = -75f; z <= 55f; z += 26f) { Block(new Vector3(-110f, 0f, z)); Block(new Vector3(110f, 0f, z)); }
        }
    }
}
