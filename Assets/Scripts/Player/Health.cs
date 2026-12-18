using System.Collections.Generic;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>What did the damage.</summary>
    public enum Harm : byte { Shot, Melee, Fire, Blast, Fall, RunOver, Crushed }

    /// <summary>
    /// The player's health: the bar, what hurts them, dying, and coming back somewhere else in town. Each player looks
    /// after their own. Being shot or hit by someone else arrives through <see cref="Multiplayer"/>; explosions, falls,
    /// fires and vehicles are worked out here. Sits on its own object, because the player is switched off inside a car.
    /// </summary>
    public class Health : MonoBehaviour
    {
        public const float Full = 100f;
        const float RespawnSeconds = 4f, SafeSeconds = 3f, HealAfter = 8f, HealRate = 8f;
        const float SafeLanding = 13f;                  // m/s: a drop of about four metres

        public static Health Instance { get; private set; }
        public static bool Dead => Instance != null && Instance.dead;

        public float Value { get; private set; } = Full;
        /// <summary>Takes the damage first, except from falls.</summary>
        public float Armour { get; private set; }

        public void AddArmour(float amount) => Armour = Mathf.Min(Full, Armour + amount);

        VehicleControl control;
        GameObject player;
        PlayerController walker;
        CharacterController body;
        Gun gun;
        Transform model;
        bool dead;
        float lie, dropping, respawnAt, safeUntil, hurtAt = -99f, nextLook, nextBump, nextBurn, flash;
        string fate = "";
        readonly Collider[] touching = new Collider[48];
        readonly List<(string text, float until)> news = new List<(string, float)>();
        AudioClip thump;
        AudioSource voice;
        GUIStyle big, small, right, inBar;

        public static void Begin(VehicleControl control)
        {
            var h = new GameObject("Health").AddComponent<Health>();
            Instance = h;
            h.control = control;
            h.player = control.player;
            h.walker = h.player.GetComponent<PlayerController>();
            h.body = h.player.GetComponent<CharacterController>();
            h.gun = h.player.GetComponent<Gun>();
            h.model = h.player.transform.Find("Model");
            h.thump = Gun.MakeShot("Thump", 0.2f, 1.2f, 22f, 0.05f);
            h.voice = h.gameObject.AddComponent<AudioSource>();
            h.voice.spatialBlend = 0f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static bool InCar => VehicleControl.Current != null && !(VehicleControl.Current is Rideable);
        Vector3 Feet => VehicleControl.Current != null ? VehicleControl.Current.transform.position : player.transform.position;

        // ------------------------------------------------------------------ being hurt
        /// <param name="by">The other player who did it, if one did.</param>
        /// <param name="push">Speed given to the player.</param>
        public void Hurt(float amount, Harm how, ulong? by, Vector3 push)
        {
            if (dead || amount <= 0f || Time.time < safeUntil || CharacterPicker.IsOpen) return;
            float stopped = how == Harm.Fall ? 0f : Mathf.Min(Armour, amount);
            Armour -= stopped;
            Value -= amount - stopped;
            hurtAt = Time.time;
            flash = Mathf.Clamp(flash + amount / 60f, 0.15f, 0.6f);
            if (how != Harm.Fire) voice.PlayOneShot(thump, Mathf.Clamp(amount / 40f, 0.25f, 1f));
            if (VehicleControl.Current == null) walker.Shove(push);
            if (Value <= 0f) Die(how, by);
        }

        /// <summary>The player has come down on their feet at this many metres a second.</summary>
        public void Landed(float speed)
        {
            if (speed > SafeLanding) Hurt((speed - SafeLanding) * 9f, Harm.Fall, null, Vector3.zero);
        }

        /// <summary>An explosion, anyone's. Walls and car bodies take most of it.</summary>
        public void Blasted(Vector3 at, float reach, ulong? by)
        {
            Vector3 feet = Feet, chest = feet + Vector3.up * 1.1f;
            float near = Mathf.Clamp(at.y, feet.y + 0.3f, feet.y + 1.5f);
            float gap = Mathf.Max(0f, (new Vector3(feet.x, near, feet.z) - at).magnitude - 0.3f);
            if (gap >= reach) return;
            float amount = 110f * Mathf.Pow(1f - gap / reach, 1.3f);
            if (InCar) amount *= 0.5f;
            else if (Physics.Linecast(at, chest, out var hit, Shapes.SolidLayers, QueryTriggerInteraction.Ignore) && hit.collider.attachedRigidbody == null) amount *= 0.35f;
            Vector3 away = chest - at;
            Hurt(amount, Harm.Blast, by, (away.normalized + Vector3.up * 0.4f) * Mathf.Min(8f, amount * 0.12f));
        }

        /// <summary>Anything heavy and fast that's touching the player: vehicles, falling rubble, shunted cars.</summary>
        void LookForTrouble()
        {
            Vector3 feet = player.transform.position;
            int n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.5f, 0.42f, touching, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n && Time.time >= nextBump; i++)
            {
                var c = touching[i];
                if (c.transform.IsChildOf(player.transform)) continue;
                if (VehicleControl.Current != null && c.transform.IsChildOf(VehicleControl.Current.transform)) continue;
                Vector3 v = Vector3.zero;
                float amount;
                ulong? by = null;
                var how = Harm.RunOver;
                var vehicle = c.GetComponentInParent<Vehicle>();
                if (vehicle != null && vehicle.Puppeted)
                {
                    v = vehicle.transform.forward * vehicle.Speed;
                    amount = v.magnitude * (vehicle is Rideable ? 2f : 5f);
                    if (Multiplayer.Instance != null) by = Multiplayer.Instance.DriverOf(vehicle);
                }
                else if (TownLife.Instance != null && TownLife.Instance.IsTraffic(c, out v)) amount = v.magnitude * 4f;
                else
                {
                    var loose = c.attachedRigidbody;
                    if (loose == null || loose.isKinematic || loose.mass < 25f) continue;
                    v = loose.linearVelocity;
                    if (v.magnitude < 6f) continue;
                    amount = Mathf.Min(60f, v.magnitude * Mathf.Sqrt(loose.mass) * 0.35f);
                    how = Harm.Crushed;
                }
                if (v.magnitude < 4f) continue;
                // Walking into the side of something that's going past doesn't count
                Vector3 to = feet + Vector3.up - c.bounds.center;
                if (how == Harm.RunOver && Vector3.Dot(to.normalized, v.normalized) < 0.3f) continue;
                nextBump = Time.time + 0.9f;
                Hurt(amount, how, by, Vector3.ClampMagnitude(v * 0.8f + Vector3.up * 3f, 12f));
            }
        }

        // ------------------------------------------------------------------ dying and coming back
        void Die(Harm how, ulong? by)
        {
            Value = Armour = 0f;
            if (VehicleControl.Current != null) control.GetOut();
            if (gun != null) { gun.Holster(); gun.enabled = false; }
            walker.enabled = false;
            dead = true;
            dropping = 0f;
            respawnAt = Time.time + RespawnSeconds;
            var net = Multiplayer.Instance;
            fate = by.HasValue && net != null ? $"{net.NameOf(by.Value)} got you" : how switch
            {
                Harm.Fall => "You fell too far",
                Harm.Blast => "You were caught in the explosion",
                Harm.RunOver => "You were run over",
                Harm.Fire => "You burned",
                Harm.Crushed => "You were crushed",
                _ => "",
            };
            if (net != null) net.TellDied(how, by);
        }

        /// <summary>For the list of who got whom, at the top right.</summary>
        public void Announce(string victim, string killer, Harm how)
        {
            string text = killer != null ? how switch
            {
                Harm.Blast => $"{killer} blew up {victim}",
                Harm.RunOver => $"{killer} ran over {victim}",
                Harm.Fire => $"{killer} roasted {victim}",
                _ => $"{killer} got {victim}",
            } : how switch
            {
                Harm.Fall => $"{victim} fell",
                Harm.Blast => $"{victim} was blown up",
                Harm.RunOver => $"{victim} was run over",
                Harm.Fire => $"{victim} burned",
                Harm.Crushed => $"{victim} was crushed",
                _ => $"{victim} died",
            };
            news.Add((text, Time.time + 6f));
            if (news.Count > 5) news.RemoveAt(0);
        }

        void Respawn()
        {
            dead = false;
            Value = Full;
            flash = lie = 0f;
            model.localRotation = Quaternion.identity;
            model.localPosition = Vector3.zero;
            MoveSomewhere();
            walker.enabled = true;
            if (gun != null) gun.enabled = true;
            safeUntil = Time.time + SafeSeconds;
        }

        /// <summary>Puts the player at one of the town's spawn points: clear, and away from where they are and from everyone else.</summary>
        public void MoveSomewhere()
        {
            Vector3 was = player.transform.position;
            var spots = TownRoutes.SpawnPoints();
            for (int i = spots.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (spots[i], spots[j]) = (spots[j], spots[i]); }
            Vector3 best = OfficeBuilder.SpawnPoint;
            float bestRoom = -1f;
            foreach (var s in spots)
            {
                if (!Stand(s, out var at)) continue;
                float room = Mathf.Min(40f, Flat(at - was));
                if (Multiplayer.Instance != null)
                    foreach (var other in Multiplayer.Instance.OtherPlayers()) room = Mathf.Min(room, Flat(at - other));
                if (room > bestRoom) { bestRoom = room; best = at; }
                if (bestRoom >= 40f) break;                         // far enough from everything: they're shuffled, so take it
            }
            float yaw = Open(best);
            body.enabled = false;
            player.transform.SetPositionAndRotation(best + Vector3.up * 0.05f, Quaternion.Euler(0f, yaw, 0f));
            body.enabled = true;
            if (control.followCamera != null) control.followCamera.Face(yaw);
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>Somewhere to stand at or just beside a spawn point, if it isn't all rubble or parked cars.</summary>
        static bool Stand(Spot s, out Vector3 at)
        {
            at = default;
            for (int i = 0; i < 8; i++)
            {
                Vector2 off = i == 0 ? Vector2.zero : Random.insideUnitCircle * 1.6f;
                var from = new Vector3(s.X + off.x, 2.2f, s.Z + off.y);
                if (!Physics.Raycast(from, Vector3.down, out var hit, 3f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore) || hit.point.y > 0.7f) continue;
                at = hit.point;
                if (!Physics.CheckCapsule(at + Vector3.up * 0.45f, at + Vector3.up * 1.6f, 0.35f, ~(1 << Destruction.DebrisLayer), QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        /// <summary>The direction with the longest view.</summary>
        static float Open(Vector3 at)
        {
            float best = -1f, yaw = 0f;
            for (int i = 0; i < 8; i++)
            {
                float d = Physics.Raycast(at + Vector3.up * 1.5f, Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward, out var hit, 60f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore) ? hit.distance : 60f;
                if (d > best + 0.5f) { best = d; yaw = i * 45f; }
            }
            return yaw;
        }

        /// <summary>Falls on their back, or gets up again.</summary>
        public static void Lie(Transform model, ref float lie, bool down, float dt)
        {
            if (!down && lie <= 0f) return;
            lie = Mathf.MoveTowards(lie, down ? 1f : 0f, dt * (down ? 3f : 8f));
            float eased = lie * lie * (3f - 2f * lie);
            model.localRotation = Quaternion.Euler(-86f * eased, 0f, 0f);
            model.localPosition = new Vector3(0f, 0.14f * eased, 0f);
        }

        void Update()
        {
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 0.7f);
            news.RemoveAll(e => Time.time > e.until);
            if (dead)
            {
                Lie(model, ref lie, true, Time.deltaTime);
                // Shot out of the air: come down
                dropping = body.isGrounded ? -2f : dropping - 20f * Time.deltaTime;
                body.Move(Vector3.up * dropping * Time.deltaTime);
                if (Time.time >= respawnAt) Respawn();
                return;
            }
            if (Value < Full && Time.time > hurtAt + HealAfter) Value = Mathf.Min(Full, Value + HealRate * Time.deltaTime);
            if (!player.activeInHierarchy) return;                  // in a car
            if (Time.time >= nextLook) { nextLook = Time.time + 0.04f; LookForTrouble(); }
            if (!dead && Time.time >= nextBurn)
            {
                nextBurn = Time.time + 0.25f;
                if (Burning.Near(player.transform.position + Vector3.up * 0.6f, 1.1f)) Hurt(4f, Harm.Fire, null, Vector3.zero);
            }
        }

        // ------------------------------------------------------------------ on screen
        void OnGUI()
        {
            if (CharacterPicker.IsOpen) return;
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                big.normal.textColor = Color.white;
                small = new GUIStyle(big) { fontSize = 20, fontStyle = FontStyle.Normal };
                right = new GUIStyle(small) { fontSize = 15, alignment = TextAnchor.UpperRight };
                inBar = new GUIStyle(small) { fontSize = 14, fontStyle = FontStyle.Bold };
            }
            var old = GUI.color;
            void Fill(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }

            float red = dead ? 0.35f : Mathf.Max(flash, Value < 25f ? 0.1f + 0.05f * Mathf.Sin(Time.time * 5f) : 0f);
            if (red > 0.01f) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.6f, 0f, 0f, red));

            var bar = new Rect(20f, Screen.height - 46f, 240f, 24f);
            float part = Mathf.Clamp01(Value / Full);
            Fill(new Rect(bar.x - 2f, bar.y - 2f, bar.width + 4f, bar.height + 4f), new Color(0f, 0f, 0f, 0.65f));
            Color low = new Color(0.85f, 0.12f, 0.1f), middle = new Color(0.95f, 0.75f, 0.15f), high = new Color(0.25f, 0.75f, 0.3f);
            var colour = part > 0.5f ? Color.Lerp(middle, high, part * 2f - 1f) : Color.Lerp(low, middle, part * 2f);
            if (Time.time < safeUntil) colour = Color.Lerp(colour, Color.white, 0.35f + 0.35f * Mathf.Sin(Time.time * 10f));
            Fill(new Rect(bar.x, bar.y, bar.width * part, bar.height), colour);
            CharacterPicker.Say(bar, "Health  " + Mathf.CeilToInt(Value), inBar);

            if (Armour > 0f)
            {
                var vest = new Rect(bar.x, bar.y - 28f, bar.width, 18f);
                Fill(new Rect(vest.x - 2f, vest.y - 2f, vest.width + 4f, vest.height + 4f), new Color(0f, 0f, 0f, 0.65f));
                Fill(new Rect(vest.x, vest.y, vest.width * Armour / Full, vest.height), new Color(0.3f, 0.5f, 0.85f));
                CharacterPicker.Say(vest, "Armour  " + Mathf.CeilToInt(Armour), inBar);
            }

            for (int i = 0; i < news.Count; i++) CharacterPicker.Say(new Rect(Screen.width - 420f, 78f + i * 22f, 408f, 22f), news[i].text, right);

            if (!dead) return;
            float cx = Screen.width / 2f, cy = Screen.height * 0.4f;
            CharacterPicker.Say(new Rect(cx - 300f, cy - 30f, 600f, 54f), "You died", big);
            CharacterPicker.Say(new Rect(cx - 300f, cy + 26f, 600f, 30f), fate, small);
            CharacterPicker.Say(new Rect(cx - 300f, cy + 58f, 600f, 30f), $"Back in {Mathf.Max(1, Mathf.CeilToInt(respawnAt - Time.time))}", small);
        }
    }
}
