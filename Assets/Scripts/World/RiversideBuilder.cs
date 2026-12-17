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
            hedge = Palette.Get("Hedge", new Color(0.2f, 0.38f, 0.16f), 0.1f);
            lawn = Palette.Get("Lawn", new Color(0.33f, 0.55f, 0.22f), 0.08f);
            soil = Palette.Get("Soil", new Color(0.25f, 0.17f, 0.1f), 0.1f);
            paving = Palette.Get("GardenGravel", new Color(0.8f, 0.75f, 0.65f), 0.15f);
            lampGlow = Palette.Emissive("GardenLamp", new Color(1f, 0.88f, 0.6f), 1.5f);
            wood = Palette.Get("ShopWood", new Color(0.6f, 0.42f, 0.26f), 0.45f);
            steel = Palette.Get("Steel", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.9f);

            River(Group(t, "River"), rng);
            Bridge(Group(t, "Bridge"));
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
            // (both banks are broken by the bridge)
            foreach (float z in new[] { z0 + 0.2f, z1 - 0.2f })
                foreach (var (a, b) in new[] { (x0, P.BridgeX0), (P.BridgeX1, x1) })
                {
                    Box(t, "Coping", new Vector3((a + b) / 2f, 0.15f, z), new Vector3(b - a, 0.3f, 0.4f), stone);
                    Railing(t, new Vector3(a, 0.3f, z), new Vector3(b, 0.3f, z));
                }
            Box(t, "Coping", new Vector3(x0 + 0.2f, 0.15f, cz), new Vector3(0.4f, 0.3f, z1 - z0), stone);
            Railing(t, new Vector3(x0 + 0.2f, 0.3f, z0 + 0.2f), new Vector3(x0 + 0.2f, 0.3f, z1 - 0.2f));

            // Invisible walls along the railings so the player stays out of the water
            foreach (float z in new[] { z0 + 0.2f, z1 - 0.2f })
                foreach (var (a, b) in new[] { (x0, P.BridgeX0), (P.BridgeX1, x1) })
                    Blocker(t, new Vector3((a + b) / 2f, 1.5f, z), new Vector3(b - a, 3f, 0.4f));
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
        // ------------------------------------------------------------------ bridge
        /// <summary>Height of the bridge's road surface at z: level with the road at both ends, humped over the river.</summary>
        public static float BridgeY(float z)
        {
            float f = Mathf.Clamp01((z - P.BridgeZ0) / (P.NrS - P.BridgeZ0));
            return OutsideBuilder.RoadY + P.BridgeRise * Mathf.Sin(f * Mathf.PI);
        }

        /// <summary>
        /// East Road's humped bridge from the Office Lane side to North Road: an asphalt deck between raised footways,
        /// stone parapets and fascias over the water, and steps up from the riverside walk on both sides.
        /// </summary>
        static void Bridge(Transform t)
        {
            var asphalt = Palette.Get("Asphalt", new Color(0.17f, 0.17f, 0.19f), 0.3f);
            var pavement = Palette.Get("Pavement", new Color(0.68f, 0.67f, 0.64f), 0.2f);
            var paving = Palette.Get("PathPaving", new Color(0.72f, 0.58f, 0.46f), 0.2f);
            var paint = Palette.Get("LinePaint", new Color(0.95f, 0.95f, 0.92f), 0.3f);
            float z0 = P.BridgeZ0, z1 = P.NrS, x0 = P.BridgeX0, x1 = P.BridgeX1;
            float rw = P.SpurE - P.SpurW, fw = P.SpurW - x0;
            const float kerb = 0.12f;

            int n = Mathf.CeilToInt(z1 - z0);
            for (int i = 0; i < n; i++)
            {
                float za = z0 + (z1 - z0) * i / n, zb = z0 + (z1 - z0) * (i + 1) / n, zc = (za + zb) / 2f;
                float ya = BridgeY(za), yb = BridgeY(zb), yc = (ya + yb) / 2f, run = zb - za;
                float seg = Mathf.Sqrt(run * run + (yb - ya) * (yb - ya)) + 0.06f;
                var tilt = Quaternion.Euler(-Mathf.Atan2(yb - ya, run) * Mathf.Rad2Deg, 0f, 0f);
                bool overWater = zc > P.RiverZ0 - 0.2f && zc < P.RiverZ1 + 0.2f;

                // Deck, footways with their kerbs, and a filling down to the ground on land
                Box(t, "Deck", new Vector3(P.SpurX, yc - 0.15f, zc), new Vector3(rw, 0.3f, seg), asphalt, true, tilt);
                foreach (float fx in new[] { x0 + fw / 2f, x1 - fw / 2f })
                    Box(t, "Footway", new Vector3(fx, yc + kerb - 0.2f, zc), new Vector3(fw, 0.4f, seg), pavement, true, tilt);
                if (i % 3 == 0)
                    Box(t, "CentreDash", new Vector3(P.SpurX, yc + 0.006f, zc), new Vector3(0.15f, 0.01f, Mathf.Min(1.4f, seg)), paint, false, tilt);
                float low = Mathf.Min(ya, yb) - 0.25f;
                if (overWater)
                {
                    // Stone fascia on each side, hanging down towards the water like the face of a shallow arch
                    float fTop = Mathf.Min(ya, yb) + kerb, fBottom = WaterTop - 0.02f;
                    foreach (float sx in new[] { x0 + 0.15f, x1 - 0.15f })
                        Box(t, "Fascia", new Vector3(sx, (fTop + fBottom) / 2f, zc), new Vector3(0.3f, fTop - fBottom, run + 0.02f), stone, false);
                    Box(t, "Soffit", new Vector3(P.SpurX, low - 0.05f, zc), new Vector3(x1 - x0 - 0.4f, 0.1f, run + 0.02f), stone, false);
                }
                else if (low > -0.2f)
                    Box(t, "Fill", new Vector3(P.SpurX, (low - 0.2f) / 2f, zc), new Vector3(x1 - x0, low + 0.2f, run + 0.02f), stone, false);

                // Parapets from bank to bank
                if (zc > P.RiverZ0 - 0.5f && zc < P.RiverZ1 + 0.5f)
                    foreach (float sx in new[] { x0 + 0.2f, x1 - 0.2f })
                        Box(t, "Parapet", new Vector3(sx, yc + kerb + 0.5f, zc), new Vector3(0.4f, 1f, seg), stone, true, tilt);
            }

            // Pillars at the ends of the parapets, with lamps on the north ones
            foreach (float z in new[] { P.RiverZ0 - 0.6f, P.RiverZ1 + 0.6f })
                foreach (float sx in new[] { x0 + 0.25f, x1 - 0.25f })
                {
                    float y = BridgeY(z) + kerb;
                    Box(t, "Pillar", new Vector3(sx, y + 0.65f, z), new Vector3(0.6f, 1.3f, 0.6f), stone);
                    Box(t, "PillarCap", new Vector3(sx, y + 1.35f, z), new Vector3(0.75f, 0.12f, 0.75f), stone, false);
                    if (z > P.RiverZ1)
                        Lamp(t, new Vector3(sx, y - 0.2f, z));
                }

            // Steps up from the riverside walk to the footways
            float walkZ0 = P.GardenZ1, walkZ1 = P.RiverZ0, top = BridgeY((walkZ0 + walkZ1) / 2f) + kerb;
            const int steps = 3;
            for (int k = 1; k <= steps; k++)
            {
                float h = top * k / steps, depth = (steps + 1 - k) * 0.8f;
                Box(t, "Step", new Vector3(x0 - depth / 2f, h / 2f, (walkZ0 + walkZ1) / 2f), new Vector3(depth, h, walkZ1 - walkZ0), paving);
                Box(t, "Step", new Vector3(x1 + depth / 2f, h / 2f, (walkZ0 + walkZ1) / 2f), new Vector3(depth, h, walkZ1 - walkZ0), paving);
            }
        }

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
                if (x > P.BridgeX0 - 4f && x < P.BridgeX1 + 4f) continue;       // the bridge and its steps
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
