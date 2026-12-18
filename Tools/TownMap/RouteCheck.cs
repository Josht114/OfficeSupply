using System;
using System.Collections.Generic;
using System.Linq;

namespace OfficeSupply.Tools
{
    /// <summary>Drives a car-sized box along every lane and turn, and walks every path, checking they stay where they should.</summary>
    public static class RouteCheck
    {
        public static int Run()
        {
            int problems = 0;
            foreach (var l in TownRoutes.Lanes) problems += Drive($"Lane {Name(l)}", l.Points);
            int turns = 0;
            foreach (var l in TownRoutes.Lanes)
                foreach (var next in TownRoutes.Junctions[l.To].Out)
                {
                    if (!TownRoutes.CanTurn(l, next)) continue;
                    turns++;
                    var path = new List<Spot>(l.Points.Skip(Math.Max(0, l.Points.Count - 6)));
                    path.AddRange(TownRoutes.Turn(l, next));
                    path.AddRange(next.Points.Take(6));
                    problems += Drive($"Turn {Name(l)} > {Name(next)}", path);
                }
            // Every lane can be reached from every other
            foreach (var start in TownRoutes.Lanes)
            {
                var seen = new HashSet<Lane> { start };
                var queue = new Queue<Lane>(seen);
                while (queue.Count > 0)
                {
                    var l = queue.Dequeue();
                    foreach (var n in TownRoutes.Junctions[l.To].Out) if (TownRoutes.CanTurn(l, n) && seen.Add(n)) queue.Enqueue(n);
                }
                if (seen.Count != TownRoutes.Lanes.Count) { Console.WriteLine($"From {Name(start)} only {seen.Count} lanes can be reached"); problems++; }
            }

            // Players come back to life on the pavement, clear of buildings
            var spawns = TownRoutes.SpawnPoints();
            foreach (var p in spawns)
                if (!TownRoutes.Walkable(p.X, p.Z) || TownPlan.Buildings.Any(q => p.X > q.X0 - 0.4f && p.X < q.X1 + 0.4f && p.Z > q.Z0 - 0.4f && p.Z < q.Z1 + 0.4f)
                    || p.X < TownPlan.FenceX0 + 1f || p.X > TownPlan.FenceX1 - 1f || p.Z < TownPlan.FenceZ0 + 1f || p.Z > TownPlan.FenceZ1 - 1f)
                { Console.WriteLine($"Bad spawn point at {p.X:0.0},{p.Z:0.0}"); problems++; }
            Console.WriteLine($"{spawns.Count} spawn points: " + string.Join("  ", spawns.Select(p => $"{p.X:0},{p.Z:0}")));

            var pickups = TownRoutes.PickupPlaces();
            foreach (var (p, height) in pickups)
                if (height < 1f && TownPlan.Buildings.Any(q => p.X > q.X0 - 0.2f && p.X < q.X1 + 0.2f && p.Z > q.Z0 - 0.2f && p.Z < q.Z1 + 0.2f)
                    || p.X < TownPlan.FenceX0 + 1f || p.X > TownPlan.FenceX1 - 1f || p.Z < TownPlan.FenceZ0 + 1f || p.Z > TownPlan.FenceZ1 - 1f)
                { Console.WriteLine($"Bad pickup place at {p.X:0.0},{p.Z:0.0}"); problems++; }
            float gap = pickups.Min(a => pickups.Where(b => !b.Equals(a)).Min(b => (a.at - b.at).Length));
            Console.WriteLine($"{pickups.Count} pickup places, at least {gap:0} m apart");
            foreach (var (shop, _) in TownPlan.Vendors)
                if (!TownPlan.Shops.Any(s => s.Sign == shop && (s.Type == ShopType.Retail || s.Type == ShopType.Pharmacy))) { Console.WriteLine($"No till for the vendor in {shop}"); problems++; }

            float walk = 0f;
            foreach (var k in TownRoutes.PathLinks)
            {
                Spot a = TownRoutes.PathPoints[k.A], b = TownRoutes.PathPoints[k.B];
                float length = (b - a).Length;
                walk += length;
                for (float d = 0f; d <= length; d += 0.25f)
                {
                    var p = Spot.Lerp(a, b, length < 0.01f ? 0f : d / length);
                    bool building = TownPlan.Buildings.Any(q => p.X > q.X0 && p.X < q.X1 && p.Z > q.Z0 && p.Z < q.Z1);
                    if (!building && (TownRoutes.Walkable(p.X, p.Z, 0.1f) || k.Crossing && TownRoutes.OnRoad(p))) continue;
                    Console.WriteLine($"Path off the pavement at {p.X:0.0},{p.Z:0.0} ({(k.Crossing ? "crossing" : "path")} {a.X:0.0},{a.Z:0.0} to {b.X:0.0},{b.Z:0.0})");
                    problems++;
                    break;
                }
            }
            var group = Enumerable.Range(0, TownRoutes.PathPoints.Count).ToArray();
            int Find(int i) { while (group[i] != i) i = group[i] = group[group[i]]; return i; }
            foreach (var k in TownRoutes.PathLinks) group[Find(k.A)] = Find(k.B);
            var sizes = TownRoutes.PathLinks.GroupBy(k => Find(k.A)).Select(g => g.Sum(k => (TownRoutes.PathPoints[k.A] - TownRoutes.PathPoints[k.B]).Length)).OrderByDescending(v => v);
            Console.WriteLine($"{TownRoutes.Lanes.Count} lanes, {turns} turns; {TownRoutes.PathLinks.Count} paths ({TownRoutes.PathLinks.Count(k => k.Crossing)} crossings), {walk:0} m, joined up in groups of " + string.Join(", ", sizes.Select(v => v.ToString("0"))) + " m");
            Console.WriteLine(problems == 0 ? "Route check: all clear" : $"Route check: {problems} problem(s)");
            return problems;
        }

        static string Name(Lane l) => $"{l.Id}({TownRoutes.Junctions[l.From].At.X},{TownRoutes.Junctions[l.From].At.Z} to {TownRoutes.Junctions[l.To].At.X},{TownRoutes.Junctions[l.To].At.Z})";

        static int Drive(string what, List<Spot> path)
        {
            for (int i = 2; i < path.Count - 2; i++)
            {
                if ((path[i + 1] - path[i]).Length > 1.8f) { Console.WriteLine($"{what}: gap at {path[i].X:0.0},{path[i].Z:0.0}"); return 1; }
                Spot ahead = (path[i + 1] - path[i - 2]).Unit, left = new Spot(-ahead.Z, ahead.X), centre = (path[i + 1] + path[i - 2]) * 0.5f;
                if (Spot.Dot((path[i + 2] - path[i + 1]).Unit, (path[i] - path[i - 1]).Unit) < 0.1f) { Console.WriteLine($"{what}: too sharp at {path[i].X:0.0},{path[i].Z:0.0}"); return 1; }
                for (int s = -1; s <= 1; s += 2)
                    for (int e = -1; e <= 1; e += 2)
                    {
                        var corner = centre + left * (0.9f * s) + ahead * (2f * e);
                        bool onIsland = TownPlan.Rings.Any(r => (corner - new Spot(r.x, r.z)).Length < r.island + 0.2f);
                        if (!onIsland && (TownRoutes.OnRoad(corner) || TownRoutes.OnRing(corner))) continue;
                        Console.WriteLine($"{what}: wheel off the road at {corner.X:0.0},{corner.Z:0.0}");
                        return 1;
                    }
            }
            return 0;
        }
    }
}
