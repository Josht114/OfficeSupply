using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// The town's traffic and pedestrians, following <see cref="TownRoutes"/>. Cars keep left, slow for corners, queue,
    /// take turns at junctions, give way at roundabouts and stop for anyone in front of them; people stroll the
    /// pavements, wait to cross, run from gunfire and get knocked over (and up again). Any of the cars can be taken by
    /// the player or rammed, which puts it out of the traffic until it has been left alone for a while.
    ///
    /// In a shared game the host runs all this and sends where everything is (<see cref="Write"/>); the others show it.
    /// </summary>
    public class TownLife : MonoBehaviour
    {
        public const float SendInterval = 0.1f;
        const int CarCount = 16, PeopleCount = 32;
        const float Cruise = 8f, HalfCar = 2.2f, Axle = 1.35f, StopGap = 1.6f;

        public static TownLife Instance { get; private set; }

        sealed class Car
        {
            public int Index;
            public GameObject Go;
            public Transform T;
            public Rigidbody Body;
            public Knockable Knock;
            public Transform[] Wheels;
            public bool Lost;                           // taken, rammed or blown up: not part of the traffic
            public float LostSince;
            public float Speed, Y;
            // The way ahead: points about a metre apart, and how far along them the middle of the car is
            public readonly List<Spot> Path = new List<Spot>();
            public float At;
            public Lane Lane, Next;
            public int Holding = -1;                    // the junction we're crossing, and where on the path we're clear of it
            public float ClearAt;
            public float Blocked, Waited, Shove, NextLook, Free;
            // Shown for someone else's traffic
            public Vector3 From, To;
            public float YawFrom, YawTo, HeardAt;
        }

        sealed class Person
        {
            public int Index;
            public Transform T;
            public Collider Solid;
            public WalkAnimator Anim;
            public ReadyMadeBody Body;
            public GameObject Model;
            public int Came, Going;                     // path points
            public bool Crossing;
            public float Walk, Speed, Y, Wait, Scared, Down, Lie, Side;
            public Vector3 Slide;
            public Vector3 From, To;
            public float YawFrom, YawTo, HeardAt, SpeedTo;
        }

        readonly List<Car> cars = new List<Car>();
        readonly List<Person> people = new List<Person>();
        readonly Dictionary<Collider, Person> bySolid = new Dictionary<Collider, Person>();
        readonly Dictionary<int, Car> held = new Dictionary<int, Car>();
        readonly Collider[] near = new Collider[32];
        readonly RaycastHit[] under = new RaycastHit[8];
        readonly List<(Vector3 at, Vehicle vehicle)> players = new List<(Vector3, Vehicle)>();
        List<(int to, bool crossing)>[] ways;
        System.Random rng;
        bool following;

        static bool Following => Multiplayer.Instance != null && Multiplayer.Instance.Following;

        // ------------------------------------------------------------------ setting up
        /// <summary>Every copy of the game makes the same cars and people in the same order.</summary>
        public void Begin()
        {
            Instance = this;
            rng = new System.Random(77);
            Physics.SyncTransforms();
            MakeCars();
            MakePeople();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void MakeCars()
        {
            var lanes = new List<Lane>(TownRoutes.Lanes);
            lanes.RemoveAll(l => l.Points.Count < 20 || Clogged(l));
            for (int i = lanes.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (lanes[i], lanes[j]) = (lanes[j], lanes[i]); }
            for (int i = 0; i < Mathf.Min(CarCount, lanes.Count); i++)
            {
                var t = Props.Car(transform, Vector3.zero, 0f, Props.RandomCarColor(rng), Props.CarKinds[i % Props.CarKinds.Length]);
                t.name = "Traffic car " + i.ToString("00");
                var wheels = new List<Transform>();
                foreach (var w in t.GetComponentsInChildren<Transform>()) if (w.name == "Tyre" || w.name == "Hub") wheels.Add(w);
                var car = new Car { Index = i, Go = t.gameObject, T = t, Body = t.GetComponent<Rigidbody>(), Knock = t.GetComponent<Knockable>(), Wheels = wheels.ToArray() };
                cars.Add(car);
                Place(car, lanes[i], lanes[i].Points.Count * 0.5f);
            }
        }

        void MakePeople()
        {
            // Which way you can go from each point, leaving out anywhere something is standing in the way
            ways = new List<(int, bool)>[TownRoutes.PathPoints.Count];
            for (int i = 0; i < ways.Length; i++) ways[i] = new List<(int, bool)>();
            float total = 0f;
            var open = new List<(int a, int b, float length)>();
            foreach (var link in TownRoutes.PathLinks)
            {
                Spot a = TownRoutes.PathPoints[link.A], b = TownRoutes.PathPoints[link.B];
                if (Obstructed(a, b)) continue;
                ways[link.A].Add((link.B, link.Crossing));
                ways[link.B].Add((link.A, link.Crossing));
                if (link.Crossing) continue;
                float length = (b - a).Length;
                open.Add((link.A, link.B, length));
                total += length;
            }
            if (open.Count == 0) return;

            // One of each kind is made, and the rest are copies
            var kinds = new List<GameObject>();
            foreach (var look in new[] { "Casual", "Casual2", "Worker", "Punk", "Farmer", "Beach", "Suit", "Suit" })
            {
                var kind = SuitManBuilder.Build(new Vector3(0f, -50f, 0f), 0f, look, false);
                if (kind.GetComponent<ReadyMadeBody>() == null) Dress(kind);
                var bag = kind.GetComponent<WalkAnimator>().elbowR.Find("Wrist/Briefcase");
                if (bag != null && look != "Suit") DestroyImmediate(bag.gameObject);
                var body = kind.AddComponent<Rigidbody>();
                body.isKinematic = true;
                var capsule = kind.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, 0.9f, 0f);
                capsule.height = 1.8f;
                capsule.radius = 0.28f;
                kind.tag = "Untagged";
                kind.SetActive(false);
                kinds.Add(kind);
            }
            for (int i = 0; i < PeopleCount; i++)
            {
                var go = Instantiate(kinds[i % kinds.Count], transform);
                go.name = "Person " + i.ToString("00");
                var p = new Person
                {
                    Index = i, T = go.transform, Solid = go.GetComponent<Collider>(), Anim = go.GetComponent<WalkAnimator>(), Body = go.GetComponent<ReadyMadeBody>(),
                    Model = go.transform.Find("Model").gameObject, Walk = 1.1f + (float)rng.NextDouble() * 0.6f,
                };
                // Somewhere along the pavements, every metre as likely as the next
                float at = (float)rng.NextDouble() * total;
                int k = 0;
                while (k < open.Count - 1 && at > open[k].length) at -= open[k++].length;
                Spot a = TownRoutes.PathPoints[open[k].a], b = TownRoutes.PathPoints[open[k].b];
                var spot = Spot.Lerp(a, b, open[k].length < 0.1f ? 0f : Mathf.Min(1f, at / open[k].length));
                (p.Came, p.Going) = rng.Next(2) == 0 ? (open[k].a, open[k].b) : (open[k].b, open[k].a);
                p.Y = GroundAt(new Vector3(spot.X, 0f, spot.Z), 0f);
                p.T.position = p.From = p.To = new Vector3(spot.X, p.Y, spot.Z);
                p.Side = 0.12f + (float)rng.NextDouble() * 0.2f;
                go.SetActive(true);
                people.Add(p);
                bySolid[p.Solid] = p;
            }
            foreach (var kind in kinds) Destroy(kind);
        }

        static bool Obstructed(Spot a, Spot b)
        {
            Vector3 from = new Vector3(a.X, 1f, a.Z), along = new Vector3(b.X, 1f, b.Z) - from;
            float length = along.magnitude;
            if (length < 0.05f) return false;
            // Only fixed things count: bins, benches and cars may move
            foreach (var hit in Physics.SphereCastAll(from, 0.2f, along / length, length, Shapes.SolidLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.attachedRigidbody == null) return true;
            return false;
        }

        /// <summary>Without the ready-made models everyone is the suit man, so at least vary what he's wearing.</summary>
        void Dress(GameObject person)
        {
            var colours = new[]
            {
                new Color(0.2f, 0.3f, 0.5f), new Color(0.45f, 0.16f, 0.16f), new Color(0.2f, 0.36f, 0.24f), new Color(0.5f, 0.42f, 0.3f),
                new Color(0.35f, 0.35f, 0.38f), new Color(0.36f, 0.22f, 0.4f), new Color(0.7f, 0.62f, 0.48f),
            };
            var hairs = new[] { new Color(0.1f, 0.07f, 0.05f), new Color(0.4f, 0.26f, 0.12f), new Color(0.62f, 0.48f, 0.26f), new Color(0.5f, 0.5f, 0.5f) };
            var swap = new Dictionary<string, Material>();
            var coat = colours[rng.Next(colours.Length)];
            swap["Suit"] = Make("Coat", coat);
            swap["SuitLapel"] = Make("CoatTrim", coat * 0.8f);
            swap["Tie"] = Make("Scarf", colours[rng.Next(colours.Length)]);
            swap["Hair"] = swap["Brow"] = Make("Hair", hairs[rng.Next(hairs.Length)]);
            swap["Skin"] = Make("Skin", Color.Lerp(new Color(0.9f, 0.72f, 0.6f), new Color(0.36f, 0.22f, 0.15f), (float)rng.NextDouble()));
            foreach (var r in person.GetComponentsInChildren<Renderer>(true))
                if (r.sharedMaterial != null && swap.TryGetValue(r.sharedMaterial.name, out var m)) r.sharedMaterial = m;
        }

        static Material Make(string name, Color colour)
        {
            colour.a = 1f;
            return Palette.Create(name, new Palette.Spec { color = colour, smoothness = 0.2f, emission = Color.black });
        }

        // ------------------------------------------------------------------ every step
        void FixedUpdate()
        {
            Catch();
            if (following) return;
            foreach (var c in cars) if (!c.Lost) Drive(c, Time.fixedDeltaTime);
        }

        void Update()
        {
            players.Clear();
            if (Multiplayer.Instance != null) players.AddRange(Multiplayer.Instance.Players());
            bool follow = Following;
            if (following && !follow) TakeOver();
            following = follow;

            var cam = Camera.main;
            foreach (var p in people)
            {
                if (following) ShowPerson(p);
                else Stroll(p, Time.deltaTime);
                Fall(p, Time.deltaTime);
                // Nobody needs to see every button from the other end of town
                bool seen = cam == null || (cam.transform.position - p.T.position).sqrMagnitude < 85f * 85f;
                if (p.Model.activeSelf != seen)
                {
                    p.Model.SetActive(seen);
                    p.Anim.enabled = seen;                  // or swing their arms and legs
                    if (p.Body != null) p.Body.enabled = seen;
                }
            }
            foreach (var c in cars)
            {
                if (c.Go == null) continue;
                if (following && !c.Lost) ShowCar(c);
                if (!following && c.Lost) MaybeReturn(c);
                if (c.Lost || c.Speed < 0.05f) continue;
                float turn = c.Speed / 0.33f * Mathf.Rad2Deg * Time.deltaTime;
                foreach (var w in c.Wheels) if (w != null) w.RotateAround(w.position, c.T.right, turn);
            }
        }

        /// <summary>Notices cars that have been taken or hit, and people in front of a fast vehicle.</summary>
        void Catch()
        {
            foreach (var c in cars)
            {
                if (c.Lost) continue;
                if (c.Go == null) { Lose(c); continue; }
                bool taken = c.Knock.BeingDriven;
                if (!taken && !c.Knock.Released) continue;
                if (!taken)
                {
                    // Keeps the way it was going, on top of whatever hit it
                    c.Body.AddForce(c.T.forward * c.Speed, ForceMode.VelocityChange);
                    if (following) Multiplayer.Instance.TellStruck(false, c.Index, c.T.forward * 2f);
                }
                Lose(c);
            }
            foreach (var (_, vehicle) in players)
            {
                if (vehicle == null || Mathf.Abs(vehicle.Speed) < 3.5f) continue;
                var t = vehicle.transform;
                bool big = !(vehicle is Rideable);
                float ahead = (big ? 2.4f : 0.9f) + Mathf.Abs(vehicle.Speed) * 0.06f, wide = big ? 1.25f : 0.6f;
                foreach (var p in people)
                {
                    if (p.Down > 0f) continue;
                    Vector3 local = t.InverseTransformPoint(p.T.position);
                    if (Mathf.Abs(local.x) < wide && Mathf.Abs(local.z) < ahead && Mathf.Abs(local.y) < 1.5f)
                        Topple(p, t.forward * vehicle.Speed * (big ? 0.6f : 0.3f) + t.right * (local.x * 2f), vehicle == VehicleControl.Current);
                }
            }
        }

        // ------------------------------------------------------------------ driving
        void Place(Car c, Lane lane, float at)
        {
            Release(c);
            c.Lane = lane;
            c.Next = null;
            c.Path.Clear();
            c.Path.AddRange(lane.Points);
            c.At = Mathf.Clamp(at, HalfCar, lane.Points.Count - 1 - HalfCar);
            c.Speed = c.Blocked = c.Waited = c.Shove = c.NextLook = 0f;
            c.Lost = false;
            c.Knock.Settle();
            c.Body.isKinematic = true;
            c.Body.interpolation = RigidbodyInterpolation.Interpolate;
            Pose(c, out var position, out var rotation);
            c.T.SetPositionAndRotation(position, rotation);
            c.From = c.To = position;
            c.YawFrom = c.YawTo = rotation.eulerAngles.y;
        }

        static Spot On(List<Spot> path, float at)
        {
            int i = Mathf.Clamp((int)at, 0, path.Count - 2);
            Spot step = path[i + 1] - path[i];
            return path[i] + step * (at - i);                           // (runs straight on past either end)
        }

        void Pose(Car c, out Vector3 position, out Quaternion rotation)
        {
            Spot front = On(c.Path, c.At + Axle), back = On(c.Path, c.At - Axle), middle = (front + back) * 0.5f, way = (front - back).Unit;
            Stand(c, new Vector3(middle.X, 0f, middle.Z), Mathf.Atan2(way.X, way.Z) * Mathf.Rad2Deg, out position, out rotation);
        }

        /// <summary>Sets a car on the road under its wheels, tilted to suit (the bridge has a hump).</summary>
        void Stand(Car c, Vector3 at, float yaw, out Vector3 position, out Quaternion rotation)
        {
            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float front = RoadAt(c, at + forward * Axle), back = RoadAt(c, at - forward * Axle);
            c.Y = (front + back) / 2f;
            position = new Vector3(at.x, c.Y, at.z);
            rotation = Quaternion.Euler(-Mathf.Atan2(front - back, Axle * 2f) * Mathf.Rad2Deg, yaw, 0f);
        }

        float RoadAt(Car c, Vector3 at)
        {
            at.y = c.Y + 1.2f;
            float best = float.MinValue;
            int n = Physics.RaycastNonAlloc(at, Vector3.down, under, 3f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (under[i].collider.attachedRigidbody == null) best = Mathf.Max(best, under[i].point.y);
            return best > float.MinValue ? best : OutsideBuilder.RoadY;
        }

        void Drive(Car c, float dt)
        {
            if (c.Next == null && c.Path.Count - 1 - c.At < HalfCar + 14f) Choose(c);
            if (c.Holding >= 0 && c.At - HalfCar > c.ClearAt) Release(c);
            if (c.Next != null && c.Holding < 0) Enter(c, dt);

            // As fast as the bends, the end of the road we're allowed onto, and whatever is in front let us go
            float speed = Cruise;
            Spot now = (On(c.Path, c.At + 0.5f) - On(c.Path, c.At - 0.5f)).Unit;
            for (float d = 2f; d <= 10f && c.At + d + 1f < c.Path.Count; d += 2f)
            {
                Spot then = (On(c.Path, c.At + d + 0.5f) - On(c.Path, c.At + d - 0.5f)).Unit;
                float bend = Mathf.Acos(Mathf.Clamp(Spot.Dot(now, then), -1f, 1f)) * Mathf.Rad2Deg;
                float through = Mathf.Lerp(Cruise, 3.2f, bend / 50f);
                speed = Mathf.Min(speed, Mathf.Sqrt(through * through + 2f * 2.5f * Mathf.Max(0f, d - 4f)));
            }
            speed = Mathf.Min(speed, Within(c.Path.Count - 1 - c.At - HalfCar));
            if (Time.time >= c.NextLook)
            {
                c.NextLook = Time.time + 0.1f;
                c.Free = LookAhead(c);
            }
            else c.Free -= c.Speed * dt;
            speed = Mathf.Min(speed, Within(c.Free - StopGap));

            c.Speed = Mathf.MoveTowards(c.Speed, speed, (speed > c.Speed ? 2.5f : 9f) * dt);
            c.At += c.Speed * dt;
            Pose(c, out var position, out var rotation);
            c.Body.MovePosition(position);
            c.Body.MoveRotation(rotation);

            // Forget the road behind us
            int spare = (int)(c.At - HalfCar) - 8;
            if (spare > 20) { c.Path.RemoveRange(0, spare); c.At -= spare; c.ClearAt -= spare; }
        }

        /// <summary>The speed from which we can stop in this distance.</summary>
        static float Within(float distance) => distance <= 0.05f ? 0f : Mathf.Sqrt(2f * 4f * distance);

        /// <summary>Picks where to go next, keeping off roads where someone has left a car in the lane.</summary>
        void Choose(Car c)
        {
            var ok = new List<Lane>();
            foreach (var l in TownRoutes.Junctions[c.Lane.To].Out) if (TownRoutes.CanTurn(c.Lane, l)) ok.Add(l);
            var clear = ok.FindAll(l => !Clogged(l));
            if (clear.Count > 0) ok = clear;
            c.Next = ok[rng.Next(ok.Count)];
            c.Waited = 0f;
        }

        bool Clogged(Lane lane)
        {
            for (int i = 1; i < lane.Points.Count; i += 2)
            {
                Spot s = lane.Points[i];
                int n = Physics.OverlapSphereNonAlloc(new Vector3(s.X, 0.8f, s.Z), 0.8f, near, ~(1 << Destruction.DebrisLayer), QueryTriggerInteraction.Ignore);
                for (int k = 0; k < n; k++)
                {
                    var body = near[k].attachedRigidbody;
                    if (body == null || !body.TryGetComponent<Knockable>(out var what) || !what.isCar || what.BeingDriven) continue;
                    bool traffic = false;
                    foreach (var o in cars) if (!o.Lost && o.Body == body) traffic = true;
                    if (!traffic) return true;
                }
            }
            return false;
        }

        /// <summary>At the end of a lane: goes on across the junction if it's our turn and there's room beyond it.</summary>
        void Enter(Car c, float dt)
        {
            if (c.Path.Count - 1 - c.At > HalfCar + 9f) return;
            int id = c.Lane.To;
            var junction = TownRoutes.Junctions[id];
            // Only whoever is at the front of the queue can claim the junction, or the two of them would wait for each other
            foreach (var o in cars) if (o != c && !o.Lost && o.Lane == c.Lane && o.Path.Count - o.At < c.Path.Count - c.At) return;
            c.Waited += dt;

            Spot first = c.Next.Points[0], onwards = (c.Next.Points[1] - first).Unit;
            foreach (var o in cars)
            {
                if (o == c || o.Go == null || c.Waited > 20f) continue;
                Spot at = new Spot(o.T.position.x, o.T.position.z) - first;
                float along = Spot.Dot(at, onwards);
                if (along > -2f && along < 7f && (at - onwards * along).Length < 1.8f && (o.Lost || o.Speed < 2f)) return;
            }

            if (junction.Ring < 0)
            {
                if (held.TryGetValue(id, out var by) && by != c) return;
            }
            else
            {
                // Give way to anyone already going round who'd meet us, and don't fill it up
                var ring = TownPlan.Rings[junction.Ring];
                float lane = TownRoutes.RingLane(junction.Ring), clear = junction.Ring == 0 ? 13f : 30f;
                double mine = TownRoutes.Angle(c.Path[c.Path.Count - 1] - junction.At);
                int round = 0;
                foreach (var o in cars)
                {
                    if (o == c || o.Lost) continue;
                    Spot at = new Spot(o.T.position.x, o.T.position.z) - junction.At;
                    if (at.Length > ring.r + 0.5f && o.Holding != id) continue;
                    round++;
                    double behind = (mine - TownRoutes.Angle(at) + System.Math.PI * 4) % (System.Math.PI * 2);
                    if (behind * lane < clear || (System.Math.PI * 2 - behind) * lane < 8f) return;
                }
                foreach (var (at, vehicle) in players)
                {
                    if (vehicle == null || Mathf.Abs(vehicle.Speed) < 1f) continue;
                    Spot there = new Spot(at.x, at.z) - junction.At;
                    if (there.Length > ring.r) continue;
                    double behind = (mine - TownRoutes.Angle(there) + System.Math.PI * 4) % (System.Math.PI * 2);
                    if (behind * lane < clear * 1.3f) return;
                }
                if (round >= (junction.Ring == 0 ? 3 : 8)) return;
            }

            c.Holding = id;
            if (junction.Ring < 0) held[id] = c;
            c.Path.AddRange(TownRoutes.Turn(c.Lane, c.Next));
            c.ClearAt = c.Path.Count;
            c.Path.AddRange(c.Next.Points);
            c.Lane = c.Next;
            c.Next = null;
        }

        void Release(Car c)
        {
            if (c.Holding >= 0 && held.TryGetValue(c.Holding, out var by) && by == c) held.Remove(c.Holding);
            c.Holding = -1;
        }

        /// <summary>Clear distance in front of the bumper, following the road round.</summary>
        float LookAhead(Car c)
        {
            float reach = HalfCar + StopGap + 2f + c.Speed * c.Speed / 7f;
            c.Shove = Mathf.Max(0f, c.Shove - 0.1f);
            for (float d = HalfCar + 0.6f; d < reach; d += 1.3f)
            {
                if (c.At + d > c.Path.Count - 1) break;
                Spot s = On(c.Path, c.At + d);
                int n = Physics.OverlapSphereNonAlloc(new Vector3(s.X, c.Y + 0.95f, s.Z), 0.9f, near, ~(1 << Destruction.DebrisLayer), QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var col = near[i];
                    if (col.transform.IsChildOf(c.T)) continue;
                    var body = col.attachedRigidbody;
                    bool person = col is CharacterController || col is CapsuleCollider;     // (nothing else is that shape)
                    if (body == null && !person) continue;                  // walls and such are never in the lane
                    if (person) { c.Blocked = 0f; return d - HalfCar; }
                    if (c.Shove > 0f) continue;

                    c.Blocked = c.Speed < 0.2f ? c.Blocked + 0.1f : 0f;
                    Car other = null;
                    foreach (var o in cars) if (!o.Lost && o.Body == body) other = o;
                    var k = body.GetComponent<Knockable>();
                    bool driven = other == null && k != null && k.BeingDriven;
                    // Two of us in each other's way for ages: one squeezes past. Wreckage and abandoned cars: push through
                    if (!driven && (other != null ? c.Blocked > 25f && c.Index < other.Index : c.Blocked > 10f))
                    {
                        c.Shove = 3f;
                        c.Blocked = 0f;
                        if (other == null && k != null) k.Release(c.T.forward * k.Mass * 2.5f, body.worldCenterOfMass);
                        continue;
                    }
                    return d - HalfCar;
                }
            }
            c.Blocked = 0f;
            return 100f;
        }

        void Lose(Car c)
        {
            Release(c);
            c.Lost = true;
            c.LostSince = Time.time;
        }

        /// <summary>Puts a car that was taken or hit back on the road, once it's been left alone and nobody would see.</summary>
        void MaybeReturn(Car c)
        {
            if (Time.time - c.LostSince < 90f || Time.frameCount % 30 != c.Index) return;
            if (c.Knock.BeingDriven) { c.LostSince = Time.time; return; }
            if (!Hidden(c.T.position)) return;
            var lane = TownRoutes.Lanes[rng.Next(TownRoutes.Lanes.Count)];
            if (lane.Points.Count < 14) return;
            Spot s = lane.Points[lane.Points.Count / 2];
            var at = new Vector3(s.X, 0f, s.Z);
            if (!Hidden(at)) return;
            foreach (var o in cars) if (o != c && o.Go != null && (o.T.position - at).sqrMagnitude < 150f) return;
            if (Clogged(lane)) return;
            c.Y = 0f;
            Place(c, lane, lane.Points.Count / 2f);
        }

        bool Hidden(Vector3 at)
        {
            foreach (var (p, _) in players) if ((p - at).sqrMagnitude < 75f * 75f) return false;
            return true;
        }

        // ------------------------------------------------------------------ walking
        static float GroundAt(Vector3 at, float last)
            => Physics.Raycast(new Vector3(at.x, last + 0.9f, at.z), Vector3.down, out var hit, 2.5f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore)
               && hit.rigidbody == null ? hit.point.y : last;

        void Stroll(Person p, float dt)
        {
            p.Scared = Mathf.Max(0f, p.Scared - dt);
            Vector3 at = p.T.position;
            if (p.Down <= 0f)
            {
                Spot goal = TownRoutes.PathPoints[p.Going], came = TownRoutes.PathPoints[p.Came];
                Spot way = (goal - came).Unit;
                // Keep a little to the left, so people coming the other way have room
                Vector3 to = new Vector3(goal.X - way.Z * p.Side - at.x, 0f, goal.Z + way.X * p.Side - at.z);
                if (to.magnitude < 0.35f) { Onwards(p); return; }

                float wanted = p.Scared > 0f ? 4.4f : p.Walk;
                if (p.Crossing && p.Scared <= 0f && p.Wait < 8f && !TownRoutes.OnRoad(new Spot(at.x, at.z)) && TrafficNear(p))
                {
                    p.Wait += dt;
                    wanted = 0f;
                }
                else if (p.Wait < 2f && InTheWay(at, to.normalized)) { p.Wait += dt; wanted = 0f; }
                else if (!p.Crossing) p.Wait = Mathf.Max(0f, p.Wait - dt * 0.5f);

                p.Speed = Mathf.MoveTowards(p.Speed, wanted, 5f * dt);
                at += to.normalized * Mathf.Min(p.Speed * dt, to.magnitude);
                p.T.rotation = Quaternion.RotateTowards(p.T.rotation, Quaternion.LookRotation(to), 300f * dt);
            }
            else
            {
                p.Speed = 0f;
                Slide(p, ref at, dt);
            }
            if ((Time.frameCount + p.Index) % 3 == 0) p.Y = GroundAt(at, p.Y);
            at.y = Mathf.MoveTowards(at.y, p.Y, 2f * dt);
            p.T.position = at;
            p.Anim.remoteSpeed = p.Speed;
        }

        /// <summary>Carried along by whatever hit them, unless a wall is in the way.</summary>
        static void Slide(Person p, ref Vector3 at, float dt)
        {
            if (p.Slide.sqrMagnitude < 0.01f) return;
            Vector3 step = p.Slide * dt;
            if (Physics.Raycast(at + Vector3.up * 0.5f, step.normalized, step.magnitude + 0.5f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore)) p.Slide = Vector3.zero;
            else at += step;
            p.Slide *= Mathf.Exp(-3f * dt);
        }

        /// <summary>Reached a corner: picks another way on, turning back only at a dead end.</summary>
        void Onwards(Person p)
        {
            int came = p.Came, here = p.Going, choices = 0;
            p.Came = here;
            p.Wait = 0f;
            foreach (var w in ways[here]) if (w.to != came) choices++;
            int pick = choices > 0 ? rng.Next(choices) : 0;
            foreach (var w in ways[here])
            {
                if (choices > 0 && w.to == came) continue;
                if (pick-- > 0) continue;
                p.Going = w.to;
                p.Crossing = w.crossing;
                return;
            }
            (p.Going, p.Crossing) = (came, false);
        }

        bool TrafficNear(Person p)
        {
            Spot middle = Spot.Lerp(TownRoutes.PathPoints[p.Came], TownRoutes.PathPoints[p.Going], 0.5f);
            foreach (var c in cars) if (!c.Lost && Coming(c.T, c.Speed, middle)) return true;
            foreach (var (_, vehicle) in players) if (vehicle != null && Coming(vehicle.transform, vehicle.Speed, middle)) return true;
            return false;
        }

        static bool Coming(Transform t, float speed, Spot to)
        {
            var gap = new Vector3(to.X - t.position.x, 0f, to.Z - t.position.z);
            return Mathf.Abs(speed) > 0.8f && gap.sqrMagnitude < 17f * 17f && Vector3.Dot(gap, t.forward * Mathf.Sign(speed)) > -3f;
        }

        bool InTheWay(Vector3 at, Vector3 way)
        {
            foreach (var (p, vehicle) in players)
            {
                Vector3 gap = p - at;
                gap.y = 0f;
                if (gap.magnitude < (vehicle == null ? 0.9f : 2.6f) && Vector3.Dot(gap, way) > 0f) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ trouble
        /// <summary>Everyone within earshot runs, away from it if they can.</summary>
        public void Frighten(Vector3 from, float distance)
        {
            if (following) return;
            foreach (var p in people)
            {
                Vector3 away = p.T.position - from;
                if (away.sqrMagnitude > distance * distance) continue;
                if (p.Scared <= 0f && !p.Crossing)
                {
                    Spot goal = TownRoutes.PathPoints[p.Going];
                    if (Vector3.Dot(new Vector3(goal.X, 0f, goal.Z) - p.T.position, away) < 0f) (p.Came, p.Going) = (p.Going, p.Came);
                }
                p.Scared = Random.Range(6f, 10f);
            }
        }

        /// <summary>A shot has hit something: true if it was a person (who falls over).</summary>
        public bool Struck(Collider what, Vector3 push)
        {
            if (!bySolid.TryGetValue(what, out var p)) return false;
            Topple(p, push, true);
            return true;
        }

        /// <summary>Whether this is one of the cars driving round, and how fast it's going.</summary>
        public bool IsTraffic(Collider what, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            var body = what.attachedRigidbody;
            if (body == null) return false;
            foreach (var c in cars)
            {
                if (c.Lost || c.Body != body) continue;
                velocity = c.T.forward * c.Speed;
                return true;
            }
            return false;
        }

        public void Blast(Vector3 at, float reach)
        {
            foreach (var p in people)
            {
                Vector3 away = p.T.position - at;
                if (away.sqrMagnitude < reach * reach) Topple(p, away.normalized * 7f, true);
            }
            Frighten(at, 60f);
        }

        /// <summary>Host: another player knocked someone over or hit a traffic car.</summary>
        public void StruckByOther(bool person, int index, Vector3 push)
        {
            if (following) return;
            if (person) { if (index < people.Count) Topple(people[index], push, false); }
            else if (index < cars.Count && !cars[index].Lost && cars[index].Go != null)
                cars[index].Knock.Release(push * cars[index].Knock.Mass, cars[index].T.position + Vector3.up * 0.6f);
        }

        void Topple(Person p, Vector3 push, bool byUs)
        {
            if (p.Down > 0f) return;
            push.y = 0f;
            p.Down = Random.Range(4.5f, 7f);
            p.Slide = Vector3.ClampMagnitude(push, 9f);
            p.Solid.enabled = false;
            if (push.sqrMagnitude > 0.01f) p.T.rotation = Quaternion.LookRotation(-push);          // falls backwards
            if (following && byUs) Multiplayer.Instance.TellStruck(true, p.Index, push);
        }

        /// <summary>Lies down and gets up again.</summary>
        static void Fall(Person p, float dt)
        {
            if (p.Down > 0f)
            {
                p.Down -= dt;
                if (p.Down <= 0f)
                {
                    p.Solid.enabled = true;
                    p.Scared = 8f;
                }
            }
            bool lying = p.Down > 0.8f;
            if (!lying && p.Lie <= 0f) return;
            p.Lie = Mathf.MoveTowards(p.Lie, lying ? 1f : 0f, dt * (lying ? 3.5f : 1.4f));
            float eased = p.Lie * p.Lie * (3f - 2f * p.Lie);
            p.Model.transform.localRotation = Quaternion.Euler(-86f * eased, 0f, 0f);
            p.Model.transform.localPosition = new Vector3(0f, 0.14f * eased, 0f);
        }

        // ------------------------------------------------------------------ sharing it
        /// <summary>Host: where everything is, in under 300 bytes.</summary>
        public void Write(BinaryWriter w)
        {
            w.Write((byte)cars.Count);
            foreach (var c in cars)
            {
                bool gone = c.Lost || c.Go == null;
                w.Write(gone ? (byte)255 : (byte)Mathf.Clamp(c.Speed * 10f, 0f, 250f));
                if (!gone) WritePlace(w, c.T);
            }
            w.Write((byte)people.Count);
            foreach (var p in people)
            {
                w.Write(p.Down > 0f ? (byte)255 : (byte)Mathf.Clamp(p.Speed * 40f, 0f, 250f));
                WritePlace(w, p.T);
            }
        }

        static void WritePlace(BinaryWriter w, Transform t)
        {
            w.Write((short)Mathf.Clamp(t.position.x * 100f, short.MinValue, short.MaxValue));
            w.Write((short)Mathf.Clamp(t.position.z * 100f, short.MinValue, short.MaxValue));
            w.Write((byte)((int)(t.eulerAngles.y * 256f / 360f) & 255));
        }

        static (Vector3 at, float yaw) ReadPlace(BinaryReader r)
        {
            float x = r.ReadInt16() / 100f, z = r.ReadInt16() / 100f;
            return (new Vector3(x, 0f, z), r.ReadByte() * 360f / 256f);
        }

        public void Read(BinaryReader r)
        {
            int n = r.ReadByte();
            for (int i = 0; i < n; i++)
            {
                byte speed = r.ReadByte();
                var c = i < cars.Count ? cars[i] : null;
                if (speed == 255)
                {
                    // Taken by someone (which we hear about separately), or knocked out of the traffic
                    if (c == null || c.Lost || c.Go == null) continue;
                    Lose(c);
                    if (!c.Knock.BeingDriven) c.Knock.Release(c.T.forward * c.Speed * c.Knock.Mass, c.T.position + Vector3.up * 0.6f);
                    continue;
                }
                var (at, yaw) = ReadPlace(r);
                if (c == null || c.Go == null) continue;
                if (c.Lost)
                {
                    // Back in the traffic, unless the host just hasn't heard yet that we hit it or got into it
                    if (c.Knock.BeingDriven || Time.time - c.LostSince < 2f) continue;
                    c.Lost = false;
                    c.Knock.Settle();
                    c.Body.isKinematic = true;
                    c.T.position = at;
                    c.Y = 0f;
                }
                c.Body.interpolation = RigidbodyInterpolation.None;     // it's placed every frame instead
                c.Speed = speed / 10f;
                c.From = Flat(c.T.position - at).sqrMagnitude > 200f ? at : c.T.position;
                c.YawFrom = c.T.eulerAngles.y;
                (c.To, c.YawTo, c.HeardAt) = (at, yaw, Time.time);
            }
            n = r.ReadByte();
            for (int i = 0; i < n; i++)
            {
                byte speed = r.ReadByte();
                var (at, yaw) = ReadPlace(r);
                if (i >= people.Count) continue;
                var p = people[i];
                p.From = Flat(p.T.position - at).sqrMagnitude > 100f ? at : p.T.position;
                p.YawFrom = p.T.eulerAngles.y;
                (p.To, p.YawTo, p.HeardAt) = (at, yaw, Time.time);
                p.SpeedTo = speed == 255 ? 0f : speed / 40f;
                if (speed == 255 && p.Down <= 0f) { p.Down = 6f; p.Solid.enabled = false; }
                else if (speed != 255 && p.Down > 0f && p.Down < 4f) p.Down = 0.001f;        // the host has them up again
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void ShowCar(Car c)
        {
            if (c.HeardAt <= 0f) return;
            float t = Mathf.Clamp((Time.time - c.HeardAt) / SendInterval, 0f, 1.5f);
            Stand(c, Vector3.LerpUnclamped(c.From, c.To, t), c.YawFrom + Mathf.DeltaAngle(c.YawFrom, c.YawTo) * Mathf.Min(t, 1f), out var position, out var rotation);
            c.T.SetPositionAndRotation(position, rotation);
        }

        void ShowPerson(Person p)
        {
            if (p.HeardAt <= 0f) return;
            float t = Mathf.Clamp((Time.time - p.HeardAt) / SendInterval, 0f, 1.5f);
            Vector3 at = Vector3.LerpUnclamped(p.From, p.To, t);
            if ((Time.frameCount + p.Index) % 3 == 0) p.Y = GroundAt(at, p.Y);
            at.y = Mathf.MoveTowards(p.T.position.y, p.Y, 2f * Time.deltaTime);
            p.T.SetPositionAndRotation(at, Quaternion.Euler(0f, Mathf.LerpAngle(p.YawFrom, p.YawTo, t), 0f));
            p.Speed = Mathf.MoveTowards(p.Speed, p.SpeedTo, 8f * Time.deltaTime);
            p.Anim.remoteSpeed = p.Speed;
        }

        /// <summary>The host has gone: carry on by ourselves from where everything is now.</summary>
        void TakeOver()
        {
            foreach (var c in cars)
            {
                if (c.Lost || c.Go == null) continue;
                Lane best = null;
                int at = 0;
                float bestScore = float.MaxValue;
                Vector3 here = c.T.position, forward = c.T.forward;
                foreach (var l in TownRoutes.Lanes)
                    for (int i = 3; i < l.Points.Count - 3; i++)
                    {
                        Spot s = l.Points[i], way = (l.Points[i + 1] - s).Unit;
                        var there = new Vector3(s.X, 0f, s.Z);
                        float score = Flat(there - here).magnitude + 20f * (1f - (way.X * forward.x + way.Z * forward.z));
                        if (score >= bestScore) continue;
                        foreach (var o in cars) if (o.Index < c.Index && !o.Lost && Flat(there - o.T.position).sqrMagnitude < 36f) score += 100f;
                        if (score < bestScore) { bestScore = score; best = l; at = i; }
                    }
                Place(c, best, at);
            }
            foreach (var p in people)
            {
                // Head for the nearest corner and go on from there
                float nearest = float.MaxValue;
                for (int i = 0; i < ways.Length; i++)
                {
                    if (ways[i].Count == 0) continue;
                    Spot s = TownRoutes.PathPoints[i];
                    float d = Flat(new Vector3(s.X, 0f, s.Z) - p.T.position).sqrMagnitude;
                    if (d < nearest) { nearest = d; p.Going = i; }
                }
                p.Came = ways[p.Going].Count > 0 ? ways[p.Going][0].to : p.Going;
                p.Crossing = false;
            }
        }
    }
}
