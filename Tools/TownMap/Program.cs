// Exports Docs/TownMap.svg from Assets/Scripts/Core/TownPlan.cs without opening Unity, and checks the layout for
// overlapping ground at the same height (which flickers in game). Run Tools/TownMap/export-map.ps1 from the
// project root. Unity also rewrites the map whenever it rebuilds the scene (or via Office Supply → Export Town Map).
namespace OfficeSupply.Tools
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            string path = args.Length > 0 ? args[0] : TownMapSvg.DefaultPath;
            TownMapSvg.Write(path);
            System.Console.WriteLine("Wrote " + path + " (" + TownPlan.Buildings.Count + " buildings, " + TownPlan.Areas.Count + " ground areas)");
            int bad = CheckOverlaps();
            return RouteCheck.Run() == 0 ? bad : 1;
        }

        static float Level(Ground g) => g == Ground.Road ? -0.12f : g == Ground.CarPark ? -0.06f : 0f;

        static bool Overlap(float ax0, float ax1, float az0, float az1, float bx0, float bx1, float bz0, float bz1)
            => System.Math.Min(ax1, bx1) - System.Math.Max(ax0, bx0) > 0.01f && System.Math.Min(az1, bz1) - System.Math.Max(az0, bz0) > 0.01f;

        static int CheckOverlaps()
        {
            int problems = 0;
            var areas = TownPlan.Areas;
            for (int i = 0; i < areas.Count; i++)
                for (int j = i + 1; j < areas.Count; j++)
                {
                    var a = areas[i]; var b = areas[j];
                    if (Level(a.Kind) != Level(b.Kind)) continue;
                    if (Overlap(a.X0, a.X1, a.Z0, a.Z1, b.X0, b.X1, b.Z0, b.Z1))
                    {
                        System.Console.WriteLine($"Ground overlap: {a.Name} [{a.X0},{a.X1}]x[{a.Z0},{a.Z1}] and {b.Name} [{b.X0},{b.X1}]x[{b.Z0},{b.Z1}]");
                        problems++;
                    }
                }
            foreach (var p in TownPlan.Buildings)
                foreach (var a in areas)
                    if (Overlap(p.X0, p.X1, p.Z0, p.Z1, a.X0, a.X1, a.Z0, a.Z1))
                    {
                        System.Console.WriteLine($"Building on ground: {(p.Label == "" ? "Ramp" : p.Label)} [{p.X0},{p.X1}]x[{p.Z0},{p.Z1}] and {a.Name} [{a.X0},{a.X1}]x[{a.Z0},{a.Z1}]");
                        problems++;
                    }
            for (int i = 0; i < TownPlan.Buildings.Count; i++)
                for (int j = i + 1; j < TownPlan.Buildings.Count; j++)
                {
                    var a = TownPlan.Buildings[i]; var b = TownPlan.Buildings[j];
                    if (Overlap(a.X0, a.X1, a.Z0, a.Z1, b.X0, b.X1, b.Z0, b.Z1))
                    {
                        System.Console.WriteLine($"Buildings overlap: {a.Label} and {b.Label}");
                        problems++;
                    }
                }
            // Nothing but road may reach onto the big roundabout's disc (the town one's disc sits below the
            // pavements, which have always nicked its rim)
            foreach (var ring in TownPlan.Rings)
            {
                if (ring.r < 20f) continue;
                bool OnDisc(float x0, float x1, float z0, float z1)
                {
                    float dx = System.Math.Max(x0, System.Math.Min(ring.x, x1)) - ring.x;
                    float dz = System.Math.Max(z0, System.Math.Min(ring.z, z1)) - ring.z;
                    return dx * dx + dz * dz < ring.r * ring.r - 0.01f;
                }
                foreach (var a in areas)
                    if (a.Kind != Ground.Road && OnDisc(a.X0, a.X1, a.Z0, a.Z1))
                    {
                        System.Console.WriteLine($"On roundabout: {a.Name} [{a.X0},{a.X1}]x[{a.Z0},{a.Z1}]");
                        problems++;
                    }
                foreach (var b in TownPlan.Buildings)
                    if (OnDisc(b.X0, b.X1, b.Z0, b.Z1))
                    {
                        System.Console.WriteLine($"Building on roundabout: {b.Label}");
                        problems++;
                    }
            }
            // Nothing may stand across the old town wall
            foreach (var w in TownPlan.OldWalls())
            {
                foreach (var a in areas)
                    if (a.Kind != Ground.Cobbles && Overlap(w.x0, w.x1, w.z0, w.z1, a.X0, a.X1, a.Z0, a.Z1))
                    {
                        System.Console.WriteLine($"Under the old town wall: {a.Name}");
                        problems++;
                    }
                foreach (var b in TownPlan.Buildings)
                    if (Overlap(w.x0, w.x1, w.z0, w.z1, b.X0, b.X1, b.Z0, b.Z1))
                    {
                        System.Console.WriteLine($"Building through the old town wall: {b.Label}");
                        problems++;
                    }
            }
            System.Console.WriteLine(problems == 0 ? "Layout check: no overlaps" : $"Layout check: {problems} overlap(s)");
            return problems == 0 ? 0 : 1;
        }
    }
}
