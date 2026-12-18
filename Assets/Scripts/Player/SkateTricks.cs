using System.Collections.Generic;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// Arcade tricks for whoever is riding a board: charged ollies, flips, grabs, spins, manuals and grinds, strung into
    /// combos worth their points times the number of tricks. Land sideways, mid-trick or off balance and you fall off
    /// and lose the lot. Added by <see cref="Rideable"/>, which does the moving, while it's being ridden.
    /// </summary>
    public class SkateTricks : MonoBehaviour
    {
        const string BestKey = "BestCombo";

        /// <summary>Long edges with these names can be ground.</summary>
        static readonly HashSet<string> Grindable = new HashSet<string>
        {
            "FlatRail", "FunboxRail", "GrindBox", "Ledge", "Coping", "Handrail", "StairHandrail", "Seat", "StripKerb", "IslandKerb",
            "Parapet", "GuardRail", "Rail",
        };
        static List<MeshRenderer> rails;

        Rideable ride;
        BoardStance stance;
        bool skateboard;

        // Combo
        readonly List<string> names = new List<string>();
        readonly Dictionary<string, int> done = new Dictionary<string, int>();
        float points, pendingUntil;
        static int total;
        int best;
        string banner;
        float bannerUntil;
        Color bannerColour;

        // Doing
        float chargeStart = -1f, lastUp = -9f, lastDown = -9f, askAt = -9f, grindUntil, bailUntil, spin, drift, nextDrift;
        int ask;
        Vector2 lastStick;

        // Grinding
        MeshRenderer rail;
        Vector3 railFrom, railWay;
        float railLength, railSpeed;
        int railSteps;

        AudioSource sound, scrape;
        AudioClip pop, land, crash;
        GUIStyle big, small;

        public bool Bailed { get; private set; }
        public bool Grinding => rail != null;
        public bool InManual => stance.Code == BoardStance.Manual || stance.Code == BoardStance.NoseManual;
        public float GrindSpeed => railSpeed;

        public void Begin(Rideable board, BoardStance pose)
        {
            ride = board;
            stance = pose;
            skateboard = ride.kind == RideKind.Skateboard;
            best = PlayerPrefs.GetInt(BestKey, 0);
            sound = gameObject.AddComponent<AudioSource>();
            scrape = gameObject.AddComponent<AudioSource>();
            pop = Gun.MakeShot("Pop", 0.09f, 0.8f, 55f, 0.3f);
            land = Gun.MakeShot("Land", 0.16f, 0.8f, 30f, 0.08f);
            crash = Gun.MakeShot("Bail", 0.4f, 1f, 12f, 0.06f);
            scrape.clip = Gun.MakeShot("Grind", 1f, 0.35f, 0f, 0.6f);
            scrape.loop = true;
        }

        /// <summary>Getting off.</summary>
        public void End()
        {
            Bank();
            Destroy(sound);
            Destroy(scrape);
            Destroy(this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Forget() { rails = null; total = 0; }

        // ------------------------------------------------------------------ the buttons
        void Update()
        {
            float now = Time.time, dt = Time.deltaTime;
            if (scrape.isPlaying != Grinding) { if (Grinding) scrape.Play(); else scrape.Stop(); }
            if (Bailed)
            {
                if (now < bailUntil) return;
                Bailed = false;
                stance.Set(BoardStance.None);
            }
            Vector2 stick = GameInput.Move;
            Flicks(stick, now);

            // Hold to crouch, let go to ollie
            if (GameInput.JumpPressed) chargeStart = now;
            if (chargeStart >= 0f && !GameInput.Brake)
            {
                if (!ride.Airborne || Grinding)
                {
                    ride.Pop(Mathf.Lerp(4.6f, 6.4f, (now - chargeStart) / 0.6f));
                    sound.PlayOneShot(pop, 0.7f);
                }
                chargeStart = -1f;
            }

            if (Grinding || InManual) { Balance(stick, now, dt); return; }
            if (ride.Airborne) { InTheAir(stick, now); return; }

            if (skateboard && ask != 0 && now - askAt < 0.35f && Mathf.Abs(ride.Speed) > 1.5f) StartManual();
            else stance.Set(chargeStart >= 0f ? BoardStance.Crouching : BoardStance.None);
            if (names.Count > 0 && now > pendingUntil && !InManual) Bank();
        }

        /// <summary>A quick up-then-down asks for a manual, down-then-up for one on the nose.</summary>
        void Flicks(Vector2 stick, float now)
        {
            if (stick.y > 0.6f && lastStick.y <= 0.6f)
            {
                if (now - lastDown < 0.3f) { ask = -1; askAt = now; }
                lastUp = now;
            }
            if (stick.y < -0.6f && lastStick.y >= -0.6f)
            {
                if (now - lastUp < 0.3f) { ask = 1; askAt = now; }
                lastDown = now;
            }
            lastStick = stick;
        }

        void InTheAir(Vector2 stick, float now)
        {
            if (skateboard && GameInput.InteractPressed) grindUntil = now + 0.6f;
            if (stance.IsFlip)
            {
                if (stance.Since < stance.Now.Time) return;
                Finish();
            }
            else if (stance.IsGrab)
            {
                if (GameInput.GrabHeld || stance.Since < 0.2f) return;
                Finish();
            }
            if (skateboard && GameInput.FlipPressed) stance.Set((byte)(BoardStance.FirstFlip + BoardStance.Direction(stick, 6)));
            else if (GameInput.GrabHeld) stance.Set((byte)(BoardStance.FirstGrab + BoardStance.Direction(stick, 2)));
            else stance.Set(BoardStance.None);
        }

        /// <summary>Counts the flip or grab that's going on.</summary>
        void Finish()
        {
            if (stance.IsFlip) Add(stance.Now.Name, stance.Now.Points);
            else if (stance.IsGrab) Add(stance.Now.Name, stance.Now.Points + stance.Since * 250f);
            stance.Set(BoardStance.None);
        }

        // ------------------------------------------------------------------ balancing
        void StartManual()
        {
            stance.Set(ask > 0 ? BoardStance.Manual : BoardStance.NoseManual);
            ask = 0;
            Add(stance.Now.Name, stance.Now.Points);
            Unsettle();
        }

        void Unsettle()
        {
            stance.Balance = Random.value < 0.5f ? -0.12f : 0.12f;
            nextDrift = 0f;
        }

        /// <summary>It tips further the further it has tipped, and harder the longer it lasts.</summary>
        void Balance(Vector2 stick, float now, float dt)
        {
            if (now > nextDrift) { nextDrift = now + Random.Range(0.3f, 0.8f); drift = Random.Range(-0.35f, 0.35f); }
            float correct = Grinding ? stick.x : -stick.y;              // in a manual, up tips the nose down
            stance.Balance += (stance.Balance * (1.1f + stance.Since * 0.25f) + drift + correct * 2.6f) * dt;
            points += (Grinding ? 200f : 100f) * dt;
            if (Mathf.Abs(stance.Balance) < 1f)
            {
                if (InManual && Mathf.Abs(ride.Speed) < 0.6f) EndManual();
                return;
            }
            // Tipping back onto all four wheels is fine; past the tail or the nose isn't
            bool back = stance.Balance > 0f;
            if (InManual && back != (stance.Code == BoardStance.Manual)) EndManual();
            else Bail();
        }

        void EndManual()
        {
            stance.Set(BoardStance.None);
            pendingUntil = Time.time + 0.3f;
        }

        // ------------------------------------------------------------------ taking off and landing
        public void TookOff()
        {
            spin = 0f;
            if (!Bailed) stance.Set(BoardStance.None);
        }

        public void Spun(float degrees) => spin += degrees;

        /// <summary>Back on the ground, <paramref name="off"/> degrees from the way it's going (forwards or backwards).</summary>
        public void Landed(float off)
        {
            if (Bailed) return;
            sound.PlayOneShot(land, 0.6f);
            bool midTrick = stance.IsFlip && stance.Since < stance.Now.Time * 0.75f || stance.IsGrab && GameInput.GrabHeld && stance.Since > 0.1f;
            if (midTrick || off > 50f) { Bail(); return; }
            if (!stance.IsGrab || stance.Since > 0.2f) Finish();
            else stance.Set(BoardStance.None);
            CountSpin();
            pendingUntil = Time.time + 0.3f;
        }

        void CountSpin()
        {
            int halves = Mathf.RoundToInt(Mathf.Abs(spin) / 180f);
            if (halves > 0) Add(halves * 180 + " Spin", 100 * halves * halves);
            spin = 0f;
        }

        void Bail()
        {
            rail = null;
            Bailed = true;
            bailUntil = Time.time + 1.5f;
            chargeStart = -1f;
            ask = 0;
            grindUntil = 0f;
            stance.Set(BoardStance.Fallen);
            sound.PlayOneShot(crash, 0.9f);
            Announce("Bail!", new Color(1f, 0.35f, 0.25f));
            Clear();
        }

        // ------------------------------------------------------------------ the score
        void Add(string trick, float worth)
        {
            done.TryGetValue(trick, out int times);
            done[trick] = times + 1;
            points += worth / (1 + times);              // doing the same thing again is worth less
            names.Add(trick);
        }

        void Bank()
        {
            if (names.Count == 0) return;
            int score = Mathf.RoundToInt(points / 10f) * 10 * names.Count;
            total += score;
            bool record = score > best;
            if (record) { best = score; PlayerPrefs.SetInt(BestKey, best); }
            Announce(record ? $"{score:N0}  Best combo!" : $"{score:N0}", record ? new Color(1f, 0.85f, 0.2f) : new Color(0.5f, 1f, 0.5f));
            Clear();
        }

        void Clear()
        {
            names.Clear();
            done.Clear();
            points = 0f;
        }

        void Announce(string text, Color colour) { banner = text; bannerColour = colour; bannerUntil = Time.time + 2f; }

        // ------------------------------------------------------------------ grinding
        /// <summary>Called each physics step in the air: catches a rail or an edge if one was asked for and is close.</summary>
        public bool Catch(Vector3 pos, Vector3 velocity, ref float yaw)
        {
            if (Bailed || Grinding || Time.time > grindUntil || velocity.y > 3f) return false;
            if (!Find(pos, 0.8f, -0.45f, 0.9f, Vector3.zero, out var found, out var from, out var way, out float length)) return false;

            Vector3 heading = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float along = Vector3.Dot(velocity, way), facing = Vector3.Dot(heading, way);
            if ((Mathf.Abs(along) > 0.8f ? along : facing) < 0f) { from += way * length; way = -way; facing = -facing; }
            (rail, railFrom, railWay, railLength, railSteps) = (found, from, way, length, 0);
            railSpeed = Mathf.Clamp(Mathf.Max(Mathf.Abs(along), new Vector2(velocity.x, velocity.z).magnitude * 0.8f), 3.5f, 12f);

            if (!stance.IsGrab || stance.Since > 0.2f) Finish();
            CountSpin();
            Vector2 stick = GameInput.Move;
            stance.Set(Mathf.Abs(stick.x) > 0.5f ? BoardStance.Boardslide : stick.y > 0.5f ? BoardStance.Nosegrind : stick.y < -0.5f ? BoardStance.FiveO
                : Mathf.Abs(facing) < 0.6f ? BoardStance.Boardslide : BoardStance.FiftyFifty);
            Add(stance.Now.Name, stance.Now.Points);
            Unsettle();
            grindUntil = 0f;
            yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + (facing < 0f ? 180f : 0f);
            return true;
        }

        /// <summary>One physics step along the rail. False when it has come off the end (or stopped).</summary>
        public bool Slide(Vector3 pos, Vector3 actual, float dt, out Vector3 velocity)
        {
            railSpeed -= (9.81f * railWay.y + 0.3f) * dt;
            railSteps++;
            velocity = railWay * railSpeed;
            bool blocked = railSteps > 8 && Vector3.Dot(actual, railWay) < railSpeed * 0.3f;
            if (blocked || railSpeed < 0.8f || rail == null || !rail.enabled) { LeaveRail(); return false; }
            float s = Vector3.Dot(pos - railFrom, railWay);
            if (s + railSpeed * dt > railLength)
            {
                // Walls and fences come in sections: carry on along the next one if it lines up
                if (!Find(railFrom + railWay * (railLength + 0.15f), 0.45f, -0.3f, 0.3f, railWay, out var next, out var from, out var way, out float length))
                {
                    velocity += Vector3.up * 1.5f;
                    LeaveRail();
                    return false;
                }
                if (Vector3.Dot(way, railWay) < 0f) { from += way * length; way = -way; }
                (rail, railFrom, railWay, railLength) = (next, from, way, length);
                s = Vector3.Dot(pos - railFrom, railWay);
                velocity = railWay * railSpeed;
            }
            velocity += Vector3.ClampMagnitude((railFrom + railWay * s - pos) / dt, 9f);
            return true;
        }

        void LeaveRail()
        {
            rail = null;
            TookOff();
        }

        /// <summary>An ollie off it.</summary>
        public Vector3 JumpOff(float power)
        {
            var v = railWay * railSpeed + Vector3.up * power;
            LeaveRail();
            return v;
        }

        /// <summary>The nearest grindable edge to a point; with <paramref name="line"/>, only one carrying on that way.</summary>
        bool Find(Vector3 pos, float reach, float below, float above, Vector3 line, out MeshRenderer found, out Vector3 from, out Vector3 way, out float length)
        {
            if (rails == null)
            {
                rails = new List<MeshRenderer>();
                foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
                    if (Grindable.Contains(r.name)) rails.Add(r);
            }
            found = null;
            from = way = Vector3.zero;
            length = 0f;
            float nearest = reach;
            foreach (var r in rails)
            {
                if (r == null || !r.enabled || r == rail) continue;
                var t = r.transform;
                Vector3 size = t.lossyScale, away = pos - t.position;
                float longest = Mathf.Max(size.x, Mathf.Max(size.y * 2f, size.z));
                if (away.sqrMagnitude > (longest + 2f) * (longest + 2f)) continue;

                Vector3 d, top, side;
                float l, width;
                if (Mathf.Abs(t.up.y) < 0.5f)                   // a round bar lying down
                {
                    if (size.y < size.x) continue;
                    (d, l, width, side, top) = (t.up, size.y * 2f, 0f, Vector3.zero, Vector3.up * size.x / 2f);
                }
                else
                {
                    bool x = size.x >= size.z;
                    (d, l, width, side, top) = (x ? t.right : t.forward, x ? size.x : size.z, x ? size.z : size.x, x ? t.forward : t.right, t.up * size.y / 2f);
                }
                if (l < 1.5f || Mathf.Abs(d.y) > 0.7f) continue;
                if (line != Vector3.zero && Mathf.Abs(Vector3.Dot(line, d)) < 0.9f) continue;

                int edges = width > 0.25f ? 2 : 1;              // wide things are ground along either edge
                for (int e = 0; e < edges; e++)
                {
                    Vector3 a = t.position + top - d * l / 2f + (edges == 1 ? Vector3.zero : side * ((e * 2 - 1) * (width / 2f - 0.04f)));
                    float s = Vector3.Dot(pos - a, d);
                    if (s < -0.4f || s > l + 0.4f) continue;
                    Vector3 gap = pos - (a + d * Mathf.Clamp(s, 0f, l));
                    if (gap.y < below || gap.y > above) continue;
                    gap.y = 0f;
                    if (gap.magnitude >= nearest) continue;
                    nearest = gap.magnitude;
                    (found, from, way, length) = (r, a, d, l);
                }
            }
            return found != null;
        }

        // ------------------------------------------------------------------ on screen
        void OnGUI()
        {
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                big.normal.textColor = Color.white;
                small = new GUIStyle(big) { fontSize = 17, wordWrap = true };
            }
            float cx = Screen.width / 2f, y = Screen.height * 0.66f;
            CharacterPicker.Say(new Rect(cx - 250f, 14f, 500f, 26f), $"Score {total:N0}     Best combo {best:N0}", small);

            var old = GUI.color;
            if (names.Count > 0)
            {
                CharacterPicker.Say(new Rect(cx - 250f, y, 500f, 38f), $"{Mathf.RoundToInt(points / 10f) * 10:N0} × {names.Count}", big);
                int first = Mathf.Max(0, names.Count - 8);
                string list = string.Join(" + ", names.GetRange(first, names.Count - first));
                CharacterPicker.Say(new Rect(cx - 350f, y + 36f, 700f, 48f), first > 0 ? "… + " + list : list, small);
            }
            else if (Time.time < bannerUntil)
            {
                GUI.color = new Color(bannerColour.r, bannerColour.g, bannerColour.b, Mathf.Clamp01(bannerUntil - Time.time));
                CharacterPicker.Say(new Rect(cx - 300f, y, 600f, 40f), banner, big);
                GUI.color = old;
            }

            if (!Grinding && !InManual) return;
            // The balance bar: lying down for grinds, standing up for manuals
            const float half = 90f;
            float off = Mathf.Clamp(stance.Balance, -1f, 1f) * half;
            float my = Screen.height * 0.45f;
            var bar = Grinding ? new Rect(cx - half, my - 130f, half * 2f, 10f) : new Rect(cx + 130f, my - half, 10f, half * 2f);
            var mark = Grinding ? new Rect(cx + off - 4f, my - 137f, 8f, 24f) : new Rect(cx + 123f, my - off - 4f, 24f, 8f);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = Color.Lerp(new Color(0.4f, 1f, 0.4f), new Color(1f, 0.25f, 0.2f), Mathf.Abs(stance.Balance));
            GUI.DrawTexture(mark, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
