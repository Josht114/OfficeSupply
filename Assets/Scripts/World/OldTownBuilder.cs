using UnityEngine;
using static OfficeSupply.Shapes;
using P = OfficeSupply.TownPlan;

namespace OfficeSupply
{
    /// <summary>
    /// The walled old town south of the rooftop car park (world coordinates from <see cref="TownPlan"/>):
    /// timber-framed shops with jettied upper floors and steep gables round a cobbled High Street and Market Place,
    /// a stone guildhall with a clock turret, a market cross and stalls, bunting, lanterns, and a crenellated wall
    /// with a towered gate onto Main Road. The houses are not enterable.
    /// </summary>
    public static class OldTownBuilder
    {
        const float GroundH = 3.2f, UpperH = 2.8f, Jetty = 0.45f;
        /// <summary>The garden flower colours, shared with <see cref="RiversideBuilder"/> through the Flower0..4 materials.</summary>
        static readonly Color[] FlowerColours =
        {
            new Color(0.9f, 0.2f, 0.3f), new Color(1f, 0.8f, 0.2f), new Color(0.7f, 0.4f, 0.9f),
            new Color(1f, 0.55f, 0.75f), new Color(0.98f, 0.98f, 0.95f),
        };

        static Material Flower(int i) => Palette.Get("Flower" + i % 5, FlowerColours[i % 5], 0.4f);

        static Material timber, brick, stone, wallStone, tile, slate, glass, shopGlow, white, iron, lantern, gold;

        public static void Build(Transform parent, System.Random rng)
        {
            var t = Group(parent, "Old Town");
            timber = Palette.Get("OT_Timber", new Color(0.13f, 0.09f, 0.07f), 0.25f);
            brick = Palette.Get("OT_Brick", new Color(0.58f, 0.3f, 0.22f), 0.15f);
            stone = Palette.Get("OT_Stone", new Color(0.72f, 0.66f, 0.55f), 0.15f);
            wallStone = Palette.Get("OT_WallStone", new Color(0.6f, 0.56f, 0.48f), 0.1f);
            tile = Palette.Get("OT_RoofTile", new Color(0.47f, 0.23f, 0.15f), 0.2f);
            slate = Palette.Get("OT_RoofSlate", new Color(0.26f, 0.27f, 0.31f), 0.35f);
            glass = Palette.Get("OT_Leaded", new Color(0.1f, 0.13f, 0.16f), 0.9f, 0.3f);
            shopGlow = Palette.Emissive("OT_ShopGlow", new Color(1f, 0.82f, 0.55f), 0.7f);
            white = Palette.Get("White", new Color(0.93f, 0.93f, 0.92f), 0.5f);
            iron = Palette.Get("RailingBlack", new Color(0.08f, 0.09f, 0.1f), 0.5f, 0.6f);
            lantern = Palette.Emissive("OT_Lantern", new Color(1f, 0.78f, 0.45f), 1.6f);
            gold = Palette.Get("OT_Gold", new Color(0.85f, 0.68f, 0.25f), 0.7f, 0.8f);

            int i = 0;
            foreach (var h in P.OldTown) House(Group(t, h.Sign), h, i++, rng);
            Guildhall(Group(t, "Guildhall"), P.Guildhall);
            Walls(Group(t, "Town Wall"));
            Setts(Group(t, "Setts"));
            MarketPlace(Group(t, "Market Place"), rng);
            HighStreet(Group(t, "High Street"));

            // Trees in the corners of the walls
            foreach (var (x, z) in new[] { (-102f, -134f), (-100f, -141f), (-74f, -134f), (-72f, -141f), (-87f, -142f), (-95f, -141.5f), (-79f, -141.5f) })
                Props.Tree(t, new Vector3(x, -0.15f, z), 0.8f + (float)rng.NextDouble() * 0.3f, rng);
        }

        // ------------------------------------------------------------------ houses
        static void House(Transform root, OldHouse h, int index, System.Random rng)
        {
            var p = h.At;
            float W = p.W, D = p.D;
            var t = Group(root, "House", new Vector3(p.X, 0f, p.Z), p.Yaw);
            ColorUtility.TryParseHtmlString(h.Render, out var renderColour);
            var render = Palette.Get("OT_Render_" + h.Render.TrimStart('#'), renderColour, 0.1f);
            var groundMat = index % 3 == 1 ? brick : render;
            var roof = index % 2 == 0 ? tile : slate;
            Color[] paintColours = { new Color(0.1f, 0.25f, 0.18f), new Color(0.12f, 0.16f, 0.32f), new Color(0.42f, 0.08f, 0.1f), new Color(0.1f, 0.1f, 0.1f) };
            var paint = Palette.Get("OT_Paint" + index % paintColours.Length, paintColours[index % paintColours.Length], 0.5f);
            float front = D / 2f, upperFront = front + Jetty, top = GroundH + UpperH;

            // Ground floor and the jettied upper floor
            Box(t, "GroundFloor", new Vector3(0f, GroundH / 2f, 0f), new Vector3(W, GroundH, D), groundMat);
            Box(t, "UpperFloor", new Vector3(0f, GroundH + UpperH / 2f, Jetty / 2f), new Vector3(W, UpperH, D + Jetty), render);
            Box(t, "JettyBeam", new Vector3(0f, GroundH + 0.08f, upperFront + 0.03f), new Vector3(W + 0.06f, 0.18f, 0.1f), timber, false);

            // Shopfront: bow window, door, fascia with the shop's name
            float doorX = W / 2f - 1.3f, winX0 = -W / 2f + 0.5f, winX1 = doorX - 0.8f, winW = winX1 - winX0, winC = (winX0 + winX1) / 2f;
            Box(t, "Riser", new Vector3(winC, 0.35f, front + 0.2f), new Vector3(winW, 0.7f, 0.4f), paint);
            Box(t, "BowGlass", new Vector3(winC, 1.55f, front + 0.2f), new Vector3(winW, 1.7f, 0.38f), shopGlow, false);
            Box(t, "BowTop", new Vector3(winC, 2.45f, front + 0.22f), new Vector3(winW + 0.1f, 0.12f, 0.46f), paint, false);
            for (float gx = winX0; gx <= winX1 + 0.01f; gx += winW / 4f)
                Box(t, "GlazingBar", new Vector3(gx, 1.55f, front + 0.4f), new Vector3(0.05f, 1.7f, 0.03f), white, false);
            Box(t, "GlazingBar", new Vector3(winC, 1.55f, front + 0.4f), new Vector3(winW, 0.05f, 0.03f), white, false);
            Box(t, "Door", new Vector3(doorX, 1.1f, front + 0.03f), new Vector3(1f, 2.2f, 0.06f), paint, false);
            Box(t, "DoorLight", new Vector3(doorX, 2.4f, front + 0.03f), new Vector3(1f, 0.3f, 0.05f), shopGlow, false);
            Ball(t, "DoorKnob", new Vector3(doorX - 0.35f, 1.1f, front + 0.08f), Vector3.one * 0.07f, gold, false);
            Box(t, "Fascia", new Vector3(0f, 2.85f, front + 0.05f), new Vector3(W - 0.3f, 0.5f, 0.1f), paint, false);
            Label(t, "Sign", h.Sign, new Vector3(0f, 2.85f, front + 0.11f), 180f, Mathf.Min(0.05f, (W - 1.2f) / (h.Sign.Length * 6.4f)), gold.color);

            // Timber framing on the upper floor: rails, studs, braces, two leaded windows with flower boxes
            float fz = upperFront + 0.02f;
            Box(t, "Rail", new Vector3(0f, top - 0.1f, fz), new Vector3(W, 0.16f, 0.06f), timber, false);
            Box(t, "Rail", new Vector3(0f, GroundH + UpperH * 0.45f, fz), new Vector3(W, 0.12f, 0.06f), timber, false);
            int studs = Mathf.Max(3, Mathf.RoundToInt(W / 0.9f));
            for (int s = 0; s <= studs; s++)
            {
                float x = -W / 2f + 0.06f + (W - 0.12f) * s / studs;
                Box(t, "Stud", new Vector3(x, GroundH + UpperH / 2f, fz), new Vector3(0.12f, UpperH, 0.06f), timber, false);
            }
            foreach (int e in new[] { -1, 1 })
                Box(t, "Brace", new Vector3(e * (W / 2f - 0.55f), GroundH + UpperH * 0.72f, fz + 0.01f), new Vector3(0.12f, 1.4f, 0.05f), timber, false,
                    Quaternion.Euler(0f, 0f, e * 35f));
            foreach (int e in new[] { -1, 1 })
            {
                float x = e * W / 4.5f;
                Box(t, "WindowFrame", new Vector3(x, GroundH + 1.35f, fz + 0.03f), new Vector3(1.3f, 1.1f, 0.04f), white, false);
                Box(t, "WindowGlass", new Vector3(x, GroundH + 1.35f, fz + 0.06f), new Vector3(1.15f, 0.95f, 0.02f), index % 4 == e + 1 ? shopGlow : glass, false);
                Box(t, "Mullion", new Vector3(x, GroundH + 1.35f, fz + 0.075f), new Vector3(0.04f, 0.95f, 0.02f), white, false);
                Box(t, "FlowerBox", new Vector3(x, GroundH + 0.7f, fz + 0.15f), new Vector3(1.2f, 0.2f, 0.25f), paint, false);
                for (int f = 0; f < 5; f++)
                {
                    var flower = Flower(f + index);
                    Ball(t, "Flower", new Vector3(x - 0.48f + f * 0.24f, GroundH + 0.85f, fz + 0.15f), Vector3.one * 0.2f, flower, false);
                }
            }
            // Studs on the side walls (seen at the ends of a row)
            foreach (int e in new[] { -1, 1 })
                for (float z = -D / 2f + 0.3f; z <= upperFront - 0.2f; z += 1.1f)
                    Box(t, "SideStud", new Vector3(e * (W / 2f + 0.02f), GroundH + UpperH / 2f, z), new Vector3(0.05f, UpperH, 0.12f), timber, false);

            // Steep gable facing the street: a solid stepped gable, two roof slopes over it
            float roofH = W * 0.6f, depth = D + Jetty + 0.5f, zc = Jetty / 2f;
            for (int k = 0; k < 7; k++)
            {
                float frac = (k + 0.5f) / 7f;
                Box(t, "Gable", new Vector3(0f, top + frac * roofH, zc), new Vector3(W * (1f - frac), roofH / 7f, D + Jetty), render, false);
            }
            Box(t, "KingPost", new Vector3(0f, top + roofH * 0.4f, upperFront + 0.03f), new Vector3(0.12f, roofH * 0.8f, 0.05f), timber, false);
            Box(t, "Collar", new Vector3(0f, top + roofH * 0.4f, upperFront + 0.03f), new Vector3(W * 0.6f, 0.12f, 0.05f), timber, false);
            float half = W / 2f + 0.3f, slope = Mathf.Sqrt(half * half + roofH * roofH), angle = Mathf.Atan2(roofH, half) * Mathf.Rad2Deg;
            foreach (int e in new[] { -1, 1 })
                NoShadows(Box(t, "Roof", new Vector3(e * W / 4f, top + roofH / 2f + 0.08f, zc), new Vector3(slope, 0.16f, depth), roof, false,
                    Quaternion.Euler(0f, 0f, -e * angle)));
            Box(t, "Ridge", new Vector3(0f, top + roofH + 0.1f, zc), new Vector3(0.25f, 0.18f, depth), roof, false);
            Box(t, "Chimney", new Vector3(-W / 2f + 0.8f, top + roofH * 0.7f, -D / 2f + 1f), new Vector3(0.8f, roofH * 1.1f, 0.8f), brick, false);

            // Hanging sign on an iron bracket by the door
            var sign = Group(t, "HangingSign", new Vector3(W / 2f - 0.15f, GroundH - 0.1f, front));
            Box(sign, "Bracket", new Vector3(0f, 0f, 0.5f), new Vector3(0.05f, 0.05f, 1f), iron, false);
            Box(sign, "Board", new Vector3(0f, -0.4f, 0.65f), new Vector3(0.05f, 0.55f, 0.7f), paint, false);
            string shortName = h.Sign.Split(' ')[h.Sign.Split(' ').Length - 1];
            Label(sign, "SignText", shortName, new Vector3(0.03f, -0.4f, 0.65f), -90f, Mathf.Min(0.03f, 0.55f / (shortName.Length * 6.4f)), gold.color);
            Label(sign, "SignText", shortName, new Vector3(-0.03f, -0.4f, 0.65f), 90f, Mathf.Min(0.03f, 0.55f / (shortName.Length * 6.4f)), gold.color);
        }

        // ------------------------------------------------------------------ guildhall
        static void Guildhall(Transform root, Placement p)
        {
            float W = p.W, D = p.D;
            var t = Group(root, "Hall", new Vector3(p.X, 0f, p.Z), p.Yaw);
            var render = Palette.Get("OT_Render_F4E9D8", new Color(0.957f, 0.914f, 0.847f), 0.1f);
            float front = D / 2f, gH = 4f, uH = 3.4f, top = gH + uH;

            // Stone ground floor with a big arched doorway and tall windows
            Box(t, "GroundFloor", new Vector3(0f, gH / 2f, 0f), new Vector3(W, gH, D), stone);
            Box(t, "Door", new Vector3(0f, 1.4f, front + 0.03f), new Vector3(1.8f, 2.8f, 0.06f), timber, false);
            Cyl(t, "DoorArch", new Vector3(0f, 2.8f, front + 0.02f), 1.8f, 0.06f, timber, false, Quaternion.Euler(90f, 0f, 0f));
            Box(t, "Plaque", new Vector3(0f, 3.6f, front + 0.05f), new Vector3(3.4f, 0.5f, 0.1f), wallStone, false);
            Label(t, "Name", "GUILDHALL", new Vector3(0f, 3.6f, front + 0.11f), 180f, 0.05f, new Color(0.25f, 0.2f, 0.15f));
            foreach (float x in new[] { -5.5f, -3f, 3f, 5.5f })
            {
                Box(t, "TallWindow", new Vector3(x, 1.9f, front + 0.03f), new Vector3(1f, 2.4f, 0.05f), glass, false);
                Cyl(t, "WindowArch", new Vector3(x, 3.1f, front + 0.03f), 1f, 0.05f, glass, false, Quaternion.Euler(90f, 0f, 0f));
            }

            // Timber-framed upper floor
            Box(t, "UpperFloor", new Vector3(0f, gH + uH / 2f, Jetty / 2f), new Vector3(W, uH, D + Jetty), render);
            float fz = front + Jetty + 0.02f;
            Box(t, "Rail", new Vector3(0f, gH + 0.08f, fz), new Vector3(W, 0.18f, 0.06f), timber, false);
            Box(t, "Rail", new Vector3(0f, top - 0.1f, fz), new Vector3(W, 0.16f, 0.06f), timber, false);
            for (float x = -W / 2f + 0.06f; x <= W / 2f; x += 1f)
                Box(t, "Stud", new Vector3(x, gH + uH / 2f, fz), new Vector3(0.12f, uH, 0.06f), timber, false);
            for (int k = 0; k < 4; k++)
            {
                float x = -W / 2f + W * (k + 0.5f) / 4f;
                Box(t, "WindowFrame", new Vector3(x, gH + 1.7f, fz + 0.03f), new Vector3(1.6f, 1.4f, 0.04f), white, false);
                Box(t, "WindowGlass", new Vector3(x, gH + 1.7f, fz + 0.06f), new Vector3(1.45f, 1.25f, 0.02f), glass, false);
            }

            // Roof with its ridge along the front, gable ends at the sides, and a clock turret on top
            float roofH = (D + Jetty) * 0.55f, depth = D + Jetty, zc = Jetty / 2f;
            for (int k = 0; k < 7; k++)
            {
                float frac = (k + 0.5f) / 7f;
                Box(t, "Gable", new Vector3(0f, top + frac * roofH, zc), new Vector3(W, roofH / 7f, depth * (1f - frac)), render, false);
            }
            float half = depth / 2f + 0.3f, slope = Mathf.Sqrt(half * half + roofH * roofH), angle = Mathf.Atan2(roofH, half) * Mathf.Rad2Deg;
            foreach (int e in new[] { -1, 1 })
                NoShadows(Box(t, "Roof", new Vector3(0f, top + roofH / 2f + 0.08f, zc + e * depth / 4f), new Vector3(W + 0.6f, 0.16f, slope), slate, false,
                    Quaternion.Euler(e * angle, 0f, 0f)));

            var turret = Group(t, "ClockTurret", new Vector3(0f, top + roofH - 0.3f, zc));
            Box(turret, "Turret", new Vector3(0f, 1.4f, 0f), new Vector3(2.2f, 2.8f, 2.2f), render);
            foreach (int e in new[] { -1, 1 })
            {
                float z = e * 1.12f;
                Cyl(turret, "ClockFace", new Vector3(0f, 1.7f, z), 1.5f, 0.04f, white, false, Quaternion.Euler(90f, 0f, 0f));
                Cyl(turret, "ClockRim", new Vector3(0f, 1.7f, z - e * 0.01f), 1.65f, 0.03f, gold, false, Quaternion.Euler(90f, 0f, 0f));
                Box(turret, "HourHand", new Vector3(0.18f, 1.82f, z + e * 0.03f), new Vector3(0.06f, 0.45f, 0.02f), iron, false, Quaternion.Euler(0f, 0f, -55f));
                Box(turret, "MinuteHand", new Vector3(0f, 2.02f, z + e * 0.04f), new Vector3(0.05f, 0.62f, 0.02f), iron, false);
            }
            for (int k = 0; k < 5; k++)
            {
                float s = 2.6f * (1f - k / 5f);
                Box(turret, "Cap", new Vector3(0f, 2.95f + k * 0.35f, 0f), new Vector3(s, 0.35f, s), slate, false);
            }
            Cyl(turret, "Spike", new Vector3(0f, 5.2f, 0f), 0.06f, 1.2f, gold, false);
            Box(turret, "Vane", new Vector3(0.25f, 5.6f, 0f), new Vector3(0.6f, 0.25f, 0.02f), gold, false);
        }

        // ------------------------------------------------------------------ wall and gate
        static void Walls(Transform t)
        {
            const float h = 2.6f;
            foreach (var (x0, x1, z0, z1) in P.OldWalls())
            {
                float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f, lx = x1 - x0, lz = z1 - z0;
                Box(t, "Wall", new Vector3(cx, h / 2f, cz), new Vector3(lx, h, lz), wallStone);
                bool alongX = lx > lz;
                float len = alongX ? lx : lz;
                for (float o = 0.3f; o < len - 0.3f; o += 1.2f)
                {
                    var pos = alongX ? new Vector3(x0 + o + 0.3f, h + 0.3f, cz) : new Vector3(cx, h + 0.3f, z0 + o + 0.3f);
                    Box(t, "Merlon", pos, alongX ? new Vector3(0.6f, 0.6f, lz) : new Vector3(lx, 0.6f, 0.6f), wallStone, false);
                }
            }

            // Gate onto Main Road: two towers and an arch with the town's name
            float gx = P.OldX1;
            foreach (int e in new[] { -1, 1 })
            {
                var tower = new Vector3(gx, 0f, P.OldGateZ + e * 4.2f);
                Box(t, "GateTower", tower + new Vector3(0f, 2.9f, 0f), new Vector3(2.6f, 5.8f, 2.4f), wallStone);
                for (int k = 0; k < 4; k++)
                {
                    float a = k * 90f * Mathf.Deg2Rad;
                    Box(t, "Merlon", tower + new Vector3(Mathf.Cos(a) * 1f, 6.1f, Mathf.Sin(a) * 0.9f), new Vector3(0.6f, 0.6f, 0.6f), wallStone, false);
                }
                // Lantern on the outer face of each tower
                Box(t, "LanternArm", tower + new Vector3(1.6f, 3.4f, 0f), new Vector3(0.6f, 0.05f, 0.05f), iron, false);
                Box(t, "Lantern", tower + new Vector3(1.85f, 3.15f, 0f), new Vector3(0.25f, 0.4f, 0.25f), lantern, false);
            }
            Box(t, "ArchLintel", new Vector3(gx, 4.6f, P.OldGateZ), new Vector3(1.4f, 1.6f, 6.1f), wallStone);
            Label(t, "GateName", "OLD TOWN", new Vector3(gx + 0.72f, 4.9f, P.OldGateZ), -90f, 0.07f, new Color(0.25f, 0.2f, 0.15f));
            Label(t, "GateName", "OLD TOWN", new Vector3(gx - 0.72f, 4.9f, P.OldGateZ), 90f, 0.07f, new Color(0.25f, 0.2f, 0.15f));
        }

        /// <summary>Joints between the setts: thin dark lines across the cobbled streets.</summary>
        static void Setts(Transform t)
        {
            var joint = Palette.Get("OT_SettJoint", new Color(0.33f, 0.3f, 0.27f), 0.1f);
            foreach (var a in P.Areas)
            {
                if (a.Kind != global::OfficeSupply.Ground.Cobbles) continue;
                for (float x = a.X0 + 0.5f; x < a.X1; x += 1f)
                    Box(t, "Joint", new Vector3(x, 0.003f, (a.Z0 + a.Z1) / 2f), new Vector3(0.05f, 0.006f, a.Z1 - a.Z0), joint, false);
                for (float z = a.Z0 + 0.5f; z < a.Z1; z += 1f)
                    Box(t, "Joint", new Vector3((a.X0 + a.X1) / 2f, 0.003f, z), new Vector3(a.X1 - a.X0, 0.006f, 0.05f), joint, false);
            }
        }

        // ------------------------------------------------------------------ market place
        static void MarketPlace(Transform t, System.Random rng)
        {
            float cx = (P.MarketPlaceX0 + P.MarketPlaceX1) / 2f, cz = (P.MarketPlaceZ0 + P.MarketPlaceZ1) / 2f;
            var c = new Vector3(cx, 0f, cz);

            // Market cross: stepped base, shaft, ball and cross
            for (int k = 0; k < 3; k++)
                Cyl(t, "Step", c + new Vector3(0f, 0.15f + k * 0.3f, 0f), 4f - k * 1.1f, 0.3f, stone);
            Cyl(t, "Shaft", c + new Vector3(0f, 2.9f, 0f), 0.45f, 4.2f, stone);
            Ball(t, "Ball", c + new Vector3(0f, 5.15f, 0f), Vector3.one * 0.5f, gold, false);
            Box(t, "Cross", c + new Vector3(0f, 5.7f, 0f), new Vector3(0.1f, 0.8f, 0.1f), stone, false);
            Box(t, "Cross", c + new Vector3(0f, 5.8f, 0f), new Vector3(0.5f, 0.1f, 0.1f), stone, false);

            // Stalls with striped awnings, facing the cross
            Color[] stripes = { new Color(0.8f, 0.15f, 0.15f), new Color(0.15f, 0.35f, 0.7f), new Color(0.15f, 0.5f, 0.25f), new Color(0.85f, 0.6f, 0.1f) };
            var spots = new[] { (-6f, 3.5f, 180f), (6f, 3.5f, 180f), (-6f, -3.5f, 0f), (6f, -3.5f, 0f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var (dx, dz, yaw) = spots[i];
                var s = Group(t, "Stall", c + new Vector3(dx, 0f, dz), yaw);
                var stripe = Palette.Get("OT_Awning" + i, stripes[i], 0.3f);
                var wood = Palette.Get("CrateWood", new Color(0.62f, 0.45f, 0.28f), 0.2f);
                Box(s, "Table", new Vector3(0f, 0.85f, 0f), new Vector3(2.6f, 0.08f, 1f), wood);
                Box(s, "Front", new Vector3(0f, 0.42f, 0.48f), new Vector3(2.6f, 0.84f, 0.04f), stripe, false);
                foreach (float px in new[] { -1.25f, 1.25f })
                    foreach (float pz in new[] { -0.45f, 0.45f })
                        Box(s, "Post", new Vector3(px, 1.2f, pz), new Vector3(0.06f, 2.4f, 0.06f), wood, false);
                for (int k = 0; k < 6; k++)
                    Box(s, "Awning", new Vector3(-1.3f + 0.217f + k * 0.433f, 2.45f, 0.1f), new Vector3(0.433f, 0.04f, 1.4f), k % 2 == 0 ? stripe : white, false,
                        Quaternion.Euler(-12f, 0f, 0f));
                for (int k = 0; k < 10; k++)
                {
                    int n = rng.Next(10);
                    var goods = Palette.Get("Product" + n, Color.HSVToRGB(n / 10f, 0.65f, 0.9f), 0.45f);
                    Ball(s, "Goods", new Vector3(-1.1f + k * 0.24f, 1f, (float)rng.NextDouble() * 0.4f - 0.2f), Vector3.one * 0.22f, goods, false);
                }
            }

            // Lanterns at the corners, benches and flower tubs round the cross
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    Lantern(t, c + new Vector3(sx * 9.2f, 0f, sz * 7.7f));
            Props.Bench(t, c + new Vector3(0f, 0f, 6.8f), 180f);
            Props.Bench(t, c + new Vector3(0f, 0f, -6.8f), 0f);
            var barrel = Palette.Get("CrateWood", new Color(0.62f, 0.45f, 0.28f), 0.2f);
            foreach (var (x, z) in new[] { (-3f, 0f), (3f, 0f), (0f, 2.8f), (0f, -2.8f) })
            {
                Cyl(t, "Tub", c + new Vector3(x, 0.3f, z), 0.8f, 0.6f, barrel);
                for (int f = 0; f < 5; f++)
                    Ball(t, "Flower", c + new Vector3(x + Mathf.Cos(f * 1.26f) * 0.22f, 0.7f, z + Mathf.Sin(f * 1.26f) * 0.22f), Vector3.one * 0.24f,
                        Flower(f), false);
            }
        }

        static void Lantern(Transform t, Vector3 at)
        {
            Cyl(t, "LanternPost", at + new Vector3(0f, 1.5f, 0f), 0.12f, 3f, iron, false);
            Box(t, "LanternCap", at + new Vector3(0f, 3.35f, 0f), new Vector3(0.42f, 0.1f, 0.42f), iron, false);
            Box(t, "LanternGlass", at + new Vector3(0f, 3.1f, 0f), new Vector3(0.3f, 0.42f, 0.3f), lantern, false);
        }

        // ------------------------------------------------------------------ high street
        static void HighStreet(Transform t)
        {
            float z0 = P.OldGateZ - 3f, z1 = P.OldGateZ + 3f;
            Color[] flags = { new Color(0.85f, 0.15f, 0.15f), new Color(0.95f, 0.95f, 0.95f), new Color(0.15f, 0.3f, 0.75f), new Color(0.95f, 0.8f, 0.15f) };
            var flagMats = new Material[flags.Length];
            for (int i = 0; i < flags.Length; i++) flagMats[i] = Palette.Get("OT_Bunting" + i, flags[i], 0.3f);
            for (float x = P.OldX0 + 7f; x < P.OldX1 - 4f; x += 7f)
            {
                Box(t, "BuntingLine", new Vector3(x, 5.4f, P.OldGateZ), new Vector3(0.02f, 0.02f, z1 - z0), iron, false);
                for (int k = 0; k < 10; k++)
                {
                    float z = z0 + 0.3f + k * (z1 - z0 - 0.6f) / 9f;
                    float sag = 0.35f * (1f - Mathf.Pow((z - P.OldGateZ) / 3f, 2f));
                    Box(t, "Flag", new Vector3(x, 5.2f - sag, z), new Vector3(0.02f, 0.35f, 0.3f), flagMats[k % flagMats.Length], false,
                        Quaternion.Euler(45f, 0f, 0f));
                }
            }
            for (float x = P.OldX0 + 10.5f; x < P.OldX1 - 3f; x += 14f)
            {
                Lantern(t, new Vector3(x, 0f, z1 - 0.4f));
                Lantern(t, new Vector3(x + 7f, 0f, z0 + 0.4f));
            }
        }
    }
}
