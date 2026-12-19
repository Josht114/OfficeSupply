using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// "Hamilton House": a twelve-storey office tower on a double-height podium (see <see cref="TownPlan.Tower"/>).
    /// The podium's glass lobby is open to walk into; the floors above are exterior only.
    /// Authored with the entrance on local +Z.
    /// </summary>
    public static class TowerBuilder
    {
        const float PodiumH = 7f, FloorH = 3.4f;
        const int Floors = 12;
        const float TowerW = 26f, TowerZ0 = -8f, TowerZ1 = 6f; // tower footprint on top of the podium (local)

        public static void Build(Transform parent, Placement p, System.Random rng)
        {
            float w = p.W, d = p.D, hx = w / 2f, hz = d / 2f;
            var t = Group(parent, "Hamilton House", new Vector3(p.X, 0f, p.Z), p.Yaw);
            var stone = Palette.Get("TowerStone", new Color(0.78f, 0.76f, 0.72f), 0.25f);
            var marble = Palette.Get("Marble", new Color(0.9f, 0.89f, 0.86f), 0.85f);
            var darkGlass = Palette.Get("TowerGlass", new Color(0.1f, 0.16f, 0.22f), 0.95f, 0.6f);
            var steel = Palette.Get("Steel", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.9f);
            var black = Palette.Get("BlackPlastic", new Color(0.08f, 0.08f, 0.09f), 0.5f);
            var glass = Palette.Transparent("Glass", new Color(0.75f, 0.88f, 0.95f, 0.18f));
            var navy = Palette.Get("TowerNavy", new Color(0.1f, 0.15f, 0.3f), 0.45f);
            var white = Palette.Get("White", new Color(0.93f, 0.93f, 0.92f), 0.5f);

            // --- Podium
            Box(t, "Floor", new Vector3(0f, -0.075f, 0f), new Vector3(w, 0.15f, d), marble);
            Box(t, "Wall_Back", new Vector3(0f, PodiumH / 2f, -hz + 0.2f), new Vector3(w, PodiumH, 0.4f), stone);
            Box(t, "Wall_L", new Vector3(-hx + 0.2f, PodiumH / 2f, 0f), new Vector3(0.4f, PodiumH, d), stone);
            Box(t, "Wall_R", new Vector3(hx - 0.2f, PodiumH / 2f, 0f), new Vector3(0.4f, PodiumH, d), stone);
            const float glassTop = 6.2f, doorW = 3f, doorH = 3f;
            Pane(t, -hx + 0.4f, -doorW / 2f, 0f, glassTop, hz, glass);
            Pane(t, doorW / 2f, hx - 0.4f, 0f, glassTop, hz, glass);
            Pane(t, -doorW / 2f, doorW / 2f, doorH, glassTop, hz, glass);
            for (float x = -hx + 0.4f; x <= hx - 0.3f; x += 3f)
                if (Mathf.Abs(x) > doorW / 2f + 0.1f)
                    Box(t, "Mullion", new Vector3(x, glassTop / 2f, hz - 0.15f), new Vector3(0.14f, glassTop, 0.2f), black);
            foreach (float x in new[] { -doorW / 2f, doorW / 2f })
                Box(t, "DoorFrame", new Vector3(x, glassTop / 2f, hz - 0.15f), new Vector3(0.16f, glassTop, 0.22f), steel);
            Box(t, "Transom", new Vector3(0f, 3.4f, hz - 0.15f), new Vector3(w - 0.8f, 0.12f, 0.2f), black, false);
            Box(t, "Fascia", new Vector3(0f, (glassTop + PodiumH) / 2f, hz - 0.2f), new Vector3(w + 0.2f, PodiumH - glassTop, 0.4f), navy);
            Label(t, "FasciaText", "HAMILTON HOUSE", new Vector3(0f, (glassTop + PodiumH) / 2f, hz + 0.02f), 180f, 0.085f, Color.white);
            Box(t, "Canopy", new Vector3(0f, 3.6f, hz + 1.5f), new Vector3(7f, 0.2f, 3f), navy, false);
            foreach (float x in new[] { -3.2f, 3.2f })
                Cyl(t, "CanopyPost", new Vector3(x, 1.75f, hz + 2.8f), 0.16f, 3.5f, steel);
            NoShadows(Box(t, "PodiumRoof", new Vector3(0f, PodiumH + 0.15f, 0f), new Vector3(w, 0.3f, d), stone));
            Box(t, "PodiumParapet", new Vector3(0f, PodiumH + 0.6f, hz - 0.15f), new Vector3(w, 0.6f, 0.3f), stone, false);

            // --- Lobby
            Box(t, "ReceptionDesk", new Vector3(-6f, 0.55f, 1f), new Vector3(4.5f, 1.1f, 1f), navy);
            Box(t, "ReceptionTop", new Vector3(-6f, 1.12f, 1f), new Vector3(4.6f, 0.05f, 1.1f), marble, false);
            Box(t, "ReceptionWall", new Vector3(-6f, 2.5f, -hz + 0.45f), new Vector3(8f, 5f, 0.1f), Palette.Get("WalnutPanel", new Color(0.35f, 0.22f, 0.13f), 0.5f), false);
            Label(t, "ReceptionText", "HAMILTON HOUSE", new Vector3(-6f, 3.6f, -hz + 0.52f), 180f, 0.05f, new Color(0.95f, 0.85f, 0.6f));
            // Security gates
            var gateGlass = Palette.Transparent("GateGlass", new Color(0.8f, 0.9f, 1f, 0.3f));
            for (int i = 0; i < 4; i++)
            {
                float x = 3f + i * 1.4f;
                Box(t, "GatePost", new Vector3(x, 0.5f, -1f), new Vector3(0.25f, 1f, 1.4f), steel);
                Box(t, "GateFlap", new Vector3(x + 0.35f, 0.75f, -1f), new Vector3(0.45f, 0.5f, 0.03f), gateGlass, false);
            }
            // Lift bank on the back wall
            var liftLight = Palette.Emissive("LiftLight", new Color(1f, 0.8f, 0.3f), 1.5f);
            for (int i = 0; i < 4; i++)
            {
                float x = 2.5f + i * 2.2f;
                Box(t, "LiftDoor", new Vector3(x, 1.2f, -hz + 0.42f), new Vector3(1.2f, 2.4f, 0.05f), steel, false);
                Box(t, "LiftSurround", new Vector3(x, 1.3f, -hz + 0.41f), new Vector3(1.5f, 2.6f, 0.03f), black, false);
                Box(t, "LiftIndicator", new Vector3(x, 2.8f, -hz + 0.43f), new Vector3(0.3f, 0.1f, 0.02f), liftLight, false);
            }
            // Seating and plants
            var sofa = Palette.Get("LobbySofa", new Color(0.2f, 0.22f, 0.28f), 0.3f);
            foreach (float x in new[] { -13f, -9f })
            {
                if (ModelShapes.Has("Sofa")) { ModelShapes.Furniture(t, "Sofa", new Vector3(x, 0f, 6f), 0f, new Vector3(1.2f, 1f, 1f), ("Sofa", sofa)); continue; }
                Box(t, "Sofa", new Vector3(x, 0.25f, 6f), new Vector3(2.4f, 0.5f, 0.9f), sofa);
                Box(t, "SofaBack", new Vector3(x, 0.65f, 5.65f), new Vector3(2.4f, 0.6f, 0.2f), sofa, false);
            }
            Box(t, "CoffeeTable", new Vector3(-11f, 0.2f, 7.3f), new Vector3(2f, 0.4f, 0.9f), marble);
            var pot = Palette.Get("Pot", new Color(0.3f, 0.3f, 0.32f), 0.3f);
            var leaf = Palette.Get("Leaf", new Color(0.2f, 0.45f, 0.2f), 0.2f);
            foreach (var pos in new[] { new Vector3(-hx + 1.2f, 0f, hz - 1.2f), new Vector3(hx - 1.2f, 0f, hz - 1.2f), new Vector3(-1.2f, 0f, -hz + 1.2f), new Vector3(hx - 1.2f, 0f, -hz + 1.2f) })
            {
                Cyl(t, "Planter", pos + new Vector3(0f, 0.4f, 0f), 0.9f, 0.8f, pot);
                Ball(t, "Plant", pos + new Vector3(0f, 1.4f, 0f), new Vector3(1.2f, 1.4f, 1.2f), leaf, false);
            }
            Box(t, "Artwork", new Vector3(hx - 0.42f, 3.5f, 2f), new Vector3(0.05f, 3f, 5f), Palette.Get("Accent", new Color(0.85f, 0.35f, 0.2f), 0.4f), false);

            var panel = Palette.Emissive("LightPanel", new Color(1f, 0.98f, 0.92f), 1.6f);
            for (float x = -hx + 3f; x < hx - 2f; x += 4f)
                NoShadows(Box(t, "Downlight", new Vector3(x, PodiumH - 0.02f, 0f), new Vector3(1.6f, 0.03f, 1.6f), panel, false));
            Props.PointLight(t, new Vector3(-8f, 5.5f, 1f), 16f, 1f, new Color(1f, 0.95f, 0.88f));
            Props.PointLight(t, new Vector3(8f, 5.5f, 1f), 16f, 1f, new Color(1f, 0.95f, 0.88f));

            // --- Tower
            float tz = (TowerZ0 + TowerZ1) / 2f, td = TowerZ1 - TowerZ0, towerH = Floors * FloorH;
            float y0 = PodiumH + 0.3f;
            Box(t, "TowerBody", new Vector3(0f, y0 + towerH / 2f, tz), new Vector3(TowerW, towerH, td), darkGlass);
            for (int f = 0; f <= Floors; f++)
                Box(t, "FloorBand", new Vector3(0f, y0 + f * FloorH, tz), new Vector3(TowerW + 0.12f, 0.45f, td + 0.12f), stone, false);
            for (float x = -TowerW / 2f; x <= TowerW / 2f + 0.01f; x += 2.6f)
            {
                Box(t, "Fin", new Vector3(x, y0 + towerH / 2f, TowerZ1 + 0.1f), new Vector3(0.16f, towerH, 0.3f), stone, false);
                Box(t, "Fin", new Vector3(x, y0 + towerH / 2f, TowerZ0 - 0.1f), new Vector3(0.16f, towerH, 0.3f), stone, false);
            }
            for (float z = TowerZ0; z <= TowerZ1 + 0.01f; z += 2.8f)
                foreach (int s in new[] { -1, 1 })
                    Box(t, "Fin", new Vector3(s * (TowerW / 2f + 0.1f), y0 + towerH / 2f, z), new Vector3(0.3f, towerH, 0.16f), stone, false);
            // A few lit windows
            var lit = Palette.Emissive("WindowLit", new Color(1f, 0.92f, 0.7f), 1.1f);
            for (int i = 0; i < 26; i++)
            {
                int f = rng.Next(Floors), col = rng.Next(10);
                float x = -TowerW / 2f + 1.3f + col * 2.6f;
                bool front = rng.NextDouble() < 0.5;
                Box(t, "LitWindow", new Vector3(x, y0 + f * FloorH + 1.7f, front ? TowerZ1 + 0.02f : TowerZ0 - 0.02f), new Vector3(2.3f, 2.4f, 0.02f), lit, false);
            }
            float top = y0 + towerH;
            Box(t, "Crown", new Vector3(0f, top + 1.6f, tz), new Vector3(TowerW - 6f, 3.2f, td - 4f), stone);
            Box(t, "CrownBand", new Vector3(0f, top + 0.4f, tz), new Vector3(TowerW + 0.3f, 0.8f, td + 0.3f), navy, false);
            Cyl(t, "Mast", new Vector3(5f, top + 6f, tz), 0.25f, 6f, steel, false);
            Ball(t, "MastLight", new Vector3(5f, top + 9.1f, tz), Vector3.one * 0.35f, Palette.Emissive("RedLight", new Color(1f, 0.1f, 0.1f), 2f), false);
            // The name near the top of all four sides, so it can be read from anywhere in town
            foreach (var (centre, yaw, width) in new[]
            {
                (new Vector3(0f, 0f, TowerZ1 + 0.3f), 0f, 20f), (new Vector3(0f, 0f, TowerZ0 - 0.3f), 180f, 20f),
                (new Vector3(TowerW / 2f + 0.3f, 0f, tz), 90f, 13.4f), (new Vector3(-TowerW / 2f - 0.3f, 0f, tz), -90f, 13.4f),
            })
            {
                var sign = Group(t, "TopSign", centre + new Vector3(0f, top - 2f, 0f), yaw);
                Box(sign, "Panel", Vector3.zero, new Vector3(width, width * 0.13f, 0.2f), navy, false);
                Label(sign, "Text", "HAMILTON HOUSE", new Vector3(0f, 0f, 0.13f), 180f, width * 0.0115f, Color.white);
            }
        }

        static void Pane(Transform t, float x0, float x1, float y0, float y1, float hz, Material glass)
        {
            var g = Box(t, "Glass", new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, hz - 0.15f), new Vector3(x1 - x0, y1 - y0, 0.05f), glass);
            g.layer = 2;
            NoShadows(g);
        }
    }
}
