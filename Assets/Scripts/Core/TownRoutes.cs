using System;
using System.Collections.Generic;

namespace OfficeSupply
{
    /// <summary>A place on the ground.</summary>
    public struct Spot
    {
        public float X, Z;
        public Spot(float x, float z) { X = x; Z = z; }
        public static Spot operator +(Spot a, Spot b) => new Spot(a.X + b.X, a.Z + b.Z);
        public static Spot operator -(Spot a, Spot b) => new Spot(a.X - b.X, a.Z - b.Z);
        public static Spot operator *(Spot a, float f) => new Spot(a.X * f, a.Z * f);
        public float Length => (float)Math.Sqrt(X * X + Z * Z);
        public Spot Unit { get { float l = Length; return l < 1e-5f ? new Spot(0f, 1f) : new Spot(X / l, Z / l); } }
        public static float Dot(Spot a, Spot b) => a.X * b.X + a.Z * b.Z;
        public static Spot Lerp(Spot a, Spot b, float t) => a + (b - a) * t;
    }

    /// <summary>One direction of a road between two junctions, as points along the middle of the left-hand lane.</summary>
    public sealed class Lane
    {
        public int Id, From, To;
        public List<Spot> Points;
    }

    public sealed class Junction
    {
        public Spot At;
        public int Ring = -1;                               // which of TownPlan.Rings, if it's a roundabout
        public readonly List<Lane> Out = new List<Lane>();
    }

    /// <summary>A stretch of pavement (or a place to cross a road) between two path points.</summary>
    public sealed class PathLink
    {
        public int A, B;
        public bool Crossing;
    }

    /// <summary>
    /// Where the town's traffic and pedestrians can go, worked out from <see cref="TownPlan"/>: lanes joined at
    /// junctions and roundabouts (driving on the left, so clockwise round the islands), and a network of paths along
    /// the pavements. Plain C# with no Unity types, so Tools/TownMap can check it.
    /// </summary>
    public static class TownRoutes
    {
        public const float LaneOffset = 1.9f;
        const float StopShort = 6f;                         // lanes end this far from the middle of a junction

        public static readonly List<Junction> Junctions = new List<Junction>();
        public static readonly List<Lane> Lanes = new List<Lane>();
        public static readonly List<Spot> PathPoints = new List<Spot>();
        public static readonly List<PathLink> PathLinks = new List<PathLink>();

        static (Lane from, Lane to) tight;                   // a corner with no room to turn

        /// <summary>Whether traffic leaving one lane may take another: no U-turns, and no corners it can't get round.</summary>
        public static bool CanTurn(Lane from, Lane to) => (from.Id ^ 1) != to.Id && !(from == tight.from && to == tight.to);

        static TownRoutes()
        {
            Roads();
            Paths();
        }

        // ---------------------------------------------------------------- roads
        static void Roads()
        {
            const float main = TownPlan.MainX, hill = TownPlan.HillRoadZ, north = TownPlan.NorthRoadZ, west = TownPlan.WestStreetX;
            const float way = TownPlan.WestWayX, grove = TownPlan.GroveLaneX, east = TownPlan.EastRoadX, high = TownPlan.HighRoadZ;
            const float nw = TownPlan.RingNwArmX, ne = TownPlan.RingNeArmX;
            int H = Add(main, hill), W = Add(main, TownPlan.RoundZ), N = Add(main, north), WS = Add(west, north);
            int WW = Add(way, TownPlan.RingWestArmZ), GL = Add(grove, north), ER = Add(east, north), EE = Add(east, TownPlan.RingEastArmZ);
            int NW = Add(nw, high), NE = Add(ne, high);
            int small = Add(TownPlan.RoundX, TownPlan.RoundZ, 0), big = Add(TownPlan.BigX, TownPlan.BigZ, 1);

            Road(H, W); Road(W, N); Road(W, small);
            Road(H, small, main, TownPlan.SouthRoadZ, TownPlan.MarketStX, TownPlan.SouthRoadZ, TownPlan.MarketStX, TownPlan.MarketLaneZ, TownPlan.RoundX, TownPlan.MarketLaneZ);
            Road(H, WS, west, hill);
            Road(WS, N); Road(N, GL); Road(GL, ER); Road(N, big);
            Road(GL, big, grove, TownPlan.RingSouthEastArmZ, TownPlan.BigX, TownPlan.RingSouthEastArmZ);
            Road(small, ER, east, TownPlan.RoundZ);
            Road(WS, WW, west, TownPlan.WestWayLinkZ, way, TownPlan.WestWayLinkZ);
            Road(WW, big, TownPlan.BigX, TownPlan.RingWestArmZ);
            Road(WW, NW, way, high);
            Road(NW, big, nw, TownPlan.BigZ); Road(NE, big, ne, TownPlan.BigZ);
            Road(NW, NE, nw, TownPlan.RidgeLaneZ, ne, TownPlan.RidgeLaneZ);
            Road(NE, EE, east, high);
            Road(EE, big, TownPlan.BigX, TownPlan.RingEastArmZ);
            Road(EE, ER);
            tight = (Lanes.Find(l => l.From == WW && l.To == NW), Lanes.Find(l => l.From == NW && l.To == NE));
        }

        static int Add(float x, float z, int ring = -1)
        {
            Junctions.Add(new Junction { At = new Spot(x, z), Ring = ring });
            return Junctions.Count - 1;
        }

        /// <summary>A road between two junctions, by way of corners given as x, z pairs; makes a lane each way.</summary>
        static void Road(int a, int b, params float[] via)
        {
            var line = new List<Spot> { Junctions[a].At };
            for (int i = 0; i < via.Length; i += 2) line.Add(new Spot(via[i], via[i + 1]));
            // Where an arm doesn't point at the middle of its roundabout, the last corner given is the end of its line
            bool ended = via.Length > 0 && Junctions[b].Ring >= 0 && (line[line.Count - 1] - Junctions[b].At).Length < TownPlan.Rings[Junctions[b].Ring].r;
            if (!ended) line.Add(Junctions[b].At);
            MakeLane(a, b, line);
            line.Reverse();
            MakeLane(b, a, line);
        }

        static void MakeLane(int from, int to, List<Spot> middle)
        {
            // Move the line over to the left, then round its corners: tighter to the left, so the back wheels keep off the kerb
            var corners = new List<Spot>();
            for (int i = 0; i < middle.Count; i++)
            {
                Spot before = i > 0 ? (middle[i] - middle[i - 1]).Unit : (middle[1] - middle[0]).Unit;
                Spot after = i < middle.Count - 1 ? (middle[i + 1] - middle[i]).Unit : before;
                Spot left = Left(before), left2 = Left(after);
                float together = 1f + Spot.Dot(left, left2);
                corners.Add(middle[i] + (left + left2) * (LaneOffset / together));
            }
            var points = Resample(Round(corners), 1f);
            Trim(points, from);
            points.Reverse();
            Trim(points, to);
            points.Reverse();
            var lane = new Lane { Id = Lanes.Count, From = from, To = to, Points = points };
            Lanes.Add(lane);
            Junctions[from].Out.Add(lane);
        }

        static Spot Left(Spot d) => new Spot(-d.Z, d.X);

        static void Trim(List<Spot> points, int junction)
        {
            var j = Junctions[junction];
            float keep = j.Ring >= 0 ? TownPlan.Rings[j.Ring].r + 1f : StopShort + 0.3f;
            int drop = 0;
            while (drop < points.Count - 3 && (points[drop] - j.At).Length < keep) drop++;
            points.RemoveRange(0, drop);
        }

        static List<Spot> Round(List<Spot> corners)
        {
            var result = new List<Spot> { corners[0] };
            for (int i = 1; i < corners.Count - 1; i++)
            {
                Spot a = corners[i] - corners[i - 1], b = corners[i + 1] - corners[i];
                float cross = a.Unit.X * b.Unit.Z - a.Unit.Z * b.Unit.X;
                if (Math.Abs(cross) < 0.05f) { result.Add(corners[i]); continue; }
                float cut = Math.Min(cross > 0f ? 2.6f : 5f, Math.Min(a.Length, b.Length) * 0.48f);
                Spot start = corners[i] - a.Unit * cut, end = corners[i] + b.Unit * cut;
                for (int k = 0; k <= 8; k++)
                {
                    float t = k / 8f;
                    result.Add(Spot.Lerp(Spot.Lerp(start, corners[i], t), Spot.Lerp(corners[i], end, t), t));
                }
            }
            result.Add(corners[corners.Count - 1]);
            return result;
        }

        static List<Spot> Resample(List<Spot> line, float step)
        {
            var result = new List<Spot> { line[0] };
            float carried = 0f;
            for (int i = 1; i < line.Count; i++)
            {
                float length = (line[i] - line[i - 1]).Length;
                float at = step - carried;
                while (at <= length) { result.Add(Spot.Lerp(line[i - 1], line[i], at / length)); at += step; }
                carried = length - (at - step);
            }
            if ((result[result.Count - 1] - line[line.Count - 1]).Length > 0.2f) result.Add(line[line.Count - 1]);
            return result;
        }

        /// <summary>Radius of the middle of the carriageway round a roundabout.</summary>
        public static float RingLane(int ring) => (TownPlan.Rings[ring].r + TownPlan.Rings[ring].island) / 2f + 0.3f;

        /// <summary>The way across a junction from the end of one lane to the start of another, ends left out.</summary>
        public static List<Spot> Turn(Lane from, Lane to)
        {
            int n = from.Points.Count;
            Spot start = from.Points[n - 1], end = to.Points[0];
            Spot into = (start - from.Points[n - 2]).Unit, outOf = (to.Points[1] - end).Unit;
            var junction = Junctions[from.To];
            var line = new List<Spot> { start };
            if (junction.Ring < 0)
            {
                float cross = into.X * outOf.Z - into.Z * outOf.X;
                if (Math.Abs(cross) > 0.3f)
                {
                    Spot gap = end - start;
                    float along = (gap.X * outOf.Z - gap.Z * outOf.X) / cross;
                    line.Add(start + into * along);
                }
                line.Add(end);
                line = Round(line);
            }
            else
            {
                // Join the circle, go round clockwise (angles from north towards east), and leave it
                float lane = RingLane(junction.Ring);
                double a0 = Angle(start - junction.At), a1 = Angle(end - junction.At);
                double sweep = (a1 - a0 + Math.PI * 4) % (Math.PI * 2);
                double ease = Math.Min((TownPlan.Rings[junction.Ring].r + 1f - lane) * 1.6f / lane, sweep * 0.5);
                double join = a0 + ease, leave = a0 + sweep - ease;
                Curve(line, start, into, On(junction.At, lane, join), Clockwise(join));
                for (double a = join; a < leave; a += 1.0 / lane) line.Add(On(junction.At, lane, a));
                Curve(line, On(junction.At, lane, leave), Clockwise(leave), end, outOf);
            }
            var points = Resample(line, 1f);
            points.RemoveAt(0);
            while (points.Count > 1 && (points[points.Count - 1] - end).Length < 0.5f) points.RemoveAt(points.Count - 1);
            return points;
        }

        public static double Angle(Spot fromCentre) => Math.Atan2(fromCentre.X, fromCentre.Z);
        static Spot On(Spot centre, float radius, double a) => centre + new Spot((float)Math.Sin(a), (float)Math.Cos(a)) * radius;
        static Spot Clockwise(double a) => new Spot((float)Math.Cos(a), -(float)Math.Sin(a));

        /// <summary>A smooth curve between two points, setting off and arriving in the given directions.</summary>
        static void Curve(List<Spot> line, Spot p0, Spot d0, Spot p1, Spot d1)
        {
            float m = (p1 - p0).Length;
            for (int k = 0; k <= 10; k++)
            {
                float t = k / 10f, t2 = t * t, t3 = t2 * t;
                line.Add(p0 * (2 * t3 - 3 * t2 + 1) + d0 * (m * (t3 - 2 * t2 + t)) + p1 * (3 * t2 - 2 * t3) + d1 * (m * (t3 - t2)));
            }
        }

        // ---------------------------------------------------------------- pavements
        static readonly List<Area> strips = new List<Area>();

        public static bool Walkable(float x, float z, float margin = 0.05f)
        {
            foreach (var s in strips) if (s.Contains(x, z, margin)) return true;
            return false;
        }

        static void Paths()
        {
            foreach (var a in TownPlan.Areas)
                if (a.Kind == Ground.Pavement || a.Name == "DroppedKerb" || a.Kind == Ground.Cobbles) strips.Add(a);

            // Each strip has a line down its middle, with a point at both ends and wherever another strip touches it
            var stops = new List<SortedDictionary<float, int>>();
            foreach (var s in strips)
            {
                var line = new SortedDictionary<float, int>();
                stops.Add(line);
                float inset = Math.Min(HalfWidth(s), (To(s) - From(s)) / 2f);
                PointOn(s, line, From(s) + inset);
                PointOn(s, line, To(s) - inset);
            }
            for (int i = 0; i < strips.Count; i++)
                for (int j = i + 1; j < strips.Count; j++)
                {
                    Area a = strips[i], b = strips[j];
                    float x0 = Math.Max(a.X0, b.X0), x1 = Math.Min(a.X1, b.X1), z0 = Math.Max(a.Z0, b.Z0), z1 = Math.Min(a.Z1, b.Z1);
                    if (x1 - x0 < -0.1f || z1 - z0 < -0.1f || Math.Max(x1 - x0, z1 - z0) < 0.9f) continue;
                    var touch = new Spot((x0 + x1) / 2f, (z0 + z1) / 2f);
                    Join(PointOn(a, stops[i], Along(a, touch)), PointOn(b, stops[j], Along(b, touch)), false);
                }

            // Zebra crossings, then plain side roads that a pavement carries on beyond
            foreach (var c in TownPlan.Crossings)
            {
                var ends = new List<int>();
                for (int side = -1; side <= 1; side += 2)
                    for (float d = 1f; d < 9f; d += 0.5f)
                    {
                        var p = c.crossAlongX ? new Spot(c.x + d * side, c.z) : new Spot(c.x, c.z + d * side);
                        int s = strips.FindIndex(a => a.Contains(p.X, p.Z, -0.3f));
                        if (s < 0) continue;
                        ends.Add(PointOn(strips[s], stops[s], Along(strips[s], p)));
                        break;
                    }
                if (ends.Count == 2) Join(ends[0], ends[1], true);
            }
            for (int i = 0; i < strips.Count; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    var s = strips[i];
                    var middle = At(s, side < 0 ? From(s) + Math.Min(1f, HalfWidth(s)) : To(s) - Math.Min(1f, HalfWidth(s)));
                    var way = AlongX(s) ? new Spot(side, 0f) : new Spot(0f, side);
                    for (float d = 1.5f, road = 0f; d < 13f; d += 0.25f)
                    {
                        var p = middle + way * d;
                        if (OnRing(p)) break;
                        int other = strips.FindIndex(a => a != s && a.Contains(p.X, p.Z, -0.4f));
                        if (other >= 0)
                        {
                            if (road >= 5f) Join(PointOn(s, stops[i], Along(s, middle)), PointOn(strips[other], stops[other], Along(strips[other], p)), true);
                            break;
                        }
                        if (OnRoad(p)) road += 0.25f;
                        else if (!Walkable(p.X, p.Z, 0.45f)) break;
                    }
                }
            foreach (var line in stops)
            {
                int last = -1;
                foreach (var stop in line) { if (last >= 0) Join(last, stop.Value, false); last = stop.Value; }
            }
        }

        static bool AlongX(Area a) => a.X1 - a.X0 >= a.Z1 - a.Z0;
        static float From(Area a) => AlongX(a) ? a.X0 : a.Z0;
        static float To(Area a) => AlongX(a) ? a.X1 : a.Z1;
        static float HalfWidth(Area a) => (AlongX(a) ? a.Z1 - a.Z0 : a.X1 - a.X0) / 2f;
        static float Along(Area a, Spot p)
        {
            float inset = Math.Min(Math.Min(1f, HalfWidth(a)), (To(a) - From(a)) / 2f);
            return Math.Max(From(a) + inset, Math.Min(To(a) - inset, AlongX(a) ? p.X : p.Z));
        }
        static Spot At(Area a, float along) => AlongX(a) ? new Spot(along, (a.Z0 + a.Z1) / 2f) : new Spot((a.X0 + a.X1) / 2f, along);

        static int PointOn(Area a, SortedDictionary<float, int> line, float along)
        {
            foreach (var have in line) if (Math.Abs(have.Key - along) < 0.6f) return have.Value;
            PathPoints.Add(At(a, along));
            return line[along] = PathPoints.Count - 1;
        }

        static void Join(int a, int b, bool crossing)
        {
            if (a == b) return;
            foreach (var l in PathLinks) if (l.A == a && l.B == b || l.A == b && l.B == a) return;
            PathLinks.Add(new PathLink { A = a, B = b, Crossing = crossing });
        }

        /// <summary>Where things can be picked up: spread evenly over the pavements, plus a few places off them. (How high up, too.)</summary>
        public static List<(Spot at, float height)> PickupPlaces()
        {
            var places = new List<(Spot, float)>
            {
                (new Spot((TownPlan.GardenX0 + TownPlan.GardenX1) / 2f, (TownPlan.GardenZ0 + TownPlan.GardenZ1) / 2f), 0f),
                (new Spot((TownPlan.SquareX0 + TownPlan.SquareX1) / 2f, TownPlan.SquareZ1 - 5f), 0f),
                (new Spot(TownPlan.RoofParkX0 + 5f, TownPlan.RoofParkZ0 + 4f), TownPlan.RoofParkH),
                (new Spot(TownPlan.RoofParkX1 - 5f, TownPlan.RoofParkZ1 - 4f), TownPlan.RoofParkH),
            };
            const int Most = 44;
            while (places.Count < Most)
            {
                // Always the corner furthest from everything chosen so far
                float far = 0f;
                Spot best = default;
                foreach (var p in PathPoints)
                {
                    // The pavements carry on past the fence for people to come and go by
                    if (p.X < TownPlan.FenceX0 + 3f || p.X > TownPlan.FenceX1 - 3f || p.Z < TownPlan.FenceZ0 + 3f || p.Z > TownPlan.FenceZ1 - 3f) continue;
                    float near = float.MaxValue;
                    foreach (var (at, _) in places) near = Math.Min(near, (p - at).Length);
                    if (near > far) { far = near; best = p; }
                }
                if (far < 8f) break;
                places.Add((best, 0f));
            }
            return places;
        }

        /// <summary>Where players come back to life: the corners of pavement nearest these places all over town.</summary>
        public static List<Spot> SpawnPoints()
        {
            var near = new[]
            {
                new Spot(0f, -12f),                                             // the office
                new Spot(TownPlan.RoundX, 12f), new Spot(TownPlan.MainX, TownPlan.MallDoorZ),
                new Spot(TownPlan.EastRoadX, 0f), new Spot(TownPlan.MarketStX, -100f), new Spot(TownPlan.SquareX0, -105f),
                new Spot(TownPlan.MainX, TownPlan.HillRoadZ), new Spot(TownPlan.WestStreetX, 10f), new Spot(-87f, TownPlan.OldGateZ),
                new Spot(-20f, TownPlan.SouthRoadZ), new Spot(0f, TownPlan.NorthRoadZ), new Spot(TownPlan.WestWayX, 100f),
                new Spot(TownPlan.WestWayX, 165f), new Spot(0f, TownPlan.HighRoadZ), new Spot(TownPlan.EastRoadX, 120f),
            };
            var found = new List<Spot>();
            foreach (var want in near)
            {
                Spot best = PathPoints[0];
                foreach (var p in PathPoints) if ((p - want).Length < (best - want).Length) best = p;
                if (!found.Exists(f => (f - best).Length < 10f)) found.Add(best);
            }
            return found;
        }

        public static bool OnRoad(Spot p)
        {
            foreach (var a in TownPlan.Areas) if (a.Kind == Ground.Road && a.Contains(p.X, p.Z, 0.05f)) return true;
            return false;
        }

        public static bool OnRing(Spot p)
        {
            foreach (var r in TownPlan.Rings) if ((p - new Spot(r.x, r.z)).Length < r.r) return true;
            return false;
        }
    }
}
