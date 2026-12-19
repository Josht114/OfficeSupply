using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>What a player is doing at one moment; sent to everyone twenty times a second.</summary>
    public struct PlayerState
    {
        public Vector3 Position;
        public float Yaw, Speed, Pitch;
        public bool Grounded;
        public int Gun;                     // which one is out, or -1
        public int Vehicle;                 // what they're driving or riding, or -1
        public Vector3 VehiclePosition;
        public Quaternion VehicleRotation;
        public float VehicleSpeed, VehicleSteer;
        public byte Trick;                  // on a board: see BoardStance
        public bool Attacking;              // the flamethrower is going, or something is being swung
        public bool Jetpack, Flying;
        public bool Dead;
        public byte Health;
    }

    /// <summary>
    /// Playing with other people: the panel for hosting and joining (M), sending out what this player is doing, and
    /// showing what the others are (<see cref="RemotePlayer"/>). Everyone has their own copy of the town and controls
    /// their own character and whatever they're driving; the rest is shown as it's reported.
    /// </summary>
    public class Multiplayer : MonoBehaviour
    {
        const byte StateMsg = 1, HelloMsg = 2, ParkMsg = 3, GoneMsg = 4, LifeMsg = 5, StruckMsg = 6, HurtMsg = 7, DiedMsg = 8, ShotMsg = 9,
            BreakMsg = 10, PastMsg = 11, TakenMsg = 12, LootMsg = 13;
        const float SendInterval = 0.05f;

        public static Multiplayer Instance { get; private set; }

        readonly Connection net = new Connection();
        readonly Dictionary<ulong, RemotePlayer> others = new Dictionary<ulong, RemotePlayer>();
        readonly Dictionary<ulong, string> names = new Dictionary<ulong, string>();
        readonly Dictionary<ulong, string> looks = new Dictionary<ulong, string>();
        readonly Dictionary<int, (Vector3 pos, Quaternion rot)> parked = new Dictionary<int, (Vector3, Quaternion)>();
        Knockable[] vehicles = new Knockable[0];
        VehicleControl control;
        GameObject player;
        WalkAnimator animator;
        Gun gun;
        PlayerController walker;
        float nextSend, nextLife;
        TownLife life;
        readonly List<Break> broke = new List<Break>();
        readonly Queue<(ulong? to, byte[] data)> catchUp = new Queue<(ulong?, byte[])>();
        bool open;
        string myName, code = "";
        GUIStyle text, title, box;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            var control = FindAnyObjectByType<VehicleControl>();
            if (control == null || control.player == null) return;          // not the game's scene
            // The traffic comes first, so its cars are numbered along with the rest
            var life = new GameObject("Town life").AddComponent<TownLife>();
            life.Begin();
            new GameObject("Multiplayer").AddComponent<Multiplayer>().Begin(control, life);
            if (Destruction.Instance != null) Destruction.Instance.Number();
            Health.Begin(control);
            Wallet.Begin();
            Pickups.Begin(control);
            Vendors.Begin(control);
            CharacterPicker.Begin(control);
            Economy.Begin();
        }

        void Begin(VehicleControl vehicleControl, TownLife townLife)
        {
            life = townLife;
            Instance = this;
            GameInput.Blocked = false;
            control = vehicleControl;
            player = control.player;
            animator = player.GetComponent<WalkAnimator>();
            gun = player.GetComponent<Gun>();
            walker = player.GetComponent<PlayerController>();
            myName = PlayerPrefs.GetString("PlayerName", "Player " + UnityEngine.Random.Range(1, 100));

            // Number the vehicles in an order every copy of the game agrees on: by name and where they start
            vehicles = FindObjectsByType<Knockable>(FindObjectsInactive.Include)
                .Where(k => k.isCar || k.GetComponent<Rideable>() != null)
                .OrderBy(k => k.name, StringComparer.Ordinal).ThenBy(k => k.transform.position.x).ThenBy(k => k.transform.position.z).ThenBy(k => k.transform.position.y)
                .ToArray();

            net.Received += OnReceived;
            net.Connected += OnConnected;
            net.Lost += Clear;
            net.PlayerLeft += id =>
            {
                Remove(id);
                net.Send(GoneMsg, BitConverter.GetBytes(id), true);
            };
        }

        void OnDestroy()
        {
            GameInput.Blocked = false;
            if (Instance == this) Instance = null;
            _ = net.Leave();
        }

        /// <summary>Traffic and pedestrians are run by the host; everyone else shows what it sends.</summary>
        public bool Following => net.Online && !net.IsHost;

        /// <summary>Everyone's whereabouts, and whatever they're driving or riding.</summary>
        public IEnumerable<(Vector3 at, Vehicle vehicle)> Players()
        {
            var mine = VehicleControl.Current;
            yield return (mine != null ? mine.transform.position : player.transform.position, mine);
            foreach (var o in others.Values) if (o != null) yield return (o.Whereabouts, o.Using);
        }

        /// <summary>We knocked over a pedestrian or hit a traffic car: the host decides what it does next.</summary>
        public void TellStruck(bool person, int index, Vector3 push)
            => net.Send(StruckMsg, Pack(w => { w.Write(person); w.Write((byte)index); Write(w, push); }), true);

        // ------------------------------------------------------------------ who's here
        static byte[] PackHello(string name, string look) => Pack(w => { w.Write(name); w.Write(look); });

        /// <summary>This player has changed character.</summary>
        public void TellLook() { if (net.Online) net.Send(HelloMsg, PackHello(myName, CharacterPicker.Chosen), true); }

        string LookOf(ulong id) => looks.TryGetValue(id, out var look) ? look : "Suit";

        void OnConnected()
        {
            Clear();
            TellLook();
            if (!net.IsHost) SendPast(null);            // whatever we broke on our own breaks for them too
            if (net.IsHost || VehicleControl.Current != null) return;
            if (!Health.Dead) Health.Instance.MoveSomewhere();
        }

        void Clear()
        {
            foreach (var id in others.Keys.ToArray()) Remove(id);
            names.Clear();
            looks.Clear();
            broke.Clear();
            catchUp.Clear();
        }

        void Remove(ulong id)
        {
            if (others.TryGetValue(id, out var p) && p != null) p.Leave();
            others.Remove(id);
            names.Remove(id);
            looks.Remove(id);
        }

        void OnReceived(ulong from, byte kind, byte[] data)
        {
            if (from == net.MyId && kind != GoneMsg) return;
            try
            {
                using var r = new BinaryReader(new MemoryStream(data));
                switch (kind)
                {
                    case StateMsg:
                        var state = Read(r);
                        if (!others.TryGetValue(from, out var other) || other == null)
                        {
                            others[from] = other = RemotePlayer.Create(this, from, state, LookOf(from));
                            other.SetName(names.TryGetValue(from, out var known) ? known : "Player");
                        }
                        other.Add(state);
                        break;

                    case HelloMsg:
                        string name = r.ReadString();
                        name = name.Length > 20 ? name.Substring(0, 20) : name;
                        string look = r.ReadString();
                        bool isNew = !names.ContainsKey(from);
                        names[from] = name;
                        looks[from] = CharacterPicker.Exists(look) ? look : "Suit";
                        if (others.TryGetValue(from, out var who) && who != null) { who.SetName(name); who.SetLook(looks[from]); }
                        if (net.IsHost && isNew) Welcome(from);
                        break;

                    case ParkMsg:
                        int id = r.ReadInt16();
                        var pos = ReadVector(r);
                        var rot = ReadRotation(r);
                        parked[id] = (pos, rot);
                        // If it's still being shown in use, RemotePlayer puts it here when it catches up
                        var k = VehicleAt(id);
                        if (k != null && !k.BeingDriven) Park(k, pos, rot);
                        break;

                    case LifeMsg:
                        if (!net.IsHost && from == 0) life.Read(r);
                        break;

                    case TakenMsg:
                        int place = r.ReadByte(), times = r.ReadUInt16();
                        if (Pickups.Instance != null) Pickups.Instance.TakenByOther(place, times);
                        break;

                    case LootMsg:
                        if (!net.IsHost && from == 0 && Pickups.Instance != null) Pickups.Instance.Read(r);
                        break;

                    case HurtMsg:
                        if (r.ReadUInt64() != net.MyId) break;
                        float amount = Mathf.Clamp(ReadNumber(r), 0f, 200f);
                        var how = (Harm)r.ReadByte();
                        Health.Instance.Hurt(amount, how, from, Vector3.ClampMagnitude(ReadVector(r), 12f));
                        break;

                    case DiedMsg:
                        var harm = (Harm)r.ReadByte();
                        bool killed = r.ReadBoolean();
                        ulong killer = r.ReadUInt64();
                        Health.Instance.Announce(NameOf(from), killed ? NameOf(killer) : null, harm);
                        break;

                    case ShotMsg:
                        int which = r.ReadByte();
                        var end = ReadVector(r);
                        if (others.TryGetValue(from, out var shooter) && shooter != null && gun != null) shooter.ShowShot(gun, which, end);
                        break;

                    case BreakMsg:
                    case PastMsg:
                        for (int left = r.ReadByte(); left > 0; left--)
                        {
                            var b = ReadBreak(r);
                            if (Destruction.Instance != null) Destruction.Instance.Receive(b, from, kind == PastMsg);
                        }
                        break;

                    case StruckMsg:
                        if (!net.IsHost) break;
                        bool person = r.ReadBoolean();
                        int index = r.ReadByte();
                        life.StruckByOther(person, index, Vector3.ClampMagnitude(ReadVector(r), 25f));
                        break;

                    case GoneMsg:
                        if (!net.IsHost && from == 0) Remove(r.ReadUInt64());      // only the host can say so
                        break;
                }
            }
            catch (Exception e) when (e is IOException || e is FormatException || e is ArgumentException) { }       // garbled: ignore it
        }

        /// <summary>Host: tells a new player who else is here and where the vehicles have got to.</summary>
        void Welcome(ulong to)
        {
            net.SendTo(to, net.MyId, HelloMsg, PackHello(myName, CharacterPicker.Chosen));
            foreach (var n in names)
                if (n.Key != to) net.SendTo(to, n.Key, HelloMsg, PackHello(n.Value, LookOf(n.Key)));
            foreach (var p in parked)
                net.SendTo(to, net.MyId, ParkMsg, PackPark(p.Key, p.Value.pos, p.Value.rot));
            SendPast(to);
            if (Pickups.Instance != null) net.SendTo(to, net.MyId, LootMsg, Pack(Pickups.Instance.Write));
        }

        /// <summary>We've picked something up.</summary>
        public void TellTaken(int place, int times)
        {
            if (net.Online) net.Send(TakenMsg, Pack(w => { w.Write((byte)place); w.Write((ushort)times); }), true);
        }

        // ------------------------------------------------------------------ hurting each other
        public string NameOf(ulong id) => id == net.MyId ? myName : names.TryGetValue(id, out var n) ? n : "Player";

        /// <summary>When we last hurt someone.</summary>
        public float HitAt { get; private set; } = -9f;

        public IEnumerable<Vector3> OtherPlayers()
        {
            foreach (var o in others.Values) if (o != null) yield return o.Whereabouts;
        }

        public ulong? DriverOf(Vehicle vehicle)
        {
            foreach (var o in others.Values) if (o != null && o.Using == vehicle) return o.Id;
            return null;
        }

        /// <summary>Is this another player's body?</summary>
        public bool IsPlayer(Collider c)
        {
            foreach (var o in others.Values) if (o != null && o.Solid == c) return true;
            return false;
        }

        /// <summary>
        /// We hit something: if it's another player, they're told. True if it was their body; someone inside a car gets
        /// half of it, and what hit the car carries on as usual.
        /// </summary>
        public bool HurtPlayer(Collider c, Vector3 at, float amount, Harm how, Vector3 push)
        {
            foreach (var o in others.Values)
            {
                if (o == null) continue;
                bool bodily = o.Solid == c;
                if (!bodily && !(o.Using is DrivableCar car && c.transform.IsChildOf(car.transform))) continue;
                if (!bodily) amount *= 0.5f;
                else if (how == Harm.Shot && at.y > o.Feet.y + 1.5f) amount *= 1.6f;          // in the head
                ulong to = o.Id;
                net.Send(HurtMsg, Pack(w => { w.Write(to); w.Write(amount); w.Write((byte)how); Write(w, push); }), true);
                HitAt = Time.time;
                return bodily;
            }
            return false;
        }

        public void TellDied(Harm how, ulong? by)
        {
            Health.Instance.Announce(myName, by.HasValue ? NameOf(by.Value) : null, how);
            if (net.Online) net.Send(DiedMsg, Pack(w => { w.Write((byte)how); w.Write(by.HasValue); w.Write(by ?? 0UL); }), true);
        }

        /// <summary>We've fired, and this is where it went.</summary>
        public void TellShot(int which, Vector3 end)
        {
            if (net.Online) net.Send(ShotMsg, Pack(w => { w.Write((byte)which); Write(w, end); }), false);
        }

        // ------------------------------------------------------------------ breaking things
        const int BreaksAtOnce = 24;                    // 37 bytes each

        public void TellBroke(Break b) { if (net.Online) broke.Add(b); }

        static byte[] PackBreaks(IReadOnlyList<Break> list, int from) => Pack(w =>
        {
            int n = Mathf.Min(BreaksAtOnce, list.Count - from);
            w.Write((byte)n);
            for (int i = from; i < from + n; i++)
            {
                var b = list[i];
                w.Write(b.Id); w.Write((byte)b.Kind);
                Write(w, b.At); Write(w, b.Push);
                w.Write(b.Size); w.Write(b.Count); w.Write(b.Flags); w.Write(b.Seed);
            }
        });

        static Break ReadBreak(BinaryReader r)
        {
            var b = new Break { Id = r.ReadUInt32(), Kind = (BreakKind)r.ReadByte(), At = ReadVector(r), Push = Vector3.ClampMagnitude(ReadVector(r), 60f) };
            b.Size = Mathf.Clamp(ReadNumber(r), 0f, b.Kind == BreakKind.Smash ? 10000f : 5f);
            b.Count = r.ReadUInt16();
            b.Flags = r.ReadByte();
            b.Seed = r.ReadByte();
            return b;
        }

        /// <summary>Everything broken so far, for one player or (null) everybody. It goes out a little at a time.</summary>
        void SendPast(ulong? to)
        {
            if (Destruction.Instance == null) return;
            var log = Destruction.Instance.Log;
            for (int i = 0; i < log.Count; i += BreaksAtOnce) catchUp.Enqueue((to, PackBreaks(log, i)));
        }

        void SendBreaks()
        {
            for (int i = 0; i < broke.Count; i += BreaksAtOnce) net.Send(BreakMsg, PackBreaks(broke, i), true);
            broke.Clear();
            for (int i = 0; i < 2 && catchUp.Count > 0; i++)
            {
                var (to, data) = catchUp.Dequeue();
                if (to.HasValue) net.SendTo(to.Value, net.MyId, PastMsg, data);
                else net.Send(PastMsg, data, true);
            }
        }

        // ------------------------------------------------------------------ vehicles
        public Knockable VehicleAt(int id) => id >= 0 && id < vehicles.Length ? vehicles[id] : null;

        /// <summary>This player has got out of something: tell the others where it was left.</summary>
        public void LeftVehicle(Component vehicle)
        {
            int id = Array.IndexOf(vehicles, vehicle.GetComponent<Knockable>());
            if (id < 0) return;
            var t = vehicle.transform;
            parked[id] = (t.position, t.rotation);          // kept even offline, for anyone who joins later
            if (net.Online) net.Send(ParkMsg, PackPark(id, t.position, t.rotation), true);
        }

        /// <summary>Where another player left a vehicle, once they've got out of it.</summary>
        public void PutParked(int id)
        {
            var k = VehicleAt(id);
            if (k != null && parked.TryGetValue(id, out var p)) Park(k, p.pos, p.rot);
        }

        static void Park(Knockable k, Vector3 pos, Quaternion rot)
        {
            k.Settle();
            var body = k.GetComponent<Rigidbody>();
            body.isKinematic = true;
            k.transform.SetPositionAndRotation(pos, rot);
        }

        /// <summary>Two people got into the same thing at once: the one who was here first keeps it.</summary>
        public bool Yields(int id, ulong to)
        {
            if (VehicleControl.Current == null || VehicleAt(id) == null || VehicleControl.Current.gameObject != VehicleAt(id).gameObject) return true;
            if (to > net.MyId) return false;
            control.GetOut();
            return true;
        }

        // ------------------------------------------------------------------ sending
        void Update()
        {
            if (CharacterPicker.IsOpen || Vendors.IsOpen) { if (open) Show(false, true); }
            else if (GameInput.MenuPressed && !(open && GUIUtility.keyboardControl != 0)) Show(!open);
            else if (open && GameInput.ReleaseCursorPressed) Show(false);

            if (net.IsHost && Time.unscaledTime >= nextLife)
            {
                nextLife = Time.unscaledTime + TownLife.SendInterval;
                net.Send(LifeMsg, Pack(life.Write), false);
            }
            if (net.Online) SendBreaks();
            if (!net.Online || Time.unscaledTime < nextSend) return;
            nextSend = Time.unscaledTime + SendInterval;
            net.Send(StateMsg, Pack(w => Write(w, Now())), false);
        }

        PlayerState Now()
        {
            var vehicle = VehicleControl.Current;
            var s = new PlayerState
            {
                Position = vehicle != null ? vehicle.transform.position : player.transform.position,
                Yaw = player.transform.eulerAngles.y,
                Speed = walker.CurrentSpeed,
                Grounded = walker.Grounded || vehicle != null,
                Pitch = animator.aimPitch,
                Gun = gun != null ? gun.Showing : -1,
                Vehicle = -1,
                Attacking = gun != null && (gun.Flaming || gun.Swinging),
                Jetpack = walker.Pack != null && walker.Pack.Worn,
                Flying = walker.Pack != null && walker.Pack.Thrusting,
                Dead = Health.Dead,
                Health = (byte)Mathf.Clamp(Mathf.CeilToInt(Health.Instance.Value), 0, 100),
            };
            if (vehicle == null) return s;
            s.Vehicle = Array.IndexOf(vehicles, vehicle.GetComponent<Knockable>());
            s.VehiclePosition = vehicle.transform.position;
            s.VehicleRotation = vehicle.transform.rotation;
            s.VehicleSpeed = vehicle.Speed;
            s.VehicleSteer = vehicle.Steering;
            if (vehicle is Rideable ride && ride.Stance != null) s.Trick = ride.Stance.Code;
            return s;
        }

        static byte[] Pack(Action<BinaryWriter> write)
        {
            using var stream = new MemoryStream(64);
            using var w = new BinaryWriter(stream);
            write(w);
            w.Flush();
            return stream.ToArray();
        }

        static byte[] PackPark(int id, Vector3 pos, Quaternion rot) => Pack(w => { w.Write((short)id); Write(w, pos); Write(w, rot); });

        static void Write(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        static void Write(BinaryWriter w, Quaternion q) { w.Write(q.x); w.Write(q.y); w.Write(q.z); w.Write(q.w); }

        static void Write(BinaryWriter w, PlayerState s)
        {
            Write(w, s.Position);
            w.Write(s.Yaw); w.Write(s.Speed); w.Write(s.Pitch);
            w.Write((byte)((s.Grounded ? 1 : 0) | (s.Attacking ? 2 : 0) | (s.Jetpack ? 4 : 0) | (s.Flying ? 8 : 0) | (s.Dead ? 16 : 0)));
            w.Write(s.Health);
            w.Write((sbyte)s.Gun);
            w.Write((short)s.Vehicle);
            if (s.Vehicle < 0) return;
            Write(w, s.VehiclePosition);
            Write(w, s.VehicleRotation);
            w.Write(s.VehicleSpeed); w.Write(s.VehicleSteer);
            w.Write(s.Trick);
        }

        static PlayerState Read(BinaryReader r)
        {
            var s = new PlayerState
            {
                Position = ReadVector(r), Yaw = ReadNumber(r), Speed = ReadNumber(r), Pitch = ReadNumber(r),
                VehicleRotation = Quaternion.identity,
            };
            byte flags = r.ReadByte();
            (s.Grounded, s.Attacking, s.Jetpack, s.Flying) = ((flags & 1) != 0, (flags & 2) != 0, (flags & 4) != 0, (flags & 8) != 0);
            s.Dead = (flags & 16) != 0;
            s.Health = r.ReadByte();
            s.Gun = r.ReadSByte();
            s.Vehicle = r.ReadInt16();
            if (s.Vehicle < 0) return s;
            s.VehiclePosition = ReadVector(r);
            s.VehicleRotation = ReadRotation(r);
            s.VehicleSpeed = ReadNumber(r);
            s.VehicleSteer = ReadNumber(r);
            s.Trick = r.ReadByte();
            return s;
        }

        static float ReadNumber(BinaryReader r)
        {
            float f = r.ReadSingle();
            if (float.IsNaN(f) || Mathf.Abs(f) > 10000f) throw new FormatException();
            return f;
        }

        static Vector3 ReadVector(BinaryReader r) => new Vector3(ReadNumber(r), ReadNumber(r), ReadNumber(r));

        static Quaternion ReadRotation(BinaryReader r)
        {
            var q = new Quaternion(ReadNumber(r), ReadNumber(r), ReadNumber(r), ReadNumber(r));
            if (Quaternion.Dot(q, q) < 0.5f) throw new FormatException();
            return q.normalized;
        }

        // ------------------------------------------------------------------ the panel
        void Show(bool show, bool changing = false)
        {
            open = show;
            if (!show) PlayerPrefs.SetString("PlayerName", myName);
            if (changing) return;                       // the character screen has taken over the mouse and keys
            GameInput.Blocked = show;
            Cursor.lockState = show ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = show;
        }

        void OnGUI()
        {
            if (box == null)
            {
                box = new GUIStyle(GUI.skin.box) { padding = new RectOffset(18, 18, 14, 14) };
                text = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
                title = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            }
            if (!open)
            {
                if (!net.Online || CharacterPicker.IsOpen) return;
                string line = (string.IsNullOrEmpty(net.Code) ? "Local game" : "Code " + net.Code) + $"    {others.Count + 1} playing";
                GUI.Label(new Rect(Screen.width - 260f, 12f, 248f, 24f), line, new GUIStyle(text) { alignment = TextAnchor.UpperRight });
                return;
            }

            const float w = 400f, h = 390f;
            GUILayout.BeginArea(new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h), box);
            GUILayout.Label("Play with friends", title);
            GUILayout.Space(6f);
            if (net.Online) InGame();
            else if (net.Busy || net.Status.EndsWith("…")) GUILayout.Label(net.Status, text);
            else Lobby();
            GUILayout.FlexibleSpace();
            if (CharacterPicker.CanOpen && GUILayout.Button("Change character", GUILayout.Height(26f))) { Show(false, true); CharacterPicker.Open(); }
            if (GUILayout.Button("Back to the game", GUILayout.Height(30f))) Show(false);
            GUILayout.EndArea();
        }

        void Lobby()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Your name", text, GUILayout.Width(90f));
            myName = GUILayout.TextField(myName, 20);
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);
            if (GUILayout.Button("Host a game", GUILayout.Height(34f))) _ = net.HostWithCode();
            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Code", text, GUILayout.Width(90f));
            code = GUILayout.TextField(code, 20).Trim();
            GUI.enabled = code.Length > 0;
            // A network address (it has dots in it) connects directly; anything else is a join code
            if (GUILayout.Button("Join", GUILayout.Width(80f))) _ = code.Contains(".") ? net.JoinLocally(code) : net.JoinWithCode(code.ToUpperInvariant());
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Space(12f);
            GUILayout.Label("On one computer or home network, without a code:", text);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Host locally")) _ = net.HostLocally();
            if (GUILayout.Button("Join this computer")) _ = net.JoinLocally("127.0.0.1");
            GUILayout.EndHorizontal();
            if (net.Status.Length > 0) { GUILayout.Space(8f); GUILayout.Label(net.Status, text); }
        }

        void InGame()
        {
            if (!string.IsNullOrEmpty(net.Code))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Code: " + net.Code, title);
                if (GUILayout.Button("Copy", GUILayout.Width(80f), GUILayout.Height(28f))) GUIUtility.systemCopyBuffer = net.Code;
                GUILayout.EndHorizontal();
            }
            else if (net.IsHost) GUILayout.Label("Others on your network can type your computer's IP address as the code.", text);
            GUILayout.Space(6f);
            GUILayout.Label(myName + " (you)", text);
            foreach (var id in others.Keys) GUILayout.Label(names.TryGetValue(id, out var n) ? n : "Player", text);
            GUILayout.Space(8f);
            if (GUILayout.Button(net.IsHost ? "End the game for everyone" : "Leave", GUILayout.Height(30f)))
            {
                _ = net.Leave();
                Clear();
            }
        }
    }
}
