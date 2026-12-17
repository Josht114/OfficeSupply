using System.Collections.Generic;
using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// The Pyramid: a giant glass pyramid on a sandstone ground storey, with an indoor snow slope running down its
    /// east half from a viewing platform under the apex, and a skatepark (half pipe, funbox, grind box, rail, ledge) in
    /// its west half. Local X runs along the long side; the entrances are on the front (local -Z faces the street).
    /// </summary>
    public static class PyramidBuilder
    {
        const float Base = 5f;          // height of the sandstone storey the glass pyramid sits on
        const float PlatformTop = 14f;  // top of the snow slope
        const float SlopeX0 = 2f, SlopeX1 = 31f, SlopeHalfW = 9f;

        static Material sandstone, glass, frame, gold, concrete, snow, netting, steel, rubber;

        public static void Build(Transform parent, Placement p, System.Random rng)
        {
            float hw = p.W / 2f, hd = p.D / 2f, apex = p.Height;
            var t = Group(parent, p.Label, new Vector3(p.X, 0f, p.Z), p.Yaw);

            sandstone = Palette.Get("PY_Sandstone", new Color(0.86f, 0.74f, 0.52f), 0.15f);
            glass = Palette.Transparent("PY_Glass", new Color(0.7f, 0.85f, 0.95f, 0.22f));
            frame = Palette.Get("PY_Frame", new Color(0.25f, 0.27f, 0.3f), 0.6f, 0.8f);
            gold = Palette.Get("OT_Gold", new Color(0.85f, 0.68f, 0.25f), 0.7f, 0.8f);
            concrete = Palette.Get("PY_Concrete", new Color(0.62f, 0.62f, 0.6f), 0.15f);
            snow = Palette.Get("PY_Snow", new Color(0.96f, 0.97f, 1f), 0.45f);
            netting = Palette.Get("PY_Netting", new Color(1f, 0.45f, 0.05f), 0.3f);
            steel = Palette.Get("Steel", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.9f);
            rubber = Palette.Get("PY_Rubber", new Color(0.15f, 0.15f, 0.17f), 0.2f);

            // Floor, running out to the pavement in front
            Box(t, "Floor", new Vector3(0f, -0.1f, -1f), new Vector3(p.W, 0.2f, p.D + 2f), concrete);

            Shell(Group(t, "Shell"), hw, hd, apex);
            SnowSlope(Group(t, "Snow Slope"), rng);
            Skatepark(Group(t, "Skatepark"), rng);
        }

        // ------------------------------------------------------------------ shell
        static void Shell(Transform t, float hw, float hd, float apex)
        {
            const float wallT = 0.5f, doorW = 4f, doorH = 3.2f;
            float[] doors = { -9f, 24f };

            // Sandstone storey: back and sides solid, the front broken by two entrances
            Box(t, "WallBack", new Vector3(0f, Base / 2f, hd - wallT / 2f), new Vector3(hw * 2f, Base, wallT), sandstone);
            foreach (int e in new[] { -1, 1 })
                Box(t, "WallSide", new Vector3(e * (hw - wallT / 2f), Base / 2f, 0f), new Vector3(wallT, Base, hd * 2f), sandstone);
            float x = -hw;
            foreach (float d in doors)
            {
                Box(t, "WallFront", new Vector3((x + d - doorW / 2f) / 2f, Base / 2f, -hd + wallT / 2f), new Vector3(d - doorW / 2f - x, Base, wallT), sandstone);
                x = d + doorW / 2f;
            }
            Box(t, "WallFront", new Vector3((x + hw) / 2f, Base / 2f, -hd + wallT / 2f), new Vector3(hw - x, Base, wallT), sandstone);
            Box(t, "Cornice", new Vector3(0f, Base + 0.15f, -hd + 0.1f), new Vector3(hw * 2f + 0.4f, 0.3f, 0.6f), sandstone, false);

            // Entrances: a lintel over each opening, a canopy and the sign for what's inside
            var signBlue = Palette.Get("PY_SignBlue", new Color(0.08f, 0.22f, 0.45f), 0.4f);
            string[] names = { "SKATEPARK", "SNOW SLOPE" };
            for (int i = 0; i < doors.Length; i++)
            {
                float d = doors[i];
                Box(t, "Lintel", new Vector3(d, (doorH + Base) / 2f, -hd + wallT / 2f), new Vector3(doorW, Base - doorH, wallT), sandstone);
                var g = Box(t, "DoorGlass", new Vector3(d, doorH - 0.3f, -hd + 0.1f), new Vector3(doorW, 0.6f, 0.05f), glass, false);
                g.layer = 2;
                NoShadows(Box(t, "Canopy", new Vector3(d, doorH + 0.2f, -hd - 1f), new Vector3(doorW + 2f, 0.15f, 2f), frame));
                Box(t, "SignBoard", new Vector3(d, doorH + 0.9f, -hd - 0.05f), new Vector3(doorW + 0.6f, 0.8f, 0.1f), signBlue, false);
                Label(t, "Sign", names[i], new Vector3(d, doorH + 0.9f, -hd - 0.11f), 0f, 0.05f, Color.white);
            }
            Label(t, "Name", "THE PYRAMID", new Vector3(7.5f, Base - 0.9f, -hd - 0.02f), 0f, 0.11f, gold.color);

            // Glass pyramid: four triangular faces, collidable, ignored by the camera
            var c = new[] { new Vector3(-hw, Base, -hd), new Vector3(hw, Base, -hd), new Vector3(hw, Base, hd), new Vector3(-hw, Base, hd) };
            var top = new Vector3(0f, apex, 0f);
            var tris = new List<Vector3>();
            for (int i = 0; i < 4; i++) { tris.Add(c[i]); tris.Add(top); tris.Add(c[(i + 1) % 4]); }
            var faces = Solid(t, "GlassFaces", Tris("PyramidFaces", tris), glass);
            faces.layer = 2;
            NoShadows(faces);

            // Steel frame: hips to the apex, horizontal bands, a ring beam round the base, a gilded capstone
            foreach (var corner in c) Strut(t, corner, top, 0.3f);
            for (int k = 0; k < 4; k++) Strut(t, c[k], c[(k + 1) % 4], 0.3f);
            const int bands = 6;
            for (int k = 1; k < bands; k++)
            {
                float f = (float)k / bands;
                var ring = new Vector3[4];
                for (int i = 0; i < 4; i++) ring[i] = Vector3.Lerp(c[i], top, f);
                for (int i = 0; i < 4; i++) Strut(t, ring[i], ring[(i + 1) % 4], 0.12f);
            }
            foreach (float u in new[] { -0.6f, -0.3f, 0f, 0.3f, 0.6f })
            {
                Strut(t, new Vector3(u * hw, Base, -hd), top, 0.1f);
                Strut(t, new Vector3(u * hw, Base, hd), top, 0.1f);
                Strut(t, new Vector3(-hw, Base, u * hd), top, 0.1f);
                Strut(t, new Vector3(hw, Base, u * hd), top, 0.1f);
            }
            float capH = 1.6f, capS = capH * hw / (apex - Base);
            var cap = new List<Vector3>();
            var cc = new[] { new Vector3(-capS, -capH, -capS * hd / hw), new Vector3(capS, -capH, -capS * hd / hw), new Vector3(capS, -capH, capS * hd / hw), new Vector3(-capS, -capH, capS * hd / hw) };
            for (int i = 0; i < 4; i++) { cap.Add(cc[i]); cap.Add(Vector3.up * 0.05f); cap.Add(cc[(i + 1) % 4]); }
            MeshObj(t, "Capstone", Tris("Capstone", cap), gold, top);
        }

        /// <summary>A thin square beam from a to b, without a collider.</summary>
        static void Strut(Transform t, Vector3 a, Vector3 b, float size)
        {
            var d = b - a;
            NoShadows(Box(t, "Strut", (a + b) / 2f, new Vector3(size, size, d.magnitude), frame, false, Quaternion.LookRotation(d)));
        }

        // ------------------------------------------------------------------ snow slope
        static void SnowSlope(Transform t, System.Random rng)
        {
            float run = SlopeX1 - SlopeX0, drop = PlatformTop - 0.05f;
            float angle = Mathf.Atan2(drop, run) * Mathf.Rad2Deg, length = Mathf.Sqrt(run * run + drop * drop);
            float SlopeY(float x) => Mathf.Lerp(PlatformTop, 0.05f, (x - SlopeX0) / run);

            // The slope itself: a solid wedge of snow, profile along X, as wide as the platform
            var wedge = Extrude("SnowWedge", new[]
            {
                new Vector2(SlopeX0, 0f), new Vector2(SlopeX1, 0f), new Vector2(SlopeX1, 0.05f), new Vector2(SlopeX0, PlatformTop),
            }, SlopeHalfW * 2f);
            Solid(t, "Slope", wedge, snow, Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
            Box(t, "RunOut", new Vector3((SlopeX1 + 31.7f) / 2f, 0.025f, 0f), new Vector3(31.7f - SlopeX1, 0.05f, SlopeHalfW * 2f), snow);

            // Platform under the apex, with glass balustrades on the open sides
            Box(t, "Platform", new Vector3((SlopeX0 - 5f) / 2f, PlatformTop / 2f, 0f), new Vector3(SlopeX0 + 5f, PlatformTop, SlopeHalfW * 2f), concrete);
            var balGlass = Palette.Transparent("Glass", new Color(0.75f, 0.88f, 0.95f, 0.18f));
            void Balustrade(Vector3 centre, Vector3 size)
            {
                var g = Box(t, "Balustrade", centre, size, balGlass);
                g.layer = 2;
                NoShadows(g);
                Box(t, "Handrail", centre + new Vector3(0f, size.y / 2f, 0f), new Vector3(Mathf.Max(size.x, 0.06f), 0.06f, Mathf.Max(size.z, 0.06f)), steel, false);
            }
            Balustrade(new Vector3(-5f, PlatformTop + 0.55f, 0f), new Vector3(0.05f, 1.1f, SlopeHalfW * 2f));
            foreach (int e in new[] { -1, 1 })
                Balustrade(new Vector3((SlopeX0 - 5f) / 2f, PlatformTop + 0.55f, e * SlopeHalfW), new Vector3(SlopeX0 + 5f, 1.1f, 0.05f));
            var signBlue = Palette.Get("PY_SignBlue", new Color(0.08f, 0.22f, 0.45f), 0.4f);
            Box(t, "StartBoard", new Vector3(-4.8f, PlatformTop + 1.6f, 0f), new Vector3(0.1f, 0.7f, 4f), signBlue, false);
            Label(t, "StartText", "START", new Vector3(-4.73f, PlatformTop + 1.6f, 0f), -90f, 0.06f, Color.white);

            // Orange safety netting down both sides of the slope
            var centre = new Vector3((SlopeX0 + SlopeX1) / 2f, (PlatformTop + 0.05f) / 2f + 0.6f, 0f);
            var tilt = Quaternion.Euler(0f, 0f, -angle);
            foreach (int e in new[] { -1, 1 })
            {
                Box(t, "Netting", centre + new Vector3(0f, 0f, e * (SlopeHalfW - 0.1f)), new Vector3(length, 1.2f, 0.05f), netting, true, tilt);
                for (float x = SlopeX0 + 1f; x < SlopeX1; x += 4f)
                    Box(t, "NetPost", new Vector3(x, SlopeY(x) + 0.65f, e * (SlopeHalfW - 0.1f)), new Vector3(0.08f, 1.3f, 0.08f), steel, false);
            }

            // Drag lift up the north side: pylons and a cable
            float lz = SlopeHalfW - 1.5f;
            for (float x = SlopeX0 + 2f; x < SlopeX1; x += 6f)
            {
                Cyl(t, "LiftPylon", new Vector3(x, SlopeY(x) + 1.6f, lz), 0.2f, 3.2f, steel, false);
                Box(t, "LiftArm", new Vector3(x, SlopeY(x) + 3.1f, lz - 0.5f), new Vector3(0.1f, 0.1f, 1f), steel, false);
            }
            Box(t, "LiftCable", centre + new Vector3(0f, 2.4f, lz - 1f), new Vector3(length, 0.04f, 0.04f), rubber, false, tilt);

            // Slalom flags down the middle
            var red = Palette.Get("PY_FlagRed", new Color(0.85f, 0.12f, 0.12f), 0.4f);
            var blue = Palette.Get("PY_FlagBlue", new Color(0.12f, 0.3f, 0.85f), 0.4f);
            int n = 0;
            for (float x = SlopeX0 + 4f; x < SlopeX1 - 2f; x += 4.5f, n++)
            {
                float z = (n % 2 == 0 ? -1f : 1f) * 3f;
                Cyl(t, "FlagPole", new Vector3(x, SlopeY(x) + 0.75f, z), 0.05f, 1.5f, steel, false);
                Box(t, "Flag", new Vector3(x, SlopeY(x) + 1.25f, z + 0.25f), new Vector3(0.02f, 0.4f, 0.5f), n % 2 == 0 ? red : blue, false);
            }

            // Board rack at the bottom
            Color[] boardColours = { new Color(0.9f, 0.2f, 0.5f), new Color(0.1f, 0.7f, 0.6f), new Color(0.95f, 0.75f, 0.1f), new Color(0.2f, 0.25f, 0.8f) };
            Box(t, "RackRail", new Vector3(27f, 0.9f, -SlopeHalfW - 1.2f), new Vector3(5f, 0.08f, 0.08f), steel, false);
            for (int i = 0; i < 8; i++)
            {
                var board = Palette.Get("PY_Board" + i % 4, boardColours[i % 4], 0.5f);
                Box(t, "Snowboard", new Vector3(25f + i * 0.55f, 0.75f, -SlopeHalfW - 1.35f), new Vector3(0.3f, 1.5f, 0.04f), board, false,
                    Quaternion.Euler(-12f, 0f, 0f));
            }
            for (int i = 0; i < 3; i++)
                Props.Bench(t, new Vector3(9f + i * 4f, 0f, -SlopeHalfW - 3f), 0f);
        }

        // ------------------------------------------------------------------ skatepark
        static void Skatepark(Transform t, System.Random rng)
        {
            // Half pipe: two quarter pipes facing each other across a 12 m flat
            const float R = 3f, deck = 1.5f, hx0 = -27f, hx1 = -13f, flat = 6f;
            float len = hx1 - hx0, hc = (hx0 + hx1) / 2f;
            var prof = new List<Vector2> { new Vector2(-R - deck, 0f), new Vector2(0f, 0f) };
            for (int k = 1; k <= 9; k++)
            {
                float a = k * 10f * Mathf.Deg2Rad;
                prof.Add(new Vector2(-R * Mathf.Sin(a), R * (1f - Mathf.Cos(a))));
            }
            prof.Add(new Vector2(-R - deck, R));
            var quarter = Extrude("QuarterPipe", prof.ToArray(), len);
            foreach (int e in new[] { -1, 1 })
            {
                // e = -1: the south pipe rises towards -Z; e = 1: the north pipe, turned round
                Solid(t, "QuarterPipe", quarter, concrete, new Vector3(hc, 0f, e * flat), Quaternion.Euler(0f, e < 0 ? 0f : 180f, 0f));
                Cyl(t, "Coping", new Vector3(hc, R, e * (flat + R)), 0.12f, len, steel, false, Quaternion.Euler(0f, 0f, 90f));
                // Graffiti panels on the deck walls
                for (int i = 0; i < 4; i++)
                {
                    var paint = Palette.Get("PY_Graffiti" + i, Color.HSVToRGB((i * 0.23f + 0.05f) % 1f, 0.75f, 0.9f), 0.4f);
                    Box(t, "Graffiti", new Vector3(hx0 + 2f + i * 3.4f, 1.2f, e * (flat + R + deck + 0.01f)), new Vector3(2.6f, 1.6f, 0.02f), paint, false);
                }
            }

            // Funbox in the middle, with ramps both ends and a rail along the top
            var funbox = Extrude("Funbox", new[] { new Vector2(-4f, 0f), new Vector2(4f, 0f), new Vector2(2f, 0.9f), new Vector2(-2f, 0.9f) }, 4f);
            Solid(t, "Funbox", funbox, concrete, new Vector3(-9.5f, 0f, -1f), Quaternion.Euler(0f, 90f, 0f));
            Box(t, "FunboxRail", new Vector3(-9.5f, 1.2f, 0.6f), new Vector3(4f, 0.06f, 0.06f), steel, false);
            foreach (float x in new[] { -11f, -8f })
                Box(t, "RailPost", new Vector3(x, 1.05f, 0.6f), new Vector3(0.06f, 0.3f, 0.06f), steel, false);

            // Grind box and ledge
            Box(t, "GrindBox", new Vector3(-9.5f, 0.22f, 5.5f), new Vector3(5f, 0.45f, 0.8f), concrete);
            Box(t, "GrindEdge", new Vector3(-9.5f, 0.46f, 5.1f), new Vector3(5f, 0.04f, 0.06f), steel, false);
            Box(t, "Ledge", new Vector3(-9.5f, 0.25f, -12f), new Vector3(6f, 0.5f, 1.2f), concrete);

            // Flat rail at the west end
            Box(t, "FlatRail", new Vector3(-29.5f, 0.6f, 0f), new Vector3(0.06f, 0.06f, 10f), steel, false);
            for (float z = -4.5f; z <= 4.5f; z += 3f)
                Box(t, "RailPost", new Vector3(-29.5f, 0.3f, z), new Vector3(0.06f, 0.6f, 0.06f), steel, false);

            // Benches and a scattering of skateboards
            Props.Bench(t, new Vector3(-20f, 0f, -16f), 0f);
            Props.Bench(t, new Vector3(-20f, 0f, 16f), 180f);
            var deckMat = Palette.Get("PY_Board1", new Color(0.1f, 0.7f, 0.6f), 0.5f);
            for (int i = 0; i < 4; i++)
            {
                var b = Group(t, "Skateboard", new Vector3(-14f + (float)rng.NextDouble() * 10f, 0f, -14f + (float)rng.NextDouble() * 2f), (float)rng.NextDouble() * 360f);
                Box(b, "Deck", new Vector3(0f, 0.09f, 0f), new Vector3(0.22f, 0.02f, 0.8f), deckMat, false);
                foreach (float wz in new[] { -0.28f, 0.28f })
                    Box(b, "Wheels", new Vector3(0f, 0.035f, wz), new Vector3(0.2f, 0.06f, 0.06f), rubber, false);
            }
        }

        // ------------------------------------------------------------------ mesh helpers
        /// <summary>An object with its own mesh as both renderer and (non-convex) collider.</summary>
        static GameObject Solid(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos = default, Quaternion? rot = null)
        {
            var go = MeshObj(parent, name, mesh, mat, pos, rot);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        /// <summary>
        /// A prism: the 2D profile (x = local Z, y = local Y; a polygon every point of which can be seen from the first
        /// one) extruded <paramref name="length"/> along local X, centred.
        /// </summary>
        static Mesh Extrude(string name, Vector2[] profile, float length)
        {
            var tris = new List<Vector3>();
            float a = -length / 2f, b = length / 2f;
            Vector3 P(Vector2 p, float x) => new Vector3(x, p.y, p.x);
            int n = profile.Length;
            for (int i = 0; i < n; i++)
            {
                var p = profile[i]; var q = profile[(i + 1) % n];
                tris.Add(P(p, a)); tris.Add(P(q, a)); tris.Add(P(q, b));
                tris.Add(P(p, a)); tris.Add(P(q, b)); tris.Add(P(p, b));
            }
            for (int i = 1; i < n - 1; i++)
                foreach (float x in new[] { a, b })
                { tris.Add(P(profile[0], x)); tris.Add(P(profile[i], x)); tris.Add(P(profile[i + 1], x)); }
            return Tris(name, tris);
        }

        /// <summary>Flat-shaded, double-sided mesh from a list of triangle corners (so winding never matters).</summary>
        static Mesh Tris(string name, List<Vector3> corners)
        {
            var verts = new List<Vector3>(corners.Count * 2);
            var idx = new List<int>(corners.Count * 2);
            for (int i = 0; i + 2 < corners.Count; i += 3)
            {
                var (p, q, r) = (corners[i], corners[i + 1], corners[i + 2]);
                foreach (var (u, v, w) in new[] { (p, q, r), (p, r, q) })
                {
                    idx.Add(verts.Count); verts.Add(u);
                    idx.Add(verts.Count); verts.Add(v);
                    idx.Add(verts.Count); verts.Add(w);
                }
            }
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetTriangles(idx, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
