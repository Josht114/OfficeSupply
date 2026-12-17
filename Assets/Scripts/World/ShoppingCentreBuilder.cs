using System.Collections.Generic;
using UnityEngine;
using static OfficeSupply.Shapes;
using P = OfficeSupply.TownPlan;

namespace OfficeSupply
{
    /// <summary>
    /// "The Riverside Centre": a long shopping centre between Main Road and the supermarket (world coordinates from
    /// <see cref="TownPlan"/>). A covered concourse runs its length under a glass barrel-vault roof, with shop units
    /// either side. Doors at the south end (by the roundabout), the north end (onto the riverside walk) and the west
    /// side (opposite the Main Road crossing).
    /// </summary>
    public static class ShoppingCentreBuilder
    {
        const float UnitH = 4.5f, WallH = 9f, Wall = 0.3f, UnitDepth = 5.2f, DoorW = 4f, SideDoorHalf = 2f;

        static readonly (string name, Color colour)[] Stores =
        {
            ("FASHION", new Color(0.12f, 0.12f, 0.14f)), ("SHOES", new Color(0.55f, 0.2f, 0.15f)),
            ("PHONES", new Color(0.1f, 0.35f, 0.7f)), ("JEWELLERY", new Color(0.6f, 0.5f, 0.2f)),
            ("TOYS", new Color(0.85f, 0.25f, 0.2f)), ("SPORTS", new Color(0.1f, 0.45f, 0.3f)),
            ("HOMEWARE", new Color(0.5f, 0.4f, 0.32f)), ("BEAUTY", new Color(0.8f, 0.4f, 0.6f)),
            ("CARDS & GIFTS", new Color(0.7f, 0.15f, 0.35f)), ("GAMES", new Color(0.35f, 0.15f, 0.55f)),
            ("OPTICIANS", new Color(0.15f, 0.4f, 0.55f)), ("KIDSWEAR", new Color(0.95f, 0.6f, 0.15f)),
            ("BAGS", new Color(0.3f, 0.22f, 0.18f)), ("MUSIC", new Color(0.2f, 0.2f, 0.25f)),
            ("JUICE BAR", new Color(0.4f, 0.7f, 0.2f)), ("GADGETS", new Color(0.25f, 0.3f, 0.35f)),
        };

        static Material clad, stone, tile, glass, roofGlass, steel, white, dark, plantGreen, soil, bench;

        public static void Build(Transform parent, System.Random rng)
        {
            var t = Group(parent, "The Riverside Centre");
            clad = Palette.Get("Mall_Cladding", new Color(0.78f, 0.76f, 0.72f), 0.25f);
            stone = Palette.Get("Mall_Stone", new Color(0.55f, 0.52f, 0.48f), 0.2f);
            tile = Palette.Get("Mall_Floor", new Color(0.86f, 0.85f, 0.82f), 0.8f);
            glass = Palette.Transparent("Glass", new Color(0.75f, 0.88f, 0.95f, 0.18f));
            roofGlass = Palette.Transparent("Mall_RoofGlass", new Color(0.45f, 0.68f, 0.9f, 0.35f));
            steel = Palette.Get("Steel", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.9f);
            white = Palette.Get("White", new Color(0.93f, 0.93f, 0.92f), 0.5f);
            dark = Palette.Get("Mall_Dark", new Color(0.16f, 0.17f, 0.19f), 0.4f);
            plantGreen = Palette.Get("PlantGreen", new Color(0.2f, 0.5f, 0.22f), 0.3f);
            soil = Palette.Get("Soil", new Color(0.25f, 0.17f, 0.1f), 0.1f);
            bench = Palette.Get("ShopWood", new Color(0.6f, 0.42f, 0.26f), 0.45f);

            float x0 = P.MallX0, x1 = P.MallX1, z0 = P.MallZ0, z1 = P.MallZ1;
            float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f, len = z1 - z0;
            float hallX0 = x0 + Wall + UnitDepth, hallX1 = x1 - Wall - UnitDepth;   // the concourse
            float hallW = hallX1 - hallX0, hallCx = (hallX0 + hallX1) / 2f;

            // --- Floor and outer walls (end walls and west wall have door openings)
            Box(t, "Floor", new Vector3(cx, -0.075f, cz), new Vector3(x1 - x0, 0.15f, len), tile);
            for (float z = z0 + 3f; z < z1 - 2f; z += 4f)
                Box(t, "FloorBand", new Vector3(hallCx, 0.002f, z), new Vector3(hallW, 0.004f, 0.25f), stone, false);
            Box(t, "Wall_East", new Vector3(x1 - Wall / 2f, WallH / 2f, cz), new Vector3(Wall, WallH, len), clad);
            WallWithDoor(t, "Wall_West", false, x0 + Wall / 2f, z0, z1, P.MallDoorZ, SideDoorHalf);
            foreach (var (z, outward) in new[] { (z0 + Wall / 2f, -1f), (z1 - Wall / 2f, 1f) })
            {
                WallWithDoor(t, "Wall_End", true, z, x0, x1, hallCx, DoorW / 2f);
                Entrance(t, hallCx, z, outward);
            }
            SideEntrance(t, x0, P.MallDoorZ);

            // Bands of stone and dark glazing round the outside
            foreach (float x in new[] { x0 - 0.02f, x1 + 0.02f })
            {
                Box(t, "PlinthBand", new Vector3(x, 0.4f, cz), new Vector3(0.04f, 0.8f, len), stone, false);
                Box(t, "WindowBand", new Vector3(x, 6.6f, cz), new Vector3(0.04f, 1.6f, len - 1f), dark, false);
            }
            NoShadows(Box(t, "Coping", new Vector3(cx, WallH + 0.15f, z0 + 0.15f), new Vector3(x1 - x0 + 0.2f, 0.3f, 0.5f), stone, false));
            NoShadows(Box(t, "Coping", new Vector3(cx, WallH + 0.15f, z1 - 0.15f), new Vector3(x1 - x0 + 0.2f, 0.3f, 0.5f), stone, false));
            foreach (float x in new[] { x0 + 0.15f, x1 - 0.15f })
                NoShadows(Box(t, "Coping", new Vector3(x, WallH + 0.15f, cz), new Vector3(0.5f, 0.3f, len), stone, false));

            // Big name on the west face, over Main Road
            Box(t, "NamePanel", new Vector3(x0 - 0.12f, 7.4f, 8f), new Vector3(0.2f, 1.6f, 18f), dark, false);
            Label(t, "Name", "THE RIVERSIDE CENTRE", new Vector3(x0 - 0.24f, 7.4f, 8f), 90f, 0.14f, Color.white);

            // --- Roofs: flat over the shop units, a glass barrel vault over the concourse
            foreach (var (a, b) in new[] { (x0, hallX0), (hallX1, x1) })
                NoShadows(Box(t, "Roof", new Vector3((a + b) / 2f, WallH, cz), new Vector3(b - a, 0.2f, len), dark));
            BarrelVault(t, hallCx, hallW, z0, z1);

            // --- Upper walls over the shopfronts, facing the concourse (first-floor look)
            foreach (var (x, face) in new[] { (hallX0, 1f), (hallX1, -1f) })
            {
                Box(t, "UpperWall", new Vector3(x - face * 0.15f, (UnitH + WallH) / 2f, cz), new Vector3(0.3f, WallH - UnitH, len - 2f * Wall), white);
                Box(t, "Cornice", new Vector3(x + face * 0.05f, WallH - 0.2f, cz), new Vector3(0.12f, 0.25f, len - 2f * Wall), stone, false);
                Box(t, "UpperGlazing", new Vector3(x + face * 0.01f, UnitH + 2.6f, cz), new Vector3(0.02f, 1.8f, len - 4f), dark, false);
            }

            // --- Shop units down both sides (the west side breaks for the side entrance)
            int store = 0;
            var west = new List<(float a, float b)> { (z0 + Wall, P.MallDoorZ - SideDoorHalf), (P.MallDoorZ + SideDoorHalf, z1 - Wall) };
            var east = new List<(float a, float b)> { (z0 + Wall, z1 - Wall) };
            foreach (var (a, b) in west) Units(t, x0 + Wall, hallX0, a, b, true, ref store, rng);
            foreach (var (a, b) in east) Units(t, hallX1, x1 - Wall, a, b, false, ref store, rng);
            // Side passage to the west door
            Box(t, "PassageCeiling", new Vector3((x0 + hallX0) / 2f, UnitH, P.MallDoorZ), new Vector3(hallX0 - x0, 0.2f, SideDoorHalf * 2f), white, false);
            foreach (float s in new[] { -1f, 1f })
                Box(t, "PassageWall", new Vector3((x0 + hallX0) / 2f, UnitH / 2f, P.MallDoorZ + s * (SideDoorHalf + 0.1f)), new Vector3(hallX0 - x0 - Wall, UnitH, 0.2f), white);

            // --- Concourse furniture: planters with trees, benches, signs, lights
            for (float z = z0 + 9f; z < z1 - 6f; z += 12f)
            {
                Box(t, "Planter", new Vector3(hallCx, 0.3f, z), new Vector3(1.4f, 0.6f, 3f), stone);
                Box(t, "PlanterSoil", new Vector3(hallCx, 0.58f, z), new Vector3(1.2f, 0.06f, 2.8f), soil, false);
                Props.Tree(t, new Vector3(hallCx, 0.6f, z), 0.7f, rng);
                foreach (float s in new[] { -1f, 1f })
                {
                    var b = Group(t, "Bench", new Vector3(hallCx + s * 1.05f, 0f, z), s > 0 ? 90f : -90f);
                    Box(b, "Seat", new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.08f, 0.45f), bench);
                    Box(b, "Leg", new Vector3(-0.9f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.4f), steel, false);
                    Box(b, "Leg", new Vector3(0.9f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.4f), steel, false);
                }
                Props.PointLight(t, new Vector3(hallCx, 7.5f, z + 6f), 16f, 1f, new Color(1f, 0.96f, 0.88f));
            }
            Directory(t, hallCx, z0 + 3.5f, 0f);
            Directory(t, hallCx, z1 - 3.5f, 180f);

            foreach (var r in t.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterial == glass || r.sharedMaterial == roofGlass) r.gameObject.layer = 2;
        }

        /// <summary>A straight wall with a full-height-of-door gap. alongX: the wall runs along X at <paramref name="fixedCoord"/> (z).</summary>
        static void WallWithDoor(Transform t, string name, bool alongX, float fixedCoord, float from, float to, float doorAt, float doorHalf)
        {
            const float doorH = 3f;
            foreach (var (a, b) in new[] { (from, doorAt - doorHalf), (doorAt + doorHalf, to) })
            {
                float mid = (a + b) / 2f, l = b - a;
                Box(t, name, alongX ? new Vector3(mid, WallH / 2f, fixedCoord) : new Vector3(fixedCoord, WallH / 2f, mid),
                    alongX ? new Vector3(l, WallH, Wall) : new Vector3(Wall, WallH, l), clad);
            }
            Box(t, name + "_OverDoor", alongX ? new Vector3(doorAt, (doorH + WallH) / 2f, fixedCoord) : new Vector3(fixedCoord, (doorH + WallH) / 2f, doorAt),
                alongX ? new Vector3(doorHalf * 2f, WallH - doorH, Wall) : new Vector3(Wall, WallH - doorH, doorHalf * 2f), clad);
        }

        /// <summary>End entrance: glass screen over the door, a canopy and the centre's name.</summary>
        static void Entrance(Transform t, float x, float z, float outward)
        {
            var g = Group(t, "Entrance", new Vector3(x, 0f, z), outward > 0 ? 0f : 180f);
            Box(g, "Screen", new Vector3(0f, 6f, Wall / 2f + 0.02f), new Vector3(DoorW + 2f, 5.6f, 0.06f), glass, false).layer = 2;
            foreach (float s in new[] { -1f, 1f })
                Box(g, "Frame", new Vector3(s * (DoorW / 2f + 1f), 6f, Wall / 2f + 0.05f), new Vector3(0.12f, 5.6f, 0.12f), steel, false);
            NoShadows(Box(g, "Canopy", new Vector3(0f, 3.3f, 1.6f), new Vector3(DoorW + 3f, 0.25f, 3f), dark));
            foreach (float s in new[] { -1f, 1f })
                Cyl(g, "CanopyPost", new Vector3(s * (DoorW / 2f + 1.2f), 1.6f, 2.9f), 0.15f, 3.2f, steel);
            Label(g, "Name", "THE RIVERSIDE CENTRE", new Vector3(0f, 3.62f, 3.12f), 180f, 0.045f, Color.white);
            Box(g, "Mat", new Vector3(0f, 0.005f, -1.5f), new Vector3(DoorW, 0.01f, 2.5f), dark, false);
        }

        static void SideEntrance(Transform t, float x0, float z)
        {
            var g = Group(t, "SideEntrance", new Vector3(x0, 0f, z), -90f);
            NoShadows(Box(g, "Canopy", new Vector3(0f, 3.3f, 0.8f), new Vector3(SideDoorHalf * 2f + 1.5f, 0.2f, 1.6f), dark));
            Label(g, "Sign", "ENTRANCE", new Vector3(0f, 3.62f, 0.6f), 180f, 0.03f, Color.white);
            Box(g, "SignPanel", new Vector3(0f, 3.62f, 0.5f), new Vector3(SideDoorHalf * 2f, 0.4f, 0.1f), steel, false);
        }

        /// <summary>A run of shop units between <paramref name="za"/> and <paramref name="zb"/>; shopfronts face the concourse.</summary>
        static void Units(Transform t, float xa, float xb, float za, float zb, bool westSide, ref int store, System.Random rng)
        {
            float span = zb - za;
            int count = Mathf.Max(1, Mathf.RoundToInt(span / 7.5f));
            float unitLen = span / count;
            float front = westSide ? xb : xa, back = westSide ? xa : xb, face = westSide ? 1f : -1f;
            for (int i = 0; i < count; i++)
            {
                float a = za + i * unitLen, b = a + unitLen, mid = (a + b) / 2f;
                var (name, colour) = Stores[store % Stores.Length];
                store++;
                var accent = Palette.Get("MallStore_" + name.Replace(" ", "").Replace("&", ""), colour, 0.45f);

                if (i > 0) Box(t, "PartyWall", new Vector3((xa + xb) / 2f, UnitH / 2f, a), new Vector3(xb - xa, UnitH, 0.2f), white);
                Box(t, "UnitCeiling", new Vector3((xa + xb) / 2f, UnitH, mid), new Vector3(xb - xa, 0.2f, unitLen), white, false);

                // Shopfront: glass either side of a door, fascia with the shop's name
                var g = Group(t, "Unit " + name, new Vector3(front, 0f, mid), westSide ? 90f : -90f);
                float half = unitLen / 2f - 0.1f;
                const float doorHalf = 0.9f, glassTop = 3.3f;
                foreach (var (p0, p1) in new[] { (-half, -doorHalf), (doorHalf, half) })
                {
                    Box(g, "Glass", new Vector3((p0 + p1) / 2f, glassTop / 2f, 0f), new Vector3(p1 - p0, glassTop, 0.04f), glass).layer = 2;
                    Box(g, "Mullion", new Vector3(p0, glassTop / 2f, 0f), new Vector3(0.08f, glassTop, 0.1f), steel, false);
                }
                Box(g, "Fascia", new Vector3(0f, (glassTop + UnitH) / 2f, 0.05f), new Vector3(unitLen - 0.2f, UnitH - glassTop, 0.15f), accent);
                Label(g, "Name", name, new Vector3(0f, (glassTop + UnitH) / 2f, 0.14f), 180f,
                    Mathf.Min(0.07f, (unitLen - 1.5f) / (name.Length * 6.4f)), Color.white);

                // Inside: display tables and wall racks in the shop's colour
                var inside = Group(t, "Fitout " + name, new Vector3((xa + xb) / 2f, 0f, mid), westSide ? 90f : -90f);
                float depth = xb - xa;
                Box(inside, "BackRack", new Vector3(0f, 1.1f, -depth / 2f + 0.35f), new Vector3(unitLen - 1f, 2.2f, 0.5f), accent);
                for (int s = 0; s < 3; s++)
                {
                    int n = rng.Next(10);
                    Box(inside, "Stock", new Vector3(0f, 0.5f + s * 0.6f, -depth / 2f + 0.62f), new Vector3(unitLen - 1.4f, 0.3f, 0.06f),
                        Palette.Get("Product" + n, Color.HSVToRGB(n / 10f, 0.65f, 0.9f), 0.45f), false);
                }
                Box(inside, "Table", new Vector3(-unitLen / 4f, 0.45f, 0f), new Vector3(1.4f, 0.9f, 1f), white);
                Box(inside, "Table", new Vector3(unitLen / 4f, 0.45f, 0f), new Vector3(1.4f, 0.9f, 1f), white);
                Box(inside, "Counter", new Vector3(unitLen / 2f - 1.1f, 0.5f, -depth / 2f + 1.6f), new Vector3(1.2f, 1f, 0.6f), accent);
                Props.PointLight(inside, new Vector3(0f, 4f, 0f), 7f, 0.6f, new Color(1f, 0.95f, 0.85f));
            }
        }

        /// <summary>Glass barrel vault over the concourse: curved glass strips plus steel ribs every 4 m.</summary>
        static void BarrelVault(Transform t, float cx, float width, float z0, float z1)
        {
            const int segs = 10;
            float r = width / 2f + 0.3f, len = z1 - z0, cz = (z0 + z1) / 2f;
            float segLen = Mathf.PI * r / segs + 0.05f;
            for (int i = 0; i < segs; i++)
            {
                float a = Mathf.PI * (i + 0.5f) / segs;              // 0 = east springing, PI = west springing
                var pos = new Vector3(cx + Mathf.Cos(a) * r, WallH + Mathf.Sin(a) * r, cz);
                var rot = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                NoShadows(Box(t, "RoofGlass", pos, new Vector3(segLen, 0.04f, len), roofGlass, false, rot));
                for (float z = z0 + 0.5f; z <= z1 - 0.4f; z += 4f)
                    NoShadows(Box(t, "Rib", pos + new Vector3(0f, 0f, z - cz), new Vector3(segLen, 0.12f, 0.12f), steel, false, rot));
            }
            NoShadows(Box(t, "RidgeBeam", new Vector3(cx, WallH + r + 0.05f, cz), new Vector3(0.15f, 0.15f, len), steel, false));
            foreach (float z in new[] { z0 + 0.15f, z1 - 0.15f })
                NoShadows(Box(t, "Gable", new Vector3(cx, WallH + r / 2f, z), new Vector3(width, r, 0.06f), roofGlass, false));
        }

        static void Directory(Transform t, float x, float z, float yaw)
        {
            var g = Group(t, "Directory", new Vector3(x, 0f, z), yaw);
            Box(g, "Stand", new Vector3(0f, 1.1f, 0f), new Vector3(1.2f, 2.2f, 0.25f), dark);
            Box(g, "Map", new Vector3(0f, 1.4f, 0.13f), new Vector3(1f, 1.2f, 0.01f), white, false);
            Label(g, "Title", "STORE GUIDE", new Vector3(0f, 2.15f, 0.14f), 180f, 0.025f, Color.white);
        }
    }
}
