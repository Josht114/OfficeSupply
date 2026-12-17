using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OfficeSupply
{
    /// <summary>
    /// Draws <see cref="TownPlan"/> as a simple top-down SVG map (north up). Plain C# with no Unity types, so it runs
    /// both in the editor (Office Supply → Export Town Map) and from the command line (Tools/TownMap).
    /// </summary>
    public static class TownMapSvg
    {
        public const string DefaultPath = "Docs/TownMap.svg";

        const float S = 4f; // pixels per metre
        const float MinX = -146f, MaxX = 52f, MinZ = -152f, MaxZ = 210f;
        const float Margin = 40f, LegendH = 90f;

        static readonly Dictionary<Ground, string> GroundFill = new Dictionary<Ground, string>
        {
            { Ground.Road, "#46484e" }, { Ground.Pavement, "#d4d1c9" }, { Ground.Paving, "#dcb88f" },
            { Ground.CarPark, "#6d6f75" }, { Ground.Square, "#e8d8ba" },
            { Ground.Water, "#4f8fb8" }, { Ground.Park, "#5f9e4a" }, { Ground.Cobbles, "#b3a089" },
        };

        static readonly Dictionary<Use, string> UseFill = new Dictionary<Use, string>
        {
            { Use.Office, "#4a7bd1" }, { Use.Shop, "#3d9e5f" }, { Use.Food, "#e0574a" },
            { Use.Leisure, "#17a2a2" }, { Use.Parking, "#8e8e94" }, { Use.Homes, "#b9825a" },
        };

        static string F(float v) => v.ToString("0.#", CultureInfo.InvariantCulture);
        static float Px(float x) => Margin + (x - MinX) * S;
        static float Py(float z) => Margin + (MaxZ - z) * S;

        public static string Render()
        {
            float w = (MaxX - MinX) * S + Margin * 2f, h = (MaxZ - MinZ) * S + Margin * 2f + LegendH;
            var sb = new StringBuilder();
            sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F(w)}\" height=\"{F(h)}\" viewBox=\"0 0 {F(w)} {F(h)}\" font-family=\"Arial, Helvetica, sans-serif\">\n");
            sb.Append($"<rect width=\"{F(w)}\" height=\"{F(h)}\" fill=\"#f4f1ea\"/>\n");
            sb.Append($"<text x=\"{F(Margin)}\" y=\"26\" font-size=\"18\" font-weight=\"bold\" fill=\"#222\">Office Supply: town map</text>\n");
            sb.Append($"<clipPath id=\"map\"><rect x=\"{F(Margin)}\" y=\"{F(Margin)}\" width=\"{F((MaxX - MinX) * S)}\" height=\"{F((MaxZ - MinZ) * S)}\"/></clipPath>\n");
            sb.Append("<g clip-path=\"url(#map)\">\n");
            sb.Append($"<rect x=\"{F(Margin)}\" y=\"{F(Margin)}\" width=\"{F((MaxX - MinX) * S)}\" height=\"{F((MaxZ - MinZ) * S)}\" fill=\"#86b360\"/>\n");

            // Ground: roads first, then everything that sits on top of them
            foreach (var kind in new[] { Ground.Road, Ground.CarPark, Ground.Pavement, Ground.Paving, Ground.Square, Ground.Water, Ground.Park, Ground.Cobbles })
                foreach (var a in TownPlan.Areas)
                    if (a.Kind == kind) Rect(sb, a.X0, a.X1, a.Z0, a.Z1, GroundFill[kind], null);

            // Road centre lines and zebra crossings
            foreach (var a in TownPlan.Areas)
            {
                if (a.Kind != Ground.Road) continue;
                if (a.RunsAlongX)
                    sb.Append($"<line x1=\"{F(Px(a.X0))}\" y1=\"{F(Py((a.Z0 + a.Z1) / 2f))}\" x2=\"{F(Px(a.X1))}\" y2=\"{F(Py((a.Z0 + a.Z1) / 2f))}\" stroke=\"#ddd\" stroke-width=\"1\" stroke-dasharray=\"8 10\"/>\n");
                else
                    sb.Append($"<line x1=\"{F(Px((a.X0 + a.X1) / 2f))}\" y1=\"{F(Py(a.Z0))}\" x2=\"{F(Px((a.X0 + a.X1) / 2f))}\" y2=\"{F(Py(a.Z1))}\" stroke=\"#ddd\" stroke-width=\"1\" stroke-dasharray=\"8 10\"/>\n");
            }
            // Roundabouts, over the ends of their arms
            foreach (var ring in TownPlan.Rings)
            {
                float cx = Px(ring.x), cy = Py(ring.z);
                sb.Append($"<circle cx=\"{F(cx)}\" cy=\"{F(cy)}\" r=\"{F(ring.r * S)}\" fill=\"{GroundFill[Ground.Road]}\"/>\n");
                sb.Append($"<circle cx=\"{F(cx)}\" cy=\"{F(cy)}\" r=\"{F((ring.r + ring.island) / 2f * S)}\" fill=\"none\" stroke=\"#ddd\" stroke-width=\"1\" stroke-dasharray=\"8 10\"/>\n");
                sb.Append($"<circle cx=\"{F(cx)}\" cy=\"{F(cy)}\" r=\"{F(ring.island * S)}\" fill=\"#5f9e4a\" stroke=\"#ddd\" stroke-width=\"1.5\"/>\n");
            }

            // Old town wall and its gate
            foreach (var (x0, x1, z0, z1) in TownPlan.OldWalls())
                Rect(sb, x0, x1, z0, z1, "#6b5a45", null);

            foreach (var c in TownPlan.Crossings)
            {
                float half = c.crossAlongX ? (c.x == TownPlan.MainX ? TownPlan.MainW : TownPlan.ArmW) / 2f : TownPlan.ArmW / 2f;
                for (float t = -half + 0.5f; t < half - 0.2f; t += 1f)
                    if (c.crossAlongX) Rect(sb, c.x + t - 0.25f, c.x + t + 0.25f, c.z - 1.5f, c.z + 1.5f, "#ffffff", null);
                    else Rect(sb, c.x - 1.5f, c.x + 1.5f, c.z + t - 0.25f, c.z + t + 0.25f, "#ffffff", null);
            }

            // Garden beds and car park bays drawn over their areas
            for (int c = 0; c < 4; c++)
                for (int r = 0; r < 2; r++)
                {
                    var (bx0, bx1, bz0, bz1) = TownPlan.GardenBed(c, r);
                    Rect(sb, bx0, bx1, bz0, bz1, (c + r) % 2 == 0 ? "#3f7d34" : "#c77dab", "#2f5f28");
                }

            // Buildings
            foreach (var b in TownPlan.Buildings)
                Rect(sb, b.X0, b.X1, b.Z0, b.Z1, UseFill[b.Use], "#2b2b2b");
            foreach (var b in TownPlan.Buildings)
                Label(sb, b);

            // Street names
            RoadName(sb, "MAIN ROAD", TownPlan.MainX, 45f, true);
            RoadName(sb, "MAIN ROAD", TownPlan.MainX, -125f, true);
            RoadName(sb, "NORTH ROAD", -80f, TownPlan.NorthRoadZ, false);
            RoadName(sb, "NORTH ROAD", 5f, TownPlan.NorthRoadZ, false);
            RoadName(sb, "RIVER", 5f, (TownPlan.RiverZ0 + TownPlan.RiverZ1) / 2f, false, "#e6f2fa", 10f);
            RoadName(sb, "GARDENS", (TownPlan.GardenX0 + TownPlan.GardenX1) / 2f, (TownPlan.GardenZ0 + TownPlan.GardenZ1) / 2f, false, "#ffffff", 9f);
            RoadName(sb, "MARKET LANE", 2f, TownPlan.MarketLaneZ, false);
            RoadName(sb, "MARKET STREET", TownPlan.MarketStX, -105f, true);
            RoadName(sb, "SOUTH ROAD", -20f, TownPlan.SouthRoadZ, false);
            RoadName(sb, "WEST STREET", TownPlan.WestStreetX, 30f, true);
            RoadName(sb, "HILL ROAD", -85f, TownPlan.HillRoadZ, false);
            RoadName(sb, "WEST WAY", TownPlan.WestWayX, 140f, true);
            RoadName(sb, "HIGH ROAD", -105f, TownPlan.HighRoadZ, false);
            RoadName(sb, "HIGH ROAD", 0f, TownPlan.HighRoadZ, false);
            RoadName(sb, "RIDGE LANE", -60f, TownPlan.RidgeLaneZ, false);
            RoadName(sb, "EAST ROAD", TownPlan.EastRoadX, 110f, true);
            RoadName(sb, "GROVE LANE", TownPlan.GroveLaneX, 85f, true);
            RoadName(sb, "MAIN ROAD", TownPlan.MainX, 80f, true);
            RoadName(sb, "OLD TOWN", (TownPlan.OldX0 + TownPlan.OldX1) / 2f, -140f, false, "#5a4630", 10f);
            RoadName(sb, "TOWN SQUARE", (TownPlan.SquareX0 + TownPlan.SquareX1) / 2f, -105f, false, "#7a5a2a", 13f);

            // Fence round the town, and roadblocks where roads leave it
            sb.Append($"<rect x=\"{F(Px(TownPlan.FenceX0))}\" y=\"{F(Py(TownPlan.FenceZ1))}\" width=\"{F((TownPlan.FenceX1 - TownPlan.FenceX0) * S)}\" height=\"{F((TownPlan.FenceZ1 - TownPlan.FenceZ0) * S)}\" fill=\"none\" stroke=\"#2f4f2f\" stroke-width=\"2.5\" stroke-dasharray=\"2 3\"/>\n");
            foreach (var r in TownPlan.Roadblocks)
            {
                bool alongX = r.RunsAlongX; // the block runs along X (a north–south road crossing the north or south fence)
                float x0 = alongX ? r.X0 : r.X0 - 0.8f, x1 = alongX ? r.X1 : r.X0 + 0.8f;
                float z0 = alongX ? r.Z0 - 0.8f : r.Z0, z1 = alongX ? r.Z0 + 0.8f : r.Z1;
                Rect(sb, x0, x1, z0, z1, "#d32f2f", "#ffffff");
                float len = alongX ? x1 - x0 : z1 - z0;
                for (float o = 1f; o < len - 0.5f; o += 2f)
                    if (alongX) Rect(sb, x0 + o, x0 + o + 1f, z0, z1, "#ffffff", null);
                    else Rect(sb, x0, x1, z0 + o, z0 + o + 1f, "#ffffff", null);
            }

            // Where the player starts (inside the office, by the front door)
            float sx = Px(0f), sy = Py(-7.2f);
            sb.Append($"<circle cx=\"{F(sx)}\" cy=\"{F(sy)}\" r=\"5\" fill=\"#ffd400\" stroke=\"#222\" stroke-width=\"1.5\"/>\n");
            sb.Append($"<text x=\"{F(sx + 8)}\" y=\"{F(sy + 4)}\" font-size=\"10\" fill=\"#111\" font-weight=\"bold\">START</text>\n");
            sb.Append("</g>\n");
            sb.Append($"<rect x=\"{F(Margin)}\" y=\"{F(Margin)}\" width=\"{F((MaxX - MinX) * S)}\" height=\"{F((MaxZ - MinZ) * S)}\" fill=\"none\" stroke=\"#333\" stroke-width=\"1.5\"/>\n");

            // North arrow and scale bar
            float nx = Margin + (MaxX - MinX) * S - 24f, ny = Margin + 16f;
            sb.Append($"<polygon points=\"{F(nx)},{F(ny - 10)} {F(nx - 8)},{F(ny + 12)} {F(nx)},{F(ny + 6)} {F(nx + 8)},{F(ny + 12)}\" fill=\"#222\"/>\n");
            sb.Append($"<text x=\"{F(nx)}\" y=\"{F(ny + 26)}\" font-size=\"12\" text-anchor=\"middle\" font-weight=\"bold\" fill=\"#222\">N</text>\n");
            float by = Margin + (MaxZ - MinZ) * S + 22f;
            sb.Append($"<rect x=\"{F(Margin)}\" y=\"{F(by)}\" width=\"{F(25 * S)}\" height=\"5\" fill=\"#222\"/>\n");
            sb.Append($"<rect x=\"{F(Margin + 25 * S)}\" y=\"{F(by)}\" width=\"{F(25 * S)}\" height=\"5\" fill=\"#fff\" stroke=\"#222\"/>\n");
            sb.Append($"<text x=\"{F(Margin)}\" y=\"{F(by + 18)}\" font-size=\"11\" fill=\"#222\">0</text>\n");
            sb.Append($"<text x=\"{F(Margin + 50 * S)}\" y=\"{F(by + 18)}\" font-size=\"11\" text-anchor=\"middle\" fill=\"#222\">50 m</text>\n");

            // Legend
            float lx = Margin + 60 * S, ly = by - 4f;
            void Key(string colour, string text)
            {
                sb.Append($"<rect x=\"{F(lx)}\" y=\"{F(ly)}\" width=\"14\" height=\"14\" fill=\"{colour}\" stroke=\"#333\" stroke-width=\"0.8\"/>\n");
                sb.Append($"<text x=\"{F(lx + 19)}\" y=\"{F(ly + 11)}\" font-size=\"11\" fill=\"#222\">{text}</text>\n");
                lx += 30f + text.Length * 6.2f;
                if (lx > Margin + (MaxX - MinX) * S - 90f) { lx = Margin + 60 * S; ly += 22f; }
            }
            Key(UseFill[Use.Office], "Offices");
            Key(UseFill[Use.Shop], "Shops");
            Key(UseFill[Use.Food], "Food &amp; drink");
            Key(UseFill[Use.Leisure], "Leisure");
            Key(UseFill[Use.Parking], "Parking");
            Key(GroundFill[Ground.Road], "Road");
            Key(GroundFill[Ground.CarPark], "Car park");
            Key(GroundFill[Ground.Pavement], "Pavement");
            Key(GroundFill[Ground.Square], "Square");
            Key(GroundFill[Ground.Water], "Water");
            Key(GroundFill[Ground.Park], "Gardens");
            Key(UseFill[Use.Homes], "Flats");
            Key(GroundFill[Ground.Cobbles], "Cobbles");
            Key("#d32f2f", "Roadblock");
            Key("#2f4f2f", "Fence");

            sb.Append("</svg>\n");
            return sb.ToString();
        }

        public static void Write(string path)
        {
            var dir = System.IO.Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText(path, Render());
        }

        static void Rect(StringBuilder sb, float x0, float x1, float z0, float z1, string fill, string stroke)
        {
            sb.Append($"<rect x=\"{F(Px(x0))}\" y=\"{F(Py(z1))}\" width=\"{F((x1 - x0) * S)}\" height=\"{F((z1 - z0) * S)}\" fill=\"{fill}\"");
            if (stroke != null) sb.Append($" stroke=\"{stroke}\" stroke-width=\"1\"");
            sb.Append("/>\n");
        }

        /// <summary>Writes a building's name inside its footprint, wrapping words and shrinking the text to fit.</summary>
        static void Label(StringBuilder sb, Placement b)
        {
            if (string.IsNullOrEmpty(b.Label)) return;
            float wPx = (b.X1 - b.X0) * S - 4f, hPx = (b.Z1 - b.Z0) * S - 4f;
            bool vertical = hPx > wPx * 2f;                      // long thin buildings read along their length
            if (vertical) (wPx, hPx) = (hPx, wPx);
            string text = b.Label.ToUpperInvariant().Replace("&", "&amp;");
            var words = text.Split(' ');
            int longest = 1;
            foreach (var word in words) longest = System.Math.Max(longest, word.Replace("&amp;", "&").Length);
            float size = System.Math.Min(14f, System.Math.Min(wPx / (longest * 0.62f), hPx / (words.Length * 1.15f)));
            if (size < 5f) size = 5f;
            // Put words on one line when they fit
            var lines = new List<string>();
            string line = "";
            foreach (var word in words)
            {
                string tryLine = line.Length == 0 ? word : line + " " + word;
                if (tryLine.Replace("&amp;", "&").Length * size * 0.62f <= wPx) line = tryLine;
                else { if (line.Length > 0) lines.Add(line); line = word; }
            }
            if (line.Length > 0) lines.Add(line);
            float mx = Px((b.X0 + b.X1) / 2f), my = Py((b.Z0 + b.Z1) / 2f);
            float cx = mx, cy = my - (lines.Count - 1) * size * 0.55f + size * 0.35f;
            string rot = vertical ? $" transform=\"rotate(-90 {F(mx)} {F(my)})\"" : "";
            sb.Append($"<text x=\"{F(cx)}\" y=\"{F(cy)}\" font-size=\"{F(size)}\" text-anchor=\"middle\" fill=\"#fff\" font-weight=\"bold\"{rot}>");
            for (int i = 0; i < lines.Count; i++)
                sb.Append($"<tspan x=\"{F(cx)}\" dy=\"{(i == 0 ? "0" : F(size * 1.1f))}\">{lines[i]}</tspan>");
            sb.Append("</text>\n");
        }

        static void RoadName(StringBuilder sb, string name, float x, float z, bool vertical, string colour = "#f0f0f0", float size = 11f)
        {
            float px = Px(x), py = Py(z);
            string rot = vertical ? $" transform=\"rotate(-90 {F(px)} {F(py)})\"" : "";
            sb.Append($"<text x=\"{F(px)}\" y=\"{F(py + size * 0.35f)}\" font-size=\"{F(size)}\" text-anchor=\"middle\" fill=\"{colour}\" font-weight=\"bold\" letter-spacing=\"2\"{rot}>{name}</text>\n");
        }
    }
}
