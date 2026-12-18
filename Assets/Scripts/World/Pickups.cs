using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// Weapons, money and body armour floating round the town in a glow, spinning until someone walks into them. What
    /// turns up at each place is random, and something else appears there a minute after it's taken. In a shared game
    /// everyone sees the same things (the host's) and whoever gets there first has it.
    /// </summary>
    public class Pickups : MonoBehaviour
    {
        const float ReturnAfter = 60f, Reach = 1.1f, SeenFrom = 90f;

        enum What { Weapon, Money, Armour }

        sealed class Place
        {
            public int Index;
            public Vector3 At;
            public int Taken;                   // how many times; decides what's here now
            public float Back;                  // when the next one appears, once this has been taken
            public What Kind;
            public int Which;                   // the weapon, the number of dollars, or how much armour
            public GameObject Shown;
            public Transform Spin, Glow;
        }

        public static Pickups Instance { get; private set; }

        static readonly Color WeaponGlow = new Color(1f, 0.35f, 0.75f), MoneyGlow = new Color(0.3f, 1f, 0.45f), ArmourGlow = new Color(0.35f, 0.65f, 1f);

        /// <summary>How likely each weapon is to turn up. The pistol isn't here, since everyone has one.</summary>
        static readonly Dictionary<string, int> Chance = new Dictionary<string, int>
        {
            ["Revolver"] = 3, ["Submachine gun"] = 3, ["Assault rifle"] = 2, ["Shotgun"] = 3, ["Sniper rifle"] = 2, ["Minigun"] = 1, ["Rocket launcher"] = 1, ["Flamethrower"] = 1,
            ["Laser sword"] = 1, ["Katana"] = 2, ["Baseball bat"] = 3, ["Crowbar"] = 3, ["Sledgehammer"] = 2,
        };

        readonly List<Place> places = new List<Place>();
        readonly List<GameObject> patterns = new List<GameObject>();     // of each weapon, to copy
        readonly Material[] glows = new Material[3];
        GameObject player;
        Gun gun;
        int seed;

        public static void Begin(VehicleControl control)
        {
            var p = new GameObject("Pickups").AddComponent<Pickups>();
            Instance = p;
            p.player = control.player;
            p.gun = control.player.GetComponent<Gun>();
            if (p.gun == null) return;
            var store = new GameObject("Patterns").transform;
            store.SetParent(p.transform, false);
            store.gameObject.SetActive(false);
            foreach (var w in p.gun.weapons) p.patterns.Add(Instantiate(w.model, store));
            var colours = new[] { WeaponGlow, MoneyGlow, ArmourGlow };
            for (int i = 0; i < 3; i++) p.glows[i] = Flames.Flat("Glow", new Color(colours[i].r, colours[i].g, colours[i].b, 0.6f));
            foreach (var (spot, height) in TownRoutes.PickupPlaces())
            {
                // Every place is kept, blocked or not, so they're numbered the same for everyone
                bool clear = Clear(spot, height, out var at);
                p.places.Add(new Place { Index = p.places.Count, At = clear ? at : new Vector3(spot.X, height, spot.Z) });
            }
            p.seed = Random.Range(1, int.MaxValue);
            p.ShowAll();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Somewhere to stand at or close to a spot. No chance involved: every copy of the town has to agree.</summary>
        static bool Clear(Spot spot, float height, out Vector3 at)
        {
            at = default;
            for (int i = 0; i < 17; i++)
            {
                float angle = i * 2.4f, far = i * 0.18f;
                var from = new Vector3(spot.X + Mathf.Sin(angle) * far, height + 2f, spot.Z + Mathf.Cos(angle) * far);
                if (!Physics.Raycast(from, Vector3.down, out var hit, 3f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - height) > 0.5f) continue;
                at = hit.point;
                if (!Physics.CheckCapsule(at + Vector3.up * 0.5f, at + Vector3.up * 1.6f, 0.35f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ what's where
        /// <summary>The same numbers for everyone with the same seed.</summary>
        static int Draw(int seed, int place, int taken, int salt, int below)
        {
            unchecked
            {
                uint h = (uint)seed;
                foreach (int v in new[] { place, taken, salt }) { h ^= (uint)v + 0x9e3779b9u + (h << 6) + (h >> 2); h *= 0x85ebca6bu; h ^= h >> 15; }
                return (int)(h % (uint)below);
            }
        }

        void Choose(Place p)
        {
            int sort = Draw(seed, p.Index, p.Taken, 1, 100);
            if (sort < 45)
            {
                p.Kind = What.Weapon;
                int total = 0;
                foreach (var w in gun.weapons) if (Chance.TryGetValue(w.name, out int c)) total += c;
                if (total > 0)
                {
                    int pick = Draw(seed, p.Index, p.Taken, 2, total);
                    for (int i = 0; i < gun.weapons.Count; i++)
                        if (Chance.TryGetValue(gun.weapons[i].name, out int c) && (pick -= c) < 0) { p.Which = i; return; }
                }
            }
            if (sort < 80)
            {
                p.Kind = What.Money;
                p.Which = 50 * (1 + Draw(seed, p.Index, p.Taken, 3, 6));
                return;
            }
            p.Kind = What.Armour;
            p.Which = Draw(seed, p.Index, p.Taken, 4, 3) == 0 ? 100 : 50;
        }

        void ShowAll() { foreach (var p in places) if (p.Back <= Time.time) Show(p); else Hide(p); }

        static void Hide(Place p)
        {
            if (p.Shown != null) Destroy(p.Shown);
            p.Shown = null;
        }

        void Show(Place p)
        {
            Hide(p);
            Choose(p);
            p.Back = 0f;
            p.Shown = new GameObject("Pickup");
            var root = p.Shown.transform;
            root.SetParent(transform, false);
            root.position = p.At;
            p.Spin = Shapes.Group(root, "Spin", new Vector3(0f, 1f, 0f), p.Index * 40f);

            Transform thing;
            if (p.Kind == What.Weapon)
            {
                // Bigger than life and tipped up at the front
                var holder = Shapes.Group(p.Spin, "Weapon");
                thing = Instantiate(patterns[p.Which], holder).transform;
                thing.gameObject.SetActive(true);
                thing.localPosition = Vector3.zero;
                thing.localRotation = Quaternion.identity;
                Middle(thing, out var centre, out float longest);
                float scale = Mathf.Clamp(longest * 1.6f, 0.65f, 1.35f) / Mathf.Max(0.1f, longest);
                holder.localScale = Vector3.one * scale;
                holder.localRotation = Quaternion.Euler(-22f, 0f, 0f);
                thing.localPosition = -centre;
            }
            else
            {
                thing = p.Kind == What.Money ? LootBuilder.Cash(p.Spin) : LootBuilder.Vest(p.Spin);
                thing.localScale = Vector3.one * 1.35f;
            }
            foreach (var r in p.Spin.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            p.Glow = Glow(root, p.Kind, new Vector3(0f, 1f, 0f), 1.9f);
            Glow(root, p.Kind, new Vector3(0f, 0.03f, 0f), 1.5f).localRotation = Quaternion.Euler(90f, 0f, 0f);
            Shapes.SetLayerRecursive(p.Shown, 2);
        }

        /// <summary>The middle of a model in its own space, and its length.</summary>
        static void Middle(Transform model, out Vector3 centre, out float longest)
        {
            bool any = false;
            Bounds all = default;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                var b = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var at = model.InverseTransformPoint(r.transform.TransformPoint(corner));
                    if (any) all.Encapsulate(at); else { all = new Bounds(at, Vector3.zero); any = true; }
                }
            }
            centre = all.center;
            longest = any ? Mathf.Max(all.size.x, Mathf.Max(all.size.y, all.size.z)) : 1f;
        }

        Transform Glow(Transform parent, What kind, Vector3 at, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = "Glow";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = Vector3.one * size;
            go.GetComponent<Renderer>().sharedMaterial = glows[(int)kind];
            Shapes.NoShadows(go);
            return go.transform;
        }

        // ------------------------------------------------------------------ taking them
        void Update()
        {
            var cam = Camera.main;
            bool able = player.activeInHierarchy && !Health.Dead && !CharacterPicker.IsOpen;
            Vector3 feet = player.transform.position;
            foreach (var p in places)
            {
                if (p.Shown == null)
                {
                    if (Time.time >= p.Back) Show(p);
                    continue;
                }
                if (cam != null)
                {
                    Vector3 to = p.At + Vector3.up - cam.transform.position;
                    bool seen = to.sqrMagnitude < SeenFrom * SeenFrom;
                    if (p.Shown.activeSelf != seen) p.Shown.SetActive(seen);
                    if (!seen) continue;
                    p.Glow.rotation = cam.transform.rotation;
                    p.Glow.position = p.At + Vector3.up + to.normalized * 0.45f;        // behind the thing itself
                    p.Glow.localScale = Vector3.one * (1.9f + 0.2f * Mathf.Sin(Time.time * 3f + p.Index));
                }
                p.Spin.localRotation = Quaternion.Euler(0f, p.Index * 40f + Time.time * 110f, 0f);
                p.Spin.localPosition = new Vector3(0f, 1f + 0.07f * Mathf.Sin(Time.time * 2.2f + p.Index), 0f);

                Vector3 gap = p.At - feet;
                if (able && Mathf.Abs(gap.y) < 1.5f && gap.x * gap.x + gap.z * gap.z < Reach * Reach) Take(p);
            }
        }

        void Take(Place p)
        {
            switch (p.Kind)
            {
                case What.Weapon:
                    var w = gun.weapons[p.Which];
                    bool had = gun.Has(p.Which);
                    if (had && (w.melee || gun.Full(p.Which))) return;
                    gun.Give(p.Which);
                    Wallet.Instance.Found(had ? w.name + " ammo" : w.name, WeaponGlow);
                    break;
                case What.Money:
                    Wallet.Instance.Add(p.Which);
                    Wallet.Instance.Found("$" + p.Which, MoneyGlow);
                    break;
                default:
                    if (Health.Instance.Armour >= Health.Full) return;
                    Health.Instance.AddArmour(p.Which);
                    Wallet.Instance.Found(p.Which >= 100 ? "Full body armour" : "Body armour", ArmourGlow);
                    break;
            }
            Gone(p, p.Taken + 1, ReturnAfter);
            if (Multiplayer.Instance != null) Multiplayer.Instance.TellTaken(p.Index, p.Taken);
        }

        void Gone(Place p, int taken, float back)
        {
            Hide(p);
            p.Taken = taken;
            p.Back = Time.time + back;
        }

        // ------------------------------------------------------------------ sharing them
        /// <summary>Someone else has taken one.</summary>
        public void TakenByOther(int index, int taken)
        {
            if (index < places.Count && taken > places[index].Taken) Gone(places[index], taken, ReturnAfter);
        }

        /// <summary>Host: what's where, for someone who has just joined.</summary>
        public void Write(BinaryWriter w)
        {
            w.Write(seed);
            w.Write((byte)places.Count);
            foreach (var p in places)
            {
                w.Write((ushort)p.Taken);
                w.Write((byte)(p.Shown != null ? 0 : Mathf.Clamp(Mathf.CeilToInt(p.Back - Time.time), 1, 255)));
            }
        }

        public void Read(BinaryReader r)
        {
            seed = r.ReadInt32();
            int n = r.ReadByte();
            for (int i = 0; i < n; i++)
            {
                int taken = r.ReadUInt16();
                int back = r.ReadByte();
                if (i >= places.Count) continue;
                places[i].Taken = taken;
                places[i].Back = back == 0 ? 0f : Time.time + back;
            }
            ShowAll();
        }
    }
}
