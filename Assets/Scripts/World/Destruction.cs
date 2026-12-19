using System.Collections.Generic;
using UnityEngine;

namespace OfficeSupply
{
    public enum BreakKind : byte { Dig, Smash, Blast, Wreck, Collapse }

    /// <summary>One thing that was broken, in enough detail to break it again in another copy of the town.</summary>
    public struct Break
    {
        public uint Id;
        public BreakKind Kind;
        public Vector3 At, Push;            // (Blast: reach and throwing speed. Collapse: size of the region)
        public float Size;                  // radius of the hole, or longest side of the part
        public ushort Count;                // bits of debris, or which prop
        public byte Flags, Seed;
    }

    /// <summary>
    /// Makes the town breakable. Every fixed piece of scenery is a "part": bullets, rockets and vehicles cut holes in
    /// big ones and smash small ones, throwing debris. Whatever is left then has to be held up: parts that no longer
    /// connect to the ground fall, and a stretch of building that has lost most of its walls and columns at ground
    /// level comes down. Only the ground itself, the river bridge and the snow slope can't be broken.
    ///
    /// The scene builder records the parts (<see cref="Index"/>), because once the scenery has been batched for drawing
    /// a part can no longer tell what shape it is. Nothing here is permanent: playing again restores the town.
    ///
    /// Everything that breaks something goes through <see cref="Commit"/> as a <see cref="Break"/>, which is also sent to
    /// the other players and kept for anyone who joins later. The same breaks leave the same holes in every copy of the
    /// town; only the debris differs.
    /// </summary>
    public class Destruction : MonoBehaviour
    {
        enum Kind : byte { Box, Cylinder, Ball, Mesh, Text }

        /// <summary>Bits of rubble too small to matter: the player, vehicles and camera pass through them.</summary>
        public const int DebrisLayer = 8;

        public static Destruction Instance { get; private set; }

        [SerializeField, HideInInspector] MeshRenderer[] renderers;
        [SerializeField, HideInInspector] byte[] kinds;
        [SerializeField, HideInInspector] Mesh[] meshes;        // only filled in for shapes that aren't primitives

        sealed class Part
        {
            public MeshRenderer R;
            public Collider Col;
            public Kind Kind;
            public Mesh Mesh;
            public Vector3 Pos, Size;
            public Quaternion Rot;
            public Bounds B;
            public bool Alive = true, Anchored, Leaf, Glass, Made;
            public float Wear;
            public Vector3 WearAt;
            public int Seen, Flood;

            public float Longest => Mathf.Max(Size.x, Mathf.Max(Size.y, Size.z));
            public float Volume => Size.x * Size.y * Size.z;
            public Vector3 ToLocal(Vector3 p) => Quaternion.Inverse(Rot) * (p - Pos);
            public Vector3 ToWorld(Vector3 p) => Pos + Rot * p;
            /// <summary>Ground area of a wall or column that could be holding something up.</summary>
            public float Footing => Kind != Kind.Mesh && Kind != Kind.Text && !Leaf && !Glass && B.min.y <= GroundY && B.max.y >= 2f ? B.size.x * B.size.z : 0f;
        }

        struct Loose { public GameObject Go; public float End; public Vector3 Scale; public bool Big; }
        struct Puff { public Transform T; public Renderer R; public float Start, Life, Size; public Vector3 Drift; }

        const float GroundY = 0.3f, Cell = 4f, Touch = 0.08f, MinPiece = 0.15f;
        const int MaxBig = 350, MaxSmall = 350, MaxMade = 7000, MaxFlood = 6000;
        const float Window = 18f;               // a collapse takes a stretch of building this wide

        readonly Dictionary<long, List<Part>> grid = new Dictionary<long, List<Part>>();
        readonly Dictionary<Collider, Part> byCollider = new Dictionary<Collider, Part>();
        readonly List<(Rect area, float size)> lostFootings = new List<(Rect, float)>();
        readonly List<(Bounds where, bool mine)> checks = new List<(Bounds, bool)>();
        readonly List<Loose> loose = new List<Loose>();
        readonly List<Puff> puffs = new List<Puff>();
        readonly Dictionary<Knockable, float> battered = new Dictionary<Knockable, float>();
        readonly List<(float at, Knockable k)> fuses = new List<(float, Knockable)>();
        readonly Collider[] overlap = new Collider[512];
        readonly RaycastHit[] rays = new RaycastHit[16];
        readonly List<Part> found = new List<Part>(), near = new List<Part>();
        MaterialPropertyBlock block;
        Light[] lights;
        Transform bin;
        Gun gun;
        Material dustMat;
        AudioClip crack, shatter, rumble;
        Mesh cube, cylinder, ball;
        int seen, flood, made;
        float nextCheck, nextSound;

        // ------------------------------------------------------------------ sharing what's broken
        const byte ChipCut = 1, SquareCut = 2, GlassCut = 4;

        readonly List<Break> log = new List<Break>();
        readonly HashSet<uint> known = new HashSet<uint>();
        readonly Queue<Break> past = new Queue<Break>();
        readonly float[] rough = new float[6];          // how ragged the hole being cut is
        Knockable[] props = new Knockable[0];
        bool echo, quiet;                               // doing what another player did; catching up, without the noise
        ulong? culprit;
        byte seed;

        /// <summary>Everything broken so far.</summary>
        public IReadOnlyList<Break> Log => log;

        /// <summary>Numbers the props and cars in an order every copy of the game agrees on. Call once they're all made.</summary>
        public void Number()
        {
            var list = new List<Knockable>(FindObjectsByType<Knockable>(FindObjectsInactive.Include));
            list.Sort((a, b) =>
            {
                int by = string.CompareOrdinal(a.name, b.name);
                Vector3 p = a.transform.position, q = b.transform.position;
                return by != 0 ? by : p.x != q.x ? p.x.CompareTo(q.x) : p.z != q.z ? p.z.CompareTo(q.z) : p.y.CompareTo(q.y);
            });
            props = list.ToArray();
        }

        /// <summary>This player has broken something: does it here and tells everyone else.</summary>
        void Commit(Break b)
        {
            b.Id = unchecked((uint)Random.Range(int.MinValue, int.MaxValue));
            b.Seed = (byte)Random.Range(0, 256);
            known.Add(b.Id);
            log.Add(b);
            if (Multiplayer.Instance != null) Multiplayer.Instance.TellBroke(b);
            Run(b, false, false, null);
        }

        /// <summary>Another player broke something, now or before we joined.</summary>
        public void Receive(Break b, ulong from, bool before)
        {
            if (!known.Add(b.Id)) return;
            log.Add(b);
            if (before || cube == null) past.Enqueue(b);
            else Run(b, true, false, from);
        }

        void Run(Break b, bool theirs, bool silently, ulong? by)
        {
            var was = (echo, quiet, culprit, seed);             // (an explosion can wreck things, which comes back in here)
            (echo, quiet, culprit, seed) = (theirs, silently, by, b.Seed);
            switch (b.Kind)
            {
                case BreakKind.Dig:
                    bool chip = (b.Flags & ChipCut) != 0, square = (b.Flags & SquareCut) != 0;
                    Dig(b.At, b.Size, b.Push, b.Count, chip, square);
                    if (chip) Puffs(b.At, 0.7f, 2);
                    else if (square) Puffs(b.At, 1.6f, 4);
                    Sound((b.Flags & GlassCut) != 0 ? shatter : crack, b.At, square ? 1f : 0.7f);
                    break;

                case BreakKind.Smash:
                    var p = PartAt(b.At, b.Size);
                    if (p == null) break;
                    Smash(p, b.Push, b.Count);
                    Sound(p.Glass ? shatter : crack, b.At, 0.6f);
                    Disturbed(p.B);
                    break;

                case BreakKind.Blast:
                    Explode(b.At, b.Size, b.Push.x, b.Push.y);
                    break;

                case BreakKind.Wreck:
                    var k = b.Count < props.Length ? props[b.Count] : null;
                    if (k != null && !k.BeingDriven) Wreck(k, b.Push);
                    break;

                case BreakKind.Collapse:
                    Collapse(new Bounds(b.At, b.Push));
                    break;
            }
            (echo, quiet, culprit, seed) = was;
        }

        Part PartAt(Vector3 at, float longest)
        {
            Query(new Bounds(at, Vector3.one * 0.1f), found);
            Part best = null;
            float nearest = 0.03f * 0.03f;
            foreach (var p in found)
            {
                float d = (p.Pos - at).sqrMagnitude;
                if (p.Alive && d < nearest && Mathf.Abs(p.Longest - longest) < 0.03f) { nearest = d; best = p; }
            }
            return best;
        }

        // ------------------------------------------------------------------ setting up
        /// <summary>Records every fixed part under this object. Call before batching, once everything is built.</summary>
        public void Index()
        {
            var rs = new List<MeshRenderer>();
            var ks = new List<byte>();
            var ms = new List<Mesh>();
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponentInParent<Rigidbody>(true) != null || IsGround(r)) continue;
                var filter = r.GetComponent<MeshFilter>();
                var mesh = filter != null ? filter.sharedMesh : null;
                Kind kind;
                if (r.GetComponent<TextMesh>() != null) kind = Kind.Text;
                else if (mesh == null) continue;
                else if (mesh.name == "Cube") kind = Kind.Box;
                else if (mesh.name == "Cylinder") kind = Kind.Cylinder;
                else if (mesh.name == "Sphere") kind = Kind.Ball;
                else kind = Kind.Mesh;
                rs.Add(r);
                ks.Add((byte)kind);
                ms.Add(kind == Kind.Mesh ? mesh : null);
            }
            renderers = rs.ToArray();
            kinds = ks.ToArray();
            meshes = ms.ToArray();
        }

        /// <summary>Ground and anything that would leave the player stranded if it went.</summary>
        static bool IsGround(MeshRenderer r)
        {
            var b = r.bounds;
            if (b.max.y <= 0.06f) return true;
            if (b.min.y < 0.1f && b.max.y < 0.6f && Mathf.Min(b.size.x, b.size.z) > 1.5f) return true;      // lawns, islands, kerbs
            if (r.name == "Slope" || r.name == "RunOut" || r.name == "Water") return true;
            for (var t = r.transform.parent; t != null; t = t.parent)
                if (t.name.Contains("Bridge")) return true;
            return false;
        }

        void Awake() => Instance = this;

        void Start()
        {
            if (renderers == null) return;
            block = new MaterialPropertyBlock();
            cube = PrimitiveMesh(PrimitiveType.Cube);
            cylinder = PrimitiveMesh(PrimitiveType.Cylinder);
            ball = PrimitiveMesh(PrimitiveType.Sphere);
            bin = new GameObject("Debris").transform;
            lights = GetComponentsInChildren<Light>();
            dustMat = Palette.Create("Dust", new Palette.Spec { color = new Color(0.72f, 0.69f, 0.64f, 0.5f), transparent = true, emission = Color.black });
            crack = Gun.MakeShot("Crack", 0.25f, 0.7f, 25f, 0.12f);
            shatter = Gun.MakeShot("Shatter", 0.5f, 0.5f, 11f, 0.9f);
            rumble = Gun.MakeShot("Rumble", 3f, 1.5f, 1.6f, 0.02f);
            Physics.IgnoreLayerCollision(DebrisLayer, 2);
            Physics.IgnoreLayerCollision(DebrisLayer, DebrisLayer);

            var all = new List<Part>(renderers.Length);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                var t = r.transform;
                var part = new Part { R = r, Kind = (Kind)kinds[i], Mesh = meshes[i], Col = r.GetComponent<Collider>(), B = r.bounds, Pos = t.position, Rot = t.rotation };
                Vector3 s = t.lossyScale;
                if (part.Kind == Kind.Text) { part.Pos = part.B.center; part.Rot = Quaternion.identity; part.Size = part.B.size; }
                else if (part.Kind == Kind.Mesh) part.Size = part.B.size;
                else part.Size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y) * (part.Kind == Kind.Cylinder ? 2f : 1f), Mathf.Abs(s.z));
                Register(part);
                all.Add(part);
            }

            // Anything the builders left hovering stays put until it's hit itself, rather than falling at the first touch
            var queue = new Queue<Part>();
            flood++;
            foreach (var p in all)
                if (!p.Leaf && p.B.min.y <= GroundY) { p.Flood = flood; queue.Enqueue(p); }
            while (queue.Count > 0)
            {
                Neighbours(queue.Dequeue());
                foreach (var n in near)
                    if (n.Flood != flood) { n.Flood = flood; if (!n.Leaf) queue.Enqueue(n); }
            }
            foreach (var p in all) p.Anchored = p.Flood != flood && !p.Leaf;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        static Mesh PrimitiveMesh(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            go.SetActive(false);
            Destroy(go);
            return mesh;
        }

        // ------------------------------------------------------------------ the parts and where they are
        static long Key(int x, int y, int z) => ((long)(x + 4096) << 32) | ((long)(y + 512) << 16) | (uint)(z + 4096);
        static int At(float v) => Mathf.FloorToInt(v / Cell);

        void Register(Part p)
        {
            var mat = p.R.sharedMaterial;
            p.Glass = p.Kind != Kind.Text && mat != null && (mat.renderQueue >= 3000 || mat.name.Contains("Window"));
            p.Leaf = p.Kind == Kind.Text || p.Col == null && Mathf.Min(p.Size.x, Mathf.Min(p.Size.y, p.Size.z)) < 0.04f;
            if (p.Col != null) byCollider[p.Col] = p;
            for (int x = At(p.B.min.x); x <= At(p.B.max.x); x++)
                for (int y = At(p.B.min.y); y <= At(p.B.max.y); y++)
                    for (int z = At(p.B.min.z); z <= At(p.B.max.z); z++)
                    {
                        long key = Key(x, y, z);
                        if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<Part>();
                        list.Add(p);
                    }
        }

        void Query(Bounds b, List<Part> into)
        {
            into.Clear();
            seen++;
            for (int x = At(b.min.x); x <= At(b.max.x); x++)
                for (int y = At(b.min.y); y <= At(b.max.y); y++)
                    for (int z = At(b.min.z); z <= At(b.max.z); z++)
                    {
                        if (!grid.TryGetValue(Key(x, y, z), out var list)) continue;
                        foreach (var p in list)
                            if (p.Seen != seen) { p.Seen = seen; if (p.B.Intersects(b)) into.Add(p); }
                    }
        }

        void Neighbours(Part p)
        {
            var b = p.B;
            b.Expand(Touch * 2f);
            Query(b, near);
        }

        /// <summary>Takes a part out of the world.</summary>
        void Hide(Part p)
        {
            if (!p.Alive) return;
            p.Alive = false;
            for (int x = At(p.B.min.x); x <= At(p.B.max.x); x++)
                for (int y = At(p.B.min.y); y <= At(p.B.max.y); y++)
                    for (int z = At(p.B.min.z); z <= At(p.B.max.z); z++)
                        if (grid.TryGetValue(Key(x, y, z), out var list)) list.Remove(p);
            if (p.Col != null) { byCollider.Remove(p.Col); p.Col.enabled = false; }
            float footing = p.Footing;
            if (!p.Made && footing > 0f) lostFootings.Add((Rect.MinMaxRect(p.B.min.x, p.B.min.z, p.B.max.x, p.B.max.z), footing));
            foreach (var l in lights)
                if (l != null && l.enabled && (l.transform.position - p.Pos).sqrMagnitude < 0.5f) l.enabled = false;
            if (p.Made) { made--; Destroy(p.R.gameObject); }
            else p.R.enabled = false;
        }

        /// <summary>A new part left over after cutting <paramref name="from"/>.</summary>
        void Leave(Part from, Kind kind, Vector3 pos, Vector3 size)
        {
            var go = Solid(kind, from.R.name, from.R.sharedMaterial, pos, from.Rot, size, from.Col != null);
            go.layer = from.R.gameObject.layer;
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = from.R.shadowCastingMode;
            Register(new Part { R = r, Col = go.GetComponent<Collider>(), Kind = kind, Pos = pos, Rot = from.Rot, Size = size, B = r.bounds, Made = true, Anchored = from.Anchored });
            made++;
        }

        GameObject Solid(Kind kind, string name, Material mat, Vector3 pos, Quaternion rot, Vector3 size, bool collider)
        {
            var go = new GameObject(name);
            var t = go.transform;
            t.SetParent(bin, false);
            t.SetPositionAndRotation(pos, rot);
            t.localScale = kind == Kind.Cylinder ? new Vector3(size.x, size.y / 2f, size.z) : size;
            go.AddComponent<MeshFilter>().sharedMesh = kind == Kind.Cylinder ? cylinder : kind == Kind.Ball ? ball : cube;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (!collider) return go;
            if (kind == Kind.Ball) go.AddComponent<SphereCollider>();
            else if (kind == Kind.Cylinder)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = cylinder;
                mc.convex = true;
            }
            else go.AddComponent<BoxCollider>();
            return go;
        }

        // ------------------------------------------------------------------ what can hurt it
        /// <summary>A shot. Power 1 or more knocks a hole in a wall by itself; weaker shots have to add up.</summary>
        public void Bullet(RaycastHit hit, Vector3 direction, float power)
        {
            if (cube == null) return;
            // Windows, signs and trimmings on the surface that the shot itself passed through
            Query(new Bounds(hit.point, Vector3.one * 0.12f), found);
            var skin = new List<Part>(found);
            foreach (var p in skin)
                if (p.Alive && p.Col == null && p.Kind != Kind.Text && p.Longest < 4f) Wound(p, hit.point, direction, power * 1.5f);

            if (byCollider.TryGetValue(hit.collider, out var part)) { Wound(part, hit.point, direction, power); return; }

            var k = hit.collider.GetComponentInParent<Knockable>();
            if (k != null) Batter(k, power);
            else if (hit.collider.name == "Rubble" && Random.value < power * 0.6f) BreakRubble(hit.collider.gameObject, direction);
        }

        void Wound(Part p, Vector3 at, Vector3 direction, float power)
        {
            bool small = p.Longest < 1.2f || p.Volume < 0.04f && p.Longest < 2.5f;
            if (p.Glass || small)
            {
                p.Wear += power;
                if (!p.Glass && p.Wear < Mathf.Clamp(p.Volume * 12f, 0.2f, 1f)) return;
                if (p.Glass && p.Longest > 4.5f) Commit(new Break { Kind = BreakKind.Dig, At = at, Size = 0.9f, Push = direction * 2f, Count = 8, Flags = GlassCut });
                else Commit(new Break { Kind = BreakKind.Smash, At = p.Pos, Size = p.Longest, Push = direction * 2.5f, Count = (ushort)(p.Glass ? 10 : 5) });
                return;
            }
            if ((p.WearAt - at).sqrMagnitude > 0.36f) { p.WearAt = at; p.Wear = 0f; }
            p.Wear += power;
            if (p.Wear < 1f || made > MaxMade) return;
            p.Wear = 0f;
            Commit(new Break { Kind = BreakKind.Dig, At = at + direction * 0.1f, Size = Random.Range(0.34f, 0.46f), Push = direction * 2.5f, Count = 8, Flags = ChipCut });
        }

        /// <summary>A vehicle running into something fixed. True if it broke through.</summary>
        public bool Ram(Collision c, Vector3 velocity, Vector3 vehicleAt, bool heavy)
        {
            if (cube == null) return false;
            var body = c.rigidbody;
            if (body != null) return !body.isKinematic && heavy;         // rubble: shoulder it aside
            if (!byCollider.TryGetValue(c.collider, out var part)) return false;
            var contact = c.GetContact(0);
            float into = Mathf.Abs(Vector3.Dot(velocity, contact.normal));
            bool flimsy = part.Glass || part.Volume < 0.12f;
            if (into < (flimsy ? heavy ? 2.5f : 4f : 7f) || !flimsy && !heavy) return false;
            velocity.y = 0f;
            var centre = new Vector3(contact.point.x, vehicleAt.y + 1f, contact.point.z) + velocity.normalized * 0.4f;
            Commit(new Break { Kind = BreakKind.Dig, At = centre, Size = heavy ? 1.35f : 0.9f, Push = velocity * 0.6f, Count = 24, Flags = (byte)(SquareCut | (part.Glass ? GlassCut : 0)) });
            return true;
        }

        /// <summary>An explosion: throws everything loose or knockable, breaks windows further off and blows a hole.</summary>
        public void Blast(Vector3 at, float hole, float reach, float throwSpeed)
            => Commit(new Break { Kind = BreakKind.Blast, At = at, Size = hole, Push = new Vector3(reach, throwSpeed, 0f) });

        void Explode(Vector3 at, float hole, float reach, float throwSpeed)
        {
            if (!quiet) Throw(at, hole, reach, throwSpeed);
            if (cube == null) return;

            // Windows go further out than walls do
            Query(new Bounds(at, Vector3.one * hole * 5f), found);
            int panes = 0;
            foreach (var p in new List<Part>(found))
                if (p.Glass && p.Alive && p.Longest <= 4.5f && (p.B.ClosestPoint(at) - at).magnitude < hole * 2.5f)
                {
                    Smash(p, (p.Pos - at).normalized * 4f, panes++ < 12 ? 5 : 0);
                    Disturbed(p.B);
                }
            Dig(at, hole, Vector3.zero, 45, false);
            Puffs(at, hole * 1.4f, 9);
            Sound(crack, at, 1f);
        }

        /// <summary>What an explosion does to people and everything loose. Each copy of the game looks after its own player.</summary>
        void Throw(Vector3 at, float hole, float reach, float throwSpeed)
        {
            if (Health.Instance != null) Health.Instance.Blasted(at, reach, culprit);
            if (gun == null) gun = FindAnyObjectByType<Gun>(FindObjectsInactive.Include);
            if (TownLife.Instance != null && !echo) TownLife.Instance.Blast(at, reach);
            var done = new HashSet<Component>();
            foreach (var c in Physics.OverlapSphere(at, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                var k = c.GetComponentInParent<Knockable>();
                var body = c.attachedRigidbody;
                Component key = k != null ? (Component)k : body;
                if (key == null || !done.Add(key)) continue;
                Vector3 point = c.bounds.ClosestPoint(at);
                Vector3 away = key.transform.position + Vector3.up * 0.8f - at;
                float distance = (point - at).magnitude;
                // The change of speed falls off with distance; heavy things move less
                Vector3 push = (away.normalized + Vector3.up * 0.6f).normalized * throwSpeed * Mathf.Lerp(0.3f, 1f, 1f - Mathf.Clamp01(distance / reach));
                if (k != null)
                {
                    k.Release(push * k.Mass * Mathf.Min(1f, 900f / k.Mass), point);
                    if (gun != null) gun.PutOutLamp(k.transform);
                    if (!echo && distance < hole * 1.3f) Batter(k, k.isCar ? hole * 6f : 10f);
                }
                else if (!body.isKinematic) body.AddForceAtPosition(push * body.mass, point, ForceMode.Impulse);
            }
            if (gun != null && gun.isActiveAndEnabled) gun.ExplosionAt(at);
        }

        // ------------------------------------------------------------------ cutting holes
        /// <summary>
        /// Removes everything within <paramref name="radius"/>: small parts whole, big ones by cutting a hole through
        /// them, which leaves up to a dozen smaller boxes round it.
        /// </summary>
        /// <param name="push">Speed given to the debris (zero: outwards from the middle).</param>
        /// <param name="chip">A single small cut, for bullets.</param>
        /// <param name="square">A plain square hole, for vehicles.</param>
        void Dig(Vector3 at, float radius, Vector3 push, int debris, bool chip, bool square = false)
        {
            var random = new System.Random(seed);               // the same ragged edge for everyone
            for (int i = 0; i < rough.Length; i++) rough[i] = 0.88f + 0.22f * (float)random.NextDouble();
            var region = new Bounds(at, Vector3.one * radius * 2f);
            Query(region, found);
            var hits = new List<Part>();
            foreach (var p in found)
            {
                Vector3 l = p.ToLocal(at), half = p.Size / 2f;
                Vector3 closest = p.Kind == Kind.Mesh ? p.B.ClosestPoint(at) : p.ToWorld(Vector3.Max(-half, Vector3.Min(half, l)));
                if ((closest - at).sqrMagnitude <= radius * radius) hits.Add(p);
            }
            if (hits.Count == 0) return;
            int each = Mathf.Clamp(debris / hits.Count, 1, 10);
            foreach (var p in hits)
            {
                int n = debris > 0 ? each : 0;
                debris -= n;
                Vector3 away = push != Vector3.zero ? push : (p.B.ClosestPoint(at + Random.insideUnitSphere * 0.3f) - at).normalized * 5f + Vector3.up * 2.5f;
                switch (p.Kind)
                {
                    case Kind.Text:
                        if ((p.Pos - at).magnitude < radius * 1.3f) Hide(p);
                        break;
                    case Kind.Box:
                        if (p.Longest < 1.2f || p.Glass && p.Longest <= 4.5f) Smash(p, away, n);
                        else CutBox(p, at, radius, away, n, chip, square);
                        break;
                    case Kind.Cylinder:
                        if (p.Size.y > 1.2f && p.Size.x < 2.5f) CutCylinder(p, at, radius, away, n);
                        else if (p.Longest < 6f) Smash(p, away, n);
                        break;
                    case Kind.Ball:
                        if (p.Longest < Mathf.Max(2.5f, radius * 2.5f)) Smash(p, away, n);
                        break;
                    case Kind.Mesh:
                        if (p.Longest < 3f) Smash(p, away, n);
                        else if (p.Col != null && !chip) Punch(p, at, radius, away, n);
                        break;
                }
            }
            Disturbed(region);
        }

        void CutBox(Part p, Vector3 at, float radius, Vector3 push, int debris, bool chip, bool square)
        {
            Vector3 centre = p.ToLocal(at), half = p.Size / 2f;
            var boxes = new List<(Vector3 lo, Vector3 hi)> { (-half, half) };
            // Three overlapping cuts, wide to tall, make a rough round hole out of boxes
            int cuts = chip || square ? 1 : 3;
            bool any = false;
            for (int i = 0; i < cuts; i++)
            {
                float wide = radius * (cuts == 1 ? 1f : i == 0 ? 1f : i == 1 ? 0.8f : 0.5f) * (square ? 1f : rough[i]);
                float tall = radius * (cuts == 1 ? 1f : i == 0 ? 0.5f : i == 1 ? 0.8f : 1f) * (square ? 1f : rough[i + 3]);
                any |= Subtract(boxes, centre - new Vector3(wide, tall, wide), centre + new Vector3(wide, tall, wide));
            }
            if (!any) return;
            var inside = new List<Vector3>();
            for (int i = 0; i < debris; i++)
                inside.Add(p.ToWorld(Vector3.Max(-half, Vector3.Min(half, centre + Random.insideUnitSphere * radius * 0.8f))));
            Hide(p);
            foreach (var (lo, hi) in boxes) Leave(p, Kind.Box, p.ToWorld((lo + hi) / 2f), hi - lo);
            foreach (var at2 in inside) Chip(at2, p.R.sharedMaterial, radius, p.Glass, push);
        }

        /// <summary>Cuts the box lo..hi out of each box in the list. Slivers are left out. True if anything was cut.</summary>
        static bool Subtract(List<(Vector3 lo, Vector3 hi)> boxes, Vector3 lo, Vector3 hi)
        {
            bool any = false;
            for (int i = boxes.Count - 1; i >= 0; i--)
            {
                var (a, b) = boxes[i];
                Vector3 l = Vector3.Max(a, lo), h = Vector3.Min(b, hi);
                if (l.x >= h.x || l.y >= h.y || l.z >= h.z) continue;
                for (int k = 0; k < 3; k++)
                {
                    if (l[k] - a[k] < MinPiece) l[k] = a[k];
                    if (b[k] - h[k] < MinPiece) h[k] = b[k];
                }
                any = true;
                boxes.RemoveAt(i);
                // Sideways first, so full-height pieces are left standing either side of the hole
                bool xFirst = b.x - a.x >= b.z - a.z;
                for (int step = 0; step < 3; step++)
                {
                    int k = step == 2 ? 1 : (step == 0) == xFirst ? 0 : 2;
                    if (l[k] > a[k]) { var top = b; top[k] = l[k]; boxes.Add((a, top)); a[k] = l[k]; }
                    if (h[k] < b[k]) { var bottom = a; bottom[k] = h[k]; boxes.Add((bottom, b)); b[k] = h[k]; }
                }
            }
            return any;
        }

        void CutCylinder(Part p, Vector3 at, float radius, Vector3 push, int debris)
        {
            float y = p.ToLocal(at).y, half = p.Size.y / 2f, lo = Mathf.Max(-half, y - radius), hi = Mathf.Min(half, y + radius);
            if (lo >= hi) return;
            for (int i = 0; i < debris; i++) Chip(p.ToWorld(new Vector3(0f, Random.Range(lo, hi), 0f)), p.R.sharedMaterial, Mathf.Min(radius, p.Size.x * 2f), p.Glass, push);
            Hide(p);
            foreach (var (a, b) in new[] { (-half, lo), (hi, half) })
                if (b - a > MinPiece) Leave(p, Kind.Cylinder, p.ToWorld(new Vector3(0f, (a + b) / 2f, 0f)), new Vector3(p.Size.x, b - a, p.Size.z));
        }

        /// <summary>A hole in an irregular shape (the Pyramid's glass, ramps): its triangles are split up near the hole
        /// until they're small, and the ones inside it are left out.</summary>
        void Punch(Part p, Vector3 at, float radius, Vector3 push, int debris)
        {
            if (p.Mesh == null || !p.Mesh.isReadable) return;
            var m = Matrix4x4.TRS(p.Pos, p.Rot, p.R.transform.lossyScale);
            var inverse = m.inverse;
            var v = p.Mesh.vertices;
            var tri = p.Mesh.triangles;
            var todo = new Stack<(Vector3 a, Vector3 b, Vector3 c)>();
            for (int i = 0; i < tri.Length; i += 3)
                todo.Push((m.MultiplyPoint3x4(v[tri[i]]), m.MultiplyPoint3x4(v[tri[i + 1]]), m.MultiplyPoint3x4(v[tri[i + 2]])));
            var keep = new List<Vector3>();
            int holes = 0;
            while (todo.Count > 0)
            {
                var (a, b, c) = todo.Pop();
                Vector3 mid = (a + b + c) / 3f;
                float ab = (a - b).magnitude, bc = (b - c).magnitude, ca = (c - a).magnitude, longest = Mathf.Max(ab, Mathf.Max(bc, ca));
                float away = (mid - at).magnitude;
                if (away < radius + longest && longest > radius * 0.4f)
                {
                    if (longest == ab) { var h = (a + b) / 2f; todo.Push((a, h, c)); todo.Push((h, b, c)); }
                    else if (longest == bc) { var h = (b + c) / 2f; todo.Push((a, b, h)); todo.Push((a, h, c)); }
                    else { var h = (c + a) / 2f; todo.Push((a, b, h)); todo.Push((h, b, c)); }
                    continue;
                }
                if (away < radius) { holes++; continue; }
                keep.Add(inverse.MultiplyPoint3x4(a)); keep.Add(inverse.MultiplyPoint3x4(b)); keep.Add(inverse.MultiplyPoint3x4(c));
            }
            if (holes == 0) return;
            for (int i = 0; i < debris; i++) Chip(at + Random.insideUnitSphere * radius * 0.7f, p.R.sharedMaterial, radius, p.Glass, push);
            var scale = p.R.transform.lossyScale;
            string name = p.R.name;
            var material = p.R.sharedMaterial;
            int layer = p.R.gameObject.layer;
            var shadows = p.R.shadowCastingMode;
            Hide(p);
            if (keep.Count == 0) return;

            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(keep);
            var order = new int[keep.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            mesh.SetTriangles(order, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(bin, false);
            go.transform.SetPositionAndRotation(p.Pos, p.Rot);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadows;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            Register(new Part { R = r, Col = mc, Kind = Kind.Mesh, Mesh = mesh, Pos = p.Pos, Rot = p.Rot, B = r.bounds, Size = r.bounds.size, Made = true, Anchored = p.Anchored });
            made++;
        }

        /// <summary>Breaks a whole part into bits.</summary>
        void Smash(Part p, Vector3 push, int debris)
        {
            Vector3 half = p.Size * 0.4f;
            for (int i = 0; i < debris; i++)
                Chip(p.Pos + p.Rot * new Vector3(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y), Random.Range(-half.z, half.z)),
                    p.R.sharedMaterial, Mathf.Min(1.2f, p.Longest * 0.7f), p.Glass, push);
            Hide(p);
        }

        // ------------------------------------------------------------------ staying up
        /// <summary>Something went from here: bullet marks go with it, and what's left has to be checked.</summary>
        void Disturbed(Bounds region)
        {
            if (gun == null) gun = FindAnyObjectByType<Gun>(FindObjectsInactive.Include);
            if (gun != null) gun.ClearHoles(region);
            for (int i = 0; i < checks.Count; i++)
                if (checks[i].mine == !echo && checks[i].where.Intersects(region) && checks[i].where.size.x < 8f) { var b = checks[i].where; b.Encapsulate(region); checks[i] = (b, !echo); return; }
            checks.Add((region, !echo));
        }

        /// <param name="mine">This player did it, so it's up to this copy of the game whether the building comes down.</param>
        void Check(Bounds region, bool mine)
        {
            var search = region;
            search.Expand(0.4f);
            Query(search, found);
            var seeds = new List<Part>(found);

            // 1. Whatever no longer reaches the ground falls
            int first = flood + 1;
            var held = new HashSet<int>();
            foreach (var s in seeds)
            {
                if (!s.Alive || s.Flood >= first) continue;
                var group = Reach(s, first, held, null);
                if (group != null) Fall(group, null);
            }

            // 2. A stretch that has lost most of what stood under it gives way
            if (mine && region.min.y < 2f)
            {
                var zone = Zone(region);
                var area = Rect.MinMaxRect(zone.min.x, zone.min.z, zone.max.x, zone.max.z);
                float lost = 0f, left = 0f, whole = 0f;
                foreach (var (r, _) in lostFootings) lost += Shared(r, area);
                Query(new Bounds(new Vector3(region.center.x, 1f, region.center.z), new Vector3(Window, 2f, Window)), found);
                foreach (var p in found)
                {
                    if (p.Footing <= 0f) continue;
                    float f = Shared(Rect.MinMaxRect(p.B.min.x, p.B.min.z, p.B.max.x, p.B.max.z), area);
                    left += f;
                    if (!p.Made) whole += f;
                }
                whole += lost;
                if (lost > 0.4f && left < whole * 0.4f) Commit(new Break { Kind = BreakKind.Collapse, At = region.center, Push = region.size });
            }
            LetGo(region);
        }

        static Bounds Zone(Bounds region) => new Bounds(new Vector3(region.center.x, 0f, region.center.z), new Vector3(Window, 400f, Window));

        /// <summary>Brings down the stretch of building round here.</summary>
        void Collapse(Bounds region)
        {
            var zone = Zone(region);
            var area = Rect.MinMaxRect(zone.min.x, zone.min.z, zone.max.x, zone.max.z);
            var search = region;
            search.Expand(0.4f);
            Query(search, found);
            foreach (var s in new List<Part>(found))
            {
                if (!s.Alive || s.Leaf) continue;
                flood++;
                var group = Reach(s, flood + 1, new HashSet<int>(), zone);
                if (group != null) Fall(group, zone);
            }
            lostFootings.RemoveAll(f => f.area.Overlaps(area));
            checks.Add((new Bounds(new Vector3(region.center.x, 20f, region.center.z), new Vector3(Window + 1f, 36f, Window + 1f)), !echo));
        }

        static float Shared(Rect a, Rect b)
            => Mathf.Max(0f, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin)) * Mathf.Max(0f, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));

        /// <summary>
        /// Everything joined to a part. Without a zone: null if it reaches the ground. With one: everything inside it,
        /// standing or not.
        /// </summary>
        List<Part> Reach(Part start, int first, HashSet<int> held, Bounds? zone)
        {
            int id = ++flood;
            var group = new List<Part>();
            var stack = new Stack<Part>();
            start.Flood = id;
            stack.Push(start);
            while (stack.Count > 0)
            {
                var p = stack.Pop();
                group.Add(p);
                if (!zone.HasValue && (p.Anchored || p.B.min.y <= GroundY && (!p.Leaf || p == start)) || group.Count > MaxFlood)
                {
                    if (zone.HasValue) return group;
                    held.Add(id);
                    return null;
                }
                if (p.Leaf && p != start) continue;          // paint and posters don't hold anything up
                Neighbours(p);
                foreach (var n in near)
                {
                    if (n.Flood == id || zone.HasValue && !n.B.Intersects(zone.Value)) continue;
                    if (!zone.HasValue && n.Flood >= first && !n.Leaf && held.Contains(n.Flood)) { held.Add(id); return null; }
                    n.Flood = id;
                    stack.Push(n);
                }
            }
            return group;
        }

        /// <summary>Brings parts down as rubble; with a zone, only as much of each as is inside it.</summary>
        void Fall(List<Part> group, Bounds? zone)
        {
            float volume = 0f;
            foreach (var p in group) if (!p.Leaf && !p.Glass) volume += Mathf.Min(p.Volume, 4000f);
            int budget = 150, panes = 12;
            var where = group[0].B;
            foreach (var p in group)
            {
                if (!p.Alive || p.Kind == Kind.Mesh && p.Longest > 3f && zone.HasValue) continue;
                if (zone.HasValue && p.B.max.y < 0.8f) continue;          // low things aren't holding anything: let it land on them
                if (!zone.HasValue) where.Encapsulate(p.B);
                if (p.Kind == Kind.Mesh && p.R.name == "Canopy" && budget > 0 && !quiet)
                {
                    // The top of a tree comes down whole
                    var top = new GameObject("Rubble");
                    top.transform.SetParent(bin, false);
                    top.transform.SetPositionAndRotation(p.Pos, p.Rot);
                    top.transform.localScale = p.R.transform.lossyScale;
                    top.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
                    top.AddComponent<MeshRenderer>().sharedMaterials = p.R.sharedMaterials;
                    var b = p.Mesh.bounds;
                    var box = top.AddComponent<BoxCollider>();
                    box.center = b.center;
                    box.size = Vector3.Scale(b.size, new Vector3(0.6f, 0.9f, 0.6f));
                    Hide(p);
                    AddLoose(top, p.Longest, Random.insideUnitSphere);
                    budget--;
                    continue;
                }
                if (p.Leaf || p.Kind == Kind.Mesh || p.Longest < 0.25f) { Hide(p); continue; }
                if (p.Glass) { Smash(p, Vector3.down, panes-- > 0 ? 4 : 0); continue; }

                Vector3 pos = p.Pos, size = p.Size;
                if (zone.HasValue && p.Kind == Kind.Box)
                {
                    // Cut off the end that's outside and leave it standing
                    Vector3 half = p.Size / 2f, c = p.ToLocal(zone.Value.center), e = Quaternion.Inverse(p.Rot) * zone.Value.extents;
                    e = new Vector3(Mathf.Abs(e.x), Mathf.Abs(e.y), Mathf.Abs(e.z));
                    var boxes = new List<(Vector3 lo, Vector3 hi)> { (-half, half) };
                    if (!Subtract(boxes, c - e, c + e)) continue;
                    foreach (var (lo, hi) in boxes) Leave(p, Kind.Box, p.ToWorld((lo + hi) / 2f), hi - lo);
                    Vector3 l = Vector3.Max(-half, c - e), h = Vector3.Min(half, c + e);
                    pos = p.ToWorld((l + h) / 2f);
                    size = h - l;
                }
                var mat = p.R.sharedMaterial;
                int share = Mathf.Clamp(Mathf.RoundToInt(150f * size.x * size.y * size.z / Mathf.Max(1f, volume)), 1, 60);
                Hide(p);
                if (budget <= 0) continue;
                float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                if (longest <= 3.5f || p.Kind != Kind.Box)
                {
                    Rubble(p.Kind, pos, p.Rot, size * 0.97f, mat, Random.insideUnitSphere * 0.4f);
                    budget--;
                    continue;
                }
                // Break it into blocks, with some of it gone to dust so it makes a heap rather than the same shape again
                float block = Mathf.Max(1.6f, Mathf.Pow(size.x * size.y * size.z / share, 1f / 3f));
                int nx = Mathf.Max(1, Mathf.RoundToInt(size.x / block)), ny = Mathf.Max(1, Mathf.RoundToInt(size.y / block)), nz = Mathf.Max(1, Mathf.RoundToInt(size.z / block));
                var cell = new Vector3(size.x / nx, size.y / ny, size.z / nz);
                float chance = Mathf.Min(0.8f, Mathf.Max(6f, share) / (nx * ny * nz));
                for (int x = 0; x < nx; x++)
                    for (int y = 0; y < ny; y++)
                        for (int z = 0; z < nz; z++)
                        {
                            if (budget <= 0 || Random.value > chance) continue;
                            var at = new Vector3((x + 0.5f) * cell.x, (y + 0.5f) * cell.y, (z + 0.5f) * cell.z) - size / 2f;
                            float shrink = Random.Range(0.5f, 0.8f);
                            var s = new Vector3(cell.x < 0.6f ? cell.x : cell.x * shrink, cell.y < 0.6f ? cell.y : cell.y * shrink, cell.z < 0.6f ? cell.z : cell.z * shrink);
                            Rubble(Kind.Box, pos + p.Rot * at, p.Rot, s, mat, Random.insideUnitSphere);
                            budget--;
                        }
            }
            if (zone.HasValue) where = new Bounds(new Vector3(zone.Value.center.x, 6f, zone.Value.center.z), new Vector3(Window, 12f, Window));
            LetGo(where);
            if (gun != null) gun.ClearHoles(where);
            if (volume < 2f) return;
            int clouds = Mathf.Clamp(Mathf.RoundToInt(Mathf.Sqrt(volume) * 1.5f), 4, 26);
            for (int i = 0; i < clouds; i++)
                Puffs(new Vector3(Random.Range(where.min.x, where.max.x), Random.Range(Mathf.Max(0f, where.min.y), Mathf.Min(where.max.y, 12f)), Random.Range(where.min.z, where.max.z)),
                    Mathf.Clamp(Mathf.Sqrt(volume) * 0.5f, 1.5f, 5f), 1);
            Sound(volume > 25f ? rumble : crack, where.center, 1f);
        }

        /// <summary>Props and parked cars near here drop if the floor under them has gone.</summary>
        void LetGo(Bounds region)
        {
            region.Expand(new Vector3(1f, 2f, 1f));
            int n = Physics.OverlapBoxNonAlloc(region.center, region.extents, overlap, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var k = overlap[i].GetComponentInParent<Knockable>();
                if (k == null || k.Released) continue;
                int m = Physics.RaycastNonAlloc(k.transform.position + Vector3.up * 0.5f, Vector3.down, rays, 1.1f, ~(1 << DebrisLayer), QueryTriggerInteraction.Ignore);
                bool standing = false;
                for (int j = 0; j < m; j++) if (!rays[j].collider.transform.IsChildOf(k.transform)) standing = true;
                if (!standing) k.Release(Vector3.down * 0.1f, k.transform.position);
            }
        }

        // ------------------------------------------------------------------ props and cars
        /// <summary>Damage to a prop or a car. Props fall to pieces; a car blows up.</summary>
        void Batter(Knockable k, float power)
        {
            if (k.BeingDriven) return;
            battered.TryGetValue(k, out float total);
            total += power;
            float limit = Mathf.Clamp(k.Mass / 40f, 0.8f, 14f);
            if (total < limit) { battered[k] = total; return; }
            if (battered.TryGetValue(k, out float before) && before >= 1000f) return;       // already going
            battered[k] = 1000f;
            if (k.isCar) fuses.Add((Time.time + Random.Range(0.1f, 0.4f), k));
            else { battered.Remove(k); WreckForAll(k, Vector3.up * 2f); }
        }

        void WreckForAll(Knockable k, Vector3 push)
        {
            int index = System.Array.IndexOf(props, k);
            if (index >= 0) Commit(new Break { Kind = BreakKind.Wreck, Count = (ushort)index, Push = push });
            else Wreck(k, push);
        }

        void Wreck(Knockable k, Vector3 push)
        {
            Vector3 middle = k.transform.position + Vector3.up * 0.5f;
            FarCar.TakeApart(k);
            foreach (var r in k.GetComponentsInChildren<MeshRenderer>())
                if (k.isCar && r.name == "Body" && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null && f.sharedMesh.subMeshCount > 1)
                    ModelShapes.Split(r, p => p.y > 0.97f ? 0 : p.z > 0.75f ? 1 : p.z < -1.1f ? 2 : p.x < 0f ? 3 : 4);      // roof, bonnet, boot and sides
            foreach (var r in k.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.GetComponent<TextMesh>() != null) continue;
                float longest = Mathf.Max(r.bounds.size.x, Mathf.Max(r.bounds.size.y, r.bounds.size.z));
                if (longest < 0.12f || quiet) continue;
                var go = r.gameObject;
                go.transform.SetParent(bin, true);
                var col = go.GetComponent<Collider>();
                if (col is MeshCollider mc) mc.convex = true;
                if (col == null) go.AddComponent<BoxCollider>();
                else col.enabled = true;
                AddLoose(go, longest, push + (go.transform.position - middle) * 2.5f + Random.insideUnitSphere);
            }
            k.gameObject.SetActive(false);
            Destroy(k.gameObject);
        }

        // ------------------------------------------------------------------ rubble, debris and dust
        void Chip(Vector3 at, Material mat, float scale, bool glass, Vector3 push)
        {
            if (quiet) return;
            float s = Mathf.Clamp(Random.Range(0.12f, 0.35f) * Mathf.Max(0.4f, scale), 0.04f, 0.5f);
            var size = glass ? new Vector3(s, s * Random.Range(0.5f, 1.2f), 0.015f) : new Vector3(s, s * Random.Range(0.5f, 1f), s * Random.Range(0.5f, 1f));
            var go = Solid(Kind.Box, "Chip", mat, at, Random.rotation, size, true);
            Shapes.NoShadows(go);
            AddLoose(go, 0f, push * Random.Range(0.5f, 1.1f) + Random.insideUnitSphere * 1.5f);
        }

        void Rubble(Kind kind, Vector3 at, Quaternion rot, Vector3 size, Material mat, Vector3 velocity)
            => AddLoose(Solid(kind, "Rubble", mat, at, rot, size, true), Mathf.Max(size.x, Mathf.Max(size.y, size.z)), velocity);

        void AddLoose(GameObject go, float longest, Vector3 velocity)
        {
            bool big = longest >= 0.6f;
            go.name = big ? "Rubble" : "Chip";
            go.layer = big ? 0 : DebrisLayer;
            var body = go.AddComponent<Rigidbody>();
            var s = go.GetComponent<Renderer>().bounds.size;
            body.mass = Mathf.Clamp(s.x * s.y * s.z * 250f, 0.3f, 500f);
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * (big ? 1f : 6f);
            body.angularDamping = 0.4f;
            loose.Add(new Loose { Go = go, Big = big, Scale = go.transform.localScale, End = big ? float.MaxValue : Time.time + Random.Range(4f, 9f) });
        }

        void BreakRubble(GameObject go, Vector3 direction)
        {
            var r = go.GetComponent<Renderer>();
            for (int i = 0; i < 6; i++) Chip(r.bounds.center + Vector3.Scale(Random.insideUnitSphere, r.bounds.extents * 0.6f), r.sharedMaterial, 1.2f, false, direction * 2f);
            Puffs(r.bounds.center, 0.8f, 1);
            Sound(crack, go.transform.position, 0.6f);
            Destroy(go);
        }

        void Puffs(Vector3 at, float size, int count)
        {
            for (int i = 0; i < count && puffs.Count < 90 && !quiet; i++)
            {
                var go = Solid(Kind.Ball, "Dust", dustMat, at + Random.insideUnitSphere * size * 0.5f, Quaternion.identity, Vector3.one * 0.1f, false);
                Shapes.NoShadows(go);
                puffs.Add(new Puff
                {
                    T = go.transform, R = go.GetComponent<Renderer>(), Start = Time.time, Life = Random.Range(0.8f, 1.3f) * Mathf.Lerp(1f, 2.5f, size / 5f),
                    Size = size * Random.Range(0.7f, 1.2f), Drift = Random.insideUnitSphere * size * 0.3f + Vector3.up * 0.3f,
                });
            }
        }

        void Sound(AudioClip clip, Vector3 at, float volume)
        {
            if (quiet || clip != rumble && Time.time < nextSound) return;
            nextSound = Time.time + 0.06f;
            var ear = Camera.main != null ? Camera.main.transform.position : at;
            float far = (at - ear).magnitude;
            AudioSource.PlayClipAtPoint(clip, ear + Vector3.ClampMagnitude(at - ear, 2f), volume * Mathf.Clamp01(1.1f - far / 120f));
        }

        void Update()
        {
            // What was broken before we joined, a few milliseconds' worth at a time
            if (past.Count > 0 && cube != null)
            {
                float started = Time.realtimeSinceStartup;
                while (past.Count > 0 && Time.realtimeSinceStartup - started < 0.006f) Run(past.Dequeue(), true, true, null);
            }

            if (checks.Count > 0 && Time.time >= nextCheck)
            {
                nextCheck = Time.time + (checks.Count > 12 ? 0f : 0.12f);
                var (region, mine) = checks[0];
                checks.RemoveAt(0);
                Check(region, mine);
            }

            for (int i = fuses.Count - 1; i >= 0; i--)
            {
                var (at, k) = fuses[i];
                if (Time.time < at) continue;
                fuses.RemoveAt(i);
                battered.Remove(k);
                if (k == null) continue;
                if (k.BeingDriven) continue;        // the player got in just in time
                Vector3 middle = k.transform.position + Vector3.up * 0.7f;
                WreckForAll(k, Vector3.up * 5f);
                Blast(middle, 1.2f, 5f, 6f);
            }

            // Small bits shrink away after a while; big rubble stays until there's too much of it
            int big = 0, small = 0;
            for (int i = loose.Count - 1; i >= 0; i--)
            {
                var l = loose[i];
                if (l.Go == null) { loose.RemoveAt(i); continue; }
                if (l.Go.transform.position.y < -20f) { Destroy(l.Go); loose.RemoveAt(i); continue; }
                if (l.End == float.MaxValue || l.End > Time.time + 1f)
                    if (l.Big ? ++big > MaxBig : ++small > MaxSmall) { l.End = Time.time + 1f; loose[i] = l; }
                float left = l.End - Time.time;
                if (left <= 0f) { Destroy(l.Go); loose.RemoveAt(i); }
                else if (left < 1f) l.Go.transform.localScale = l.Scale * Mathf.Max(0.02f, left);
            }

            var colour = dustMat != null ? dustMat.color : Color.white;
            float alpha = colour.a;
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var p = puffs[i];
                float age = (Time.time - p.Start) / p.Life;
                if (age >= 1f) { Destroy(p.T.gameObject); puffs.RemoveAt(i); continue; }
                p.T.localScale = Vector3.one * p.Size * Mathf.Lerp(0.3f, 1f, Mathf.Sqrt(age));
                p.T.position += p.Drift * Time.deltaTime;
                colour.a = alpha * (1f - age);
                block.SetColor("_Color", colour);
                block.SetColor("_BaseColor", colour);
                p.R.SetPropertyBlock(block);
            }
        }
    }
}
