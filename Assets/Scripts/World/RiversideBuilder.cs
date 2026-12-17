using UnityEngine;
using static OfficeSupply.Shapes;
using P = OfficeSupply.TownPlan;

namespace OfficeSupply
{
    /// <summary>
    /// The riverside north of the shopping centre (world coordinates from <see cref="TownPlan"/>): the river along
    /// North Road with stone copings and railings (and an invisible wall so nobody walks in), benches and lamps along the
    /// riverside walk, formal gardens of hedged beds, and the riverside car park.
    /// </summary>
    public static class RiversideBuilder
    {
        const float WaterTop = -0.08f;
        static Material stone, rail, hedge, lawn, soil, paving, lampGlow, wood, steel;

        public static void Build(Transform parent, System.Random rng)
        {
            var t = Group(parent, "Riverside");
            stone = Palette.Get("Coping", new Color(0.66f, 0.64f, 0.6f), 0.15f);
            rail = Palette.Get("RailingBlack", new Color(0.08f, 0.09f, 0.1f), 0.5f, 0.6f);
            hedge = Palette.Get("Hedge", new Color(0.13f, 0.3f, 0.12f), 0.08f);
            lawn = Palette.Get("Lawn", new Color(0.33f, 0.55f, 0.22f), 0.08f);
            soil = Palette.Get("Soil", new Color(0.25f, 0.17f, 0.1f), 0.1f);
            paving = Palette.Get("GardenGravel", new Color(0.8f, 0.75f, 0.65f), 0.15f);
            lampGlow = Palette.Emissive("GardenLamp", new Color(1f, 0.88f, 0.6f), 1.5f);
            wood = Palette.Get("ShopWood", new Color(0.55f, 0.38f, 0.22f), 0.4f);
            steel = Palette.Get("Steel", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.9f);

            River(Group(t, "River"), rng);
            RiversideWalk(Group(t, "Riverside Walk"));
            Gardens(Group(t, "Gardens"), rng);
            CarPark(Group(t, "Riverside Car Park"), rng);
        }

        // ------------------------------------------------------------------ river
        static void River(Transform t, System.Random rng)
        {
            float x0 = P.RiverX0, x1 = P.EastEdge, z0 = P.RiverZ0, z1 = P.RiverZ1;
            float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f, len = x1 - x0;
            var water = Palette.Get("RiverWater", new Color(0.14f, 0.3f, 0.36f), 0.95f);
            NoShadows(Box(t, "Water", new Vector3(cx, WaterTop - 0.05f, cz), new Vector3(len, 0.1f, z1 - z0), water));

            // Stone copings on both banks and across the west end, railings on top
            foreach (float z in new[] { z0 + 0.2f, z1 - 0.2f })
            {
                Box(t, "Coping", new Vector3(cx, 0.15f, z), new Vector3(len, 0.3f, 0.4f), stone);
                Railing(t, new Vector3(x0, 0.3f, z), new Vector3(x1, 0.3f, z));
            }
            Box(t, "Coping", new Vector3(x0 + 0.2f, 0.15f, cz), new Vector3(0.4f, 0.3f, z1 - z0), stone);
            Railing(t, new Vector3(x0 + 0.2f, 0.3f, z0 + 0.2f), new Vector3(x0 + 0.2f, 0.3f, z1 - 0.2f));

            // Invisible walls along the railings so the player stays out of the water
            foreach (float z in new[] { z0 + 0.2f, z1 - 0.2f })
                Blocker(t, new Vector3(cx, 1.5f, z), new Vector3(len, 3f, 0.4f));
            Blocker(t, new Vector3(x0 + 0.2f, 1.5f, cz), new Vector3(0.4f, 3f, z1 - z0));

            // A few ducks
            var white = Palette.Get("DuckWhite", new Color(0.95f, 0.95f, 0.93f), 0.3f);
            var brown = Palette.Get("DuckBrown", new Color(0.45f, 0.32f, 0.2f), 0.3f);
            var beak = Palette.Get("DuckBeak", new Color(1f, 0.6f, 0.1f), 0.3f);
            for (int i = 0; i < 5; i++)
            {
                var d = Group(t, "Duck", new Vector3(x0 + 8f + (float)rng.NextDouble() * (len - 16f), WaterTop, z0 + 1.2f + (float)rng.NextDouble() * (z1 - z0 - 2.4f)),
                    (float)rng.NextDouble() * 360f);
                var body = i % 2 == 0 ? white : brown;
                Ball(d, "Body", new Vector3(0f, 0.08f, 0f), new Vector3(0.28f, 0.2f, 0.42f), body, false);
                Ball(d, "Head", new Vector3(0f, 0.28f, 0.18f), new Vector3(0.15f, 0.15f, 0.15f), body, false);
                Box(d, "Beak", new Vector3(0f, 0.27f, 0.28f), new Vector3(0.06f, 0.03f, 0.1f), beak, false);
            }
        }

        /// <summary>Black railing between two points along X or Z: posts every 2 m, two rails.</summary>
        static void Railing(Transform t, Vector3 a, Vector3 b)
        {
            var d = b - a;
            float len = d.magnitude;
            bool alongX = Mathf.Abs(d.x) > Mathf.Abs(d.z);
            var mid = (a + b) / 2f;
            var size = alongX ? new Vector3(len, 0.05f, 0.05f) : new Vector3(0.05f, 0.05f, len);
            Box(t, "Rail", mid + new Vector3(0f, 1.0f, 0f), size, rail, false);
            Box(t, "Rail", mid + new Vector3(0f, 0.5f, 0f), size, rail, false);
            int posts = Mathf.Max(1, Mathf.CeilToInt(len / 2f));
            for (int i = 0; i <= posts; i++)
                Box(t, "RailPost", a + d * ((float)i / posts) + new Vector3(0f, 0.52f, 0f), new Vector3(0.06f, 1.04f, 0.06f), rail, false);
        }

        static void Blocker(Transform t, Vector3 pos, Vector3 size)
        {
            var go = new GameObject("Blocker");
            go.transform.SetParent(t, false);
            go.transform.localPosition = pos;
            go.AddComponent<BoxCollider>().size = size;
            go.layer = 2;
        }

        // ------------------------------------------------------------------ walk
        static void RiversideWalk(Transform t)
        {
            float z = (P.GardenZ1 + P.RiverZ0) / 2f;
            for (float x = P.MallX0 + 6f; x < P.EastEdge - 3f; x += 12f)
            {
                Props.Bench(t, new Vector3(x, 0f, z + 0.3f), 0f);              // looking out over the river
                Lamp(t, new Vector3(x + 6f, 0f, P.GardenZ1 + 0.25f));
            }
        }

        static void Lamp(Transform t, Vector3 at)
        {
            Cyl(t, "LampPost", at + new Vector3(0f, 1.6f, 0f), 0.1f, 3.2f, rail, false);
            Box(t, "LampHead", at + new Vector3(0f, 3.3f, 0f), new Vector3(0.3f, 0.2f, 0.3f), rail, false);
            NoShadows(Ball(t, "LampGlobe", at + new Vector3(0f, 3.1f, 0f), Vector3.one * 0.3f, lampGlow, false));
        }

        // ------------------------------------------------------------------ gardens
        static void Gardens(Transform t, System.Random rng)
        {
            float x0 = P.GardenX0, x1 = P.GardenX1, z0 = P.GardenZ0, z1 = P.GardenZ1;
            Box(t, "Gravel", new Vector3((x0 + x1) / 2f, -0.075f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.15f, z1 - z0), paving);

            Color[] flowerColours =
            {
                new Color(0.9f, 0.2f, 0.3f), new Color(1f, 0.8f, 0.2f), new Color(0.7f, 0.4f, 0.9f),
                new Color(1f, 0.55f, 0.75f), new Color(0.98f, 0.98f, 0.95f),
            };
            for (int c = 0; c < 4; c++)
                for (int r = 0; r < 2; r++)
                {
                    var (bx0, bx1, bz0, bz1) = P.GardenBed(c, r);
                    float bcx = (bx0 + bx1) / 2f, bcz = (bz0 + bz1) / 2f, bw = bx1 - bx0, bd = bz1 - bz0;
                    var bed = Group(t, "Bed", new Vector3(bcx, 0f, bcz));
                    // Low clipped hedge round the bed
                    Box(bed, "Hedge", new Vector3(0f, 0.35f, -bd / 2f + 0.2f), new Vector3(bw, 0.7f, 0.4f), hedge);
                    Box(bed, "Hedge", new Vector3(0f, 0.35f, bd / 2f - 0.2f), new Vector3(bw, 0.7f, 0.4f), hedge);
                    Box(bed, "Hedge", new Vector3(-bw / 2f + 0.2f, 0.35f, 0f), new Vector3(0.4f, 0.7f, bd - 0.8f), hedge);
                    Box(bed, "Hedge", new Vector3(bw / 2f - 0.2f, 0.35f, 0f), new Vector3(0.4f, 0.7f, bd - 0.8f), hedge);
                    // Topiary balls on the corners
                    foreach (float sx in new[] { -1f, 1f })
                        foreach (float sz in new[] { -1f, 1f })
                            Ball(bed, "Topiary", new Vector3(sx * (bw / 2f - 0.2f), 0.95f, sz * (bd / 2f - 0.2f)), Vector3.one * 0.7f, hedge, false);

                    if ((c + r) % 2 == 0)
                    {
                        Box(bed, "Lawn", new Vector3(0f, 0.06f, 0f), new Vector3(bw - 0.8f, 0.12f, bd - 0.8f), lawn, false);
                        Props.Tree(bed, new Vector3(0f, 0.12f, 0f), 1f + (float)rng.NextDouble() * 0.3f, rng);
                    }
                    else
                    {
                        Box(bed, "Soil", new Vector3(0f, 0.06f, 0f), new Vector3(bw - 0.8f, 0.12f, bd - 0.8f), soil, false);
                        int row = 0;
                        for (float fz = -bd / 2f + 0.8f; fz < bd / 2f - 0.6f; fz += 0.55f, row++)
                        {
                            var flower = Palette.Get("Flower" + (row % flowerColours.Length), flowerColours[row % flowerColours.Length], 0.4f);
                            for (float fx = -bw / 2f + 0.8f; fx < bw / 2f - 0.6f; fx += 0.5f)
                                Ball(bed, "Flower", new Vector3(fx + (float)rng.NextDouble() * 0.1f, 0.25f, fz), Vector3.one * 0.28f, flower, false);
                        }
                    }
                }

            // Benches on the paths between the beds, lamps at the junctions
            for (int c = 0; c < 3; c++)
            {
                var (_, ax1, _, _) = P.GardenBed(c, 0);
                var (bx0, _, _, _) = P.GardenBed(c + 1, 0);
                float px = (ax1 + bx0) / 2f;
                var (_, _, _, rz1) = P.GardenBed(c, 0);
                var (_, _, nz0, _) = P.GardenBed(c, 1);
                float pz = (rz1 + nz0) / 2f;
                Lamp(t, new Vector3(px, 0f, pz));
                foreach (int r in new[] { 0, 1 })
                {
                    var (_, _, bz0, bz1) = P.GardenBed(c, r);
                    Props.Bench(t, new Vector3(px - 0.5f, 0f, (bz0 + bz1) / 2f), 90f);
                }
            }
            for (int c = 0; c < 4; c += 3)
            {
                var (bx0, bx1, _, _) = P.GardenBed(c, 0);
                Props.Bin(t, new Vector3((bx0 + bx1) / 2f + 1.5f, 0f, z0 + 0.8f), new Color(0.15f, 0.3f, 0.2f));
            }
            // A sign at the entrance from the garden walk
            var sign = Group(t, "GardenSign", new Vector3(x0 + 1f, 0f, z0 + 0.6f));
            Box(sign, "Post", new Vector3(0f, 0.7f, 0f), new Vector3(0.1f, 1.4f, 0.1f), wood, false);
            Box(sign, "Board", new Vector3(0f, 1.5f, 0f), new Vector3(1.6f, 0.5f, 0.06f), hedge, false);
            Label(sign, "Text", "RIVERSIDE GARDENS", new Vector3(0f, 1.5f, -0.04f), 0f, 0.022f, Color.white);
        }

        // ------------------------------------------------------------------ car park
        static void CarPark(Transform t, System.Random rng)
        {
            float x0 = P.RiverLotX0, x1 = P.RiverLotX1, z0 = P.GardenZ0, z1 = P.GardenZ1;
            int bays = Mathf.FloorToInt((x1 - x0 - 1f) / 2.5f);
            Props.ParkingRow(t, x0 + 0.5f, bays, z0 + 2.5f, 5f, OutsideBuilder.LotY, 180f, 0.6f, rng);
            Props.ParkingRow(t, x0 + 0.5f, bays, z0 + 13.5f, 5f, OutsideBuilder.LotY, 0f, 0.5f, rng);

            // Planting strip along the riverside walk
            var kerb = Palette.Get("Kerb", new Color(0.75f, 0.74f, 0.72f), 0.2f);
            float sz0 = z0 + 16.5f, sz1 = z1 - 0.3f, scz = (sz0 + sz1) / 2f;
            Box(t, "StripKerb", new Vector3((x0 + x1) / 2f, 0.03f, scz), new Vector3(x1 - x0 - 0.6f, 0.18f, sz1 - sz0), kerb);
            Box(t, "Strip", new Vector3((x0 + x1) / 2f, 0.06f, scz), new Vector3(x1 - x0 - 1f, 0.18f, sz1 - sz0 - 0.4f), lawn, false);
            for (float x = x0 + 3f; x < x1 - 2f; x += 6f)
                Props.Tree(t, new Vector3(x, 0.15f, scz), 0.85f, rng);
            foreach (float x in new[] { x0 + 9f, x0 + 27f })
                Props.StreetLight(t, new Vector3(x, 0.15f, scz), 180f);

            // Parking sign by the entrance from the spur road
            var sign = Group(t, "ParkingSign", new Vector3(x1 - 0.4f, 0f, z0 + 10.7f), 90f);
            var blue = Palette.Get("SignBlue", new Color(0.1f, 0.3f, 0.7f), 0.4f);
            Box(sign, "Post", new Vector3(0f, 1.2f, 0f), new Vector3(0.1f, 2.4f, 0.1f), steel, false);
            Box(sign, "Plate", new Vector3(0f, 2.3f, 0.06f), new Vector3(1f, 1f, 0.05f), blue, false);
            Label(sign, "P", "P", new Vector3(0f, 2.35f, 0.1f), 180f, 0.12f, Color.white);
            Label(sign, "Text", "RIVERSIDE", new Vector3(0f, 1.95f, 0.1f), 180f, 0.018f, Color.white);
        }
    }
}
