using System.Collections.Generic;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// The player's guns and melee weapons (see <see cref="WeaponBuilder"/>; V takes out a melee weapon). G draws or holsters (it swaps with the briefcase), 1-9 or Q
    /// chooses one; while drawn the camera goes over the shoulder and the player faces where it looks. Left click
    /// fires at the crosshair (hold it for automatics), right click aims in closer, R reloads (it also reloads itself
    /// when empty). Shots knock loose props, shove anything already loose, leave bullet holes and sparks, and put out
    /// street lamps; rockets blow things about, and the flamethrower sets fire to them.
    /// </summary>
    public class Gun : MonoBehaviour
    {
        public List<Weapon> weapons = new List<Weapon>();
        public GameObject briefcase;    // hidden while a gun is out

        public bool Equipped { get; private set; }
        /// <summary>Which gun is out, or -1.</summary>
        public int Showing => Equipped ? current : -1;
        /// <summary>The flamethrower is going.</summary>
        public bool Flaming => Equipped && Time.time < flameUntil;
        /// <summary>True for the first part of a swing.</summary>
        public bool Swinging => Equipped && Now.melee && Time.time < swungAt + 0.2f;

        Weapon Now => weapons[current];

        int current;
        int[] rounds;
        bool reloading;
        float nextShot, reloadDone, spin;
        PlayerController controller;
        WalkAnimator animator;
        ThirdPersonCamera cam;
        Light flash;
        GameObject flashBall;
        LineRenderer[] tracers;
        float flashOff, tracerOff, flameUntil;
        ParticleSystem stream;
        float swungAt = -9f;
        bool swingLands;                // a swing is on its way and hasn't hit yet
        int lastMelee = -1;
        TrailRenderer trail;
        AudioSource hum;
        AudioClip thudClip;
        AudioSource audioSource;
        AudioClip[] shotClips;
        AudioClip clickClip, boomClip;
        readonly Queue<GameObject> holes = new Queue<GameObject>();
        readonly List<(Transform t, float end, float life, float size)> sparks = new List<(Transform, float, float, float)>();
        Material holeMat, sparkMat, unlitLamp, rocketMat;
        GUIStyle ammoStyle;
        Texture2D white;

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            animator = GetComponent<WalkAnimator>();
        }

        // ------------------------------------------------------------------ what we've got
        bool[] owned;
        int[] spare;                    // ammunition besides what's loaded; -1 never runs out

        /// <summary>Everyone starts with a pistol and a baseball bat; the rest have to be found or bought.</summary>
        void Pockets()
        {
            if (owned != null) return;
            int n = weapons.Count;
            (owned, spare, rounds) = (new bool[n], new int[n], new int[n]);
            for (int i = 0; i < n; i++)
            {
                rounds[i] = weapons[i].magazine;
                if (weapons[i].name == "Pistol") { owned[i] = true; spare[i] = -1; }
                else if (weapons[i].name == "Baseball bat") owned[i] = true;
            }
        }

        public bool Has(int index) { Pockets(); return owned[index]; }

        /// <summary>No room for any more ammunition.</summary>
        public bool Full(int index) { Pockets(); return weapons[index].melee || spare[index] < 0 || spare[index] >= Extra(weapons[index]) * 4; }

        /// <summary>How much ammunition comes with a gun, or when it's found again.</summary>
        public static int Extra(Weapon w) => w.melee ? 0 : w.rocket ? 5 : Mathf.Max(10, w.magazine * 2);

        /// <summary>A weapon has been found or bought: takes it out if it's new, otherwise it's more ammunition.</summary>
        public void Give(int index)
        {
            Pockets();
            var w = weapons[index];
            if (!w.melee && spare[index] >= 0) spare[index] = Mathf.Min(spare[index] + Extra(w), Extra(w) * 4);
            if (owned[index]) return;
            owned[index] = true;
            if (isActiveAndEnabled && flash != null) Draw(index);
        }

        /// <summary>The next one along that we have, forwards or backwards.</summary>
        int Along(int from, int step)
        {
            for (int i = 1; i <= weapons.Count; i++)
            {
                int at = ((from + step * i) % weapons.Count + weapons.Count) % weapons.Count;
                if (owned[at]) return at;
            }
            return from;
        }

        void Start()
        {
            Pockets();
            if (Camera.main != null) cam = Camera.main.GetComponent<ThirdPersonCamera>();
            // Made here rather than through Palette's shared cache, so playing never writes material assets
            holeMat = Palette.Create("BulletHole", new Palette.Spec { color = new Color(0.05f, 0.05f, 0.05f), smoothness = 0.1f, emission = Color.black });
            sparkMat = Palette.Create("MuzzleFlash", new Palette.Spec { color = new Color(1f, 0.75f, 0.3f), smoothness = 0.6f, emission = new Color(1f, 0.75f, 0.3f) * 3f });
            unlitLamp = Palette.Create("StreetLampBroken", new Palette.Spec { color = new Color(0.2f, 0.2f, 0.2f), smoothness = 0.6f, emission = Color.black });
            rocketMat = Palette.Create("RocketBody", new Palette.Spec { color = new Color(0.75f, 0.2f, 0.1f), smoothness = 0.4f, emission = Color.black });

            var flashGo = new GameObject("MuzzleLight");
            flashGo.transform.SetParent(Now.muzzle, false);
            flash = flashGo.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 6f;
            flash.intensity = 4f;
            flash.color = new Color(1f, 0.8f, 0.45f);
            flash.enabled = false;
            flashBall = Shapes.Ball(Now.muzzle, "Flash", Vector3.zero, Vector3.one * 0.12f, sparkMat, false);
            flashBall.SetActive(false);

            int most = 1;
            foreach (var w in weapons) most = Mathf.Max(most, w.pellets);
            tracers = new LineRenderer[most];
            for (int i = 0; i < most; i++)
            {
                var tracer = new GameObject("Tracer").AddComponent<LineRenderer>();
                tracer.positionCount = 2;
                tracer.startWidth = 0.025f;
                tracer.endWidth = 0.01f;
                tracer.sharedMaterial = sparkMat;
                tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tracer.enabled = false;
                tracers[i] = tracer;
            }

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0f;
            shotClips = new AudioClip[weapons.Count];
            for (int i = 0; i < shotClips.Length; i++)
                shotClips[i] = MakeShot(weapons[i].name, weapons[i].soundSeconds, 1f, weapons[i].soundDecay, weapons[i].soundBody);
            clickClip = MakeShot("DryClick", 0.03f, 0.25f, 400f, 0.25f);
            thudClip = MakeShot("Thud", 0.22f, 1.1f, 20f, 0.07f);
            boomClip = MakeShot("Explosion", 1.8f, 1.6f, 3f, 0.03f);
        }

        /// <summary>A synthesised report: a burst of noise with a sharp attack and an exponential tail. A lower
        /// <paramref name="body"/> gives a deeper boom under the crack.</summary>
        internal static AudioClip MakeShot(string name, float seconds, float volume, float decay, float body)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            var rnd = new System.Random(5);
            float low = 0f;
            for (int i = 0; i < n; i++)
            {
                float tm = (float)i / rate;
                float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                low = Mathf.Lerp(low, noise, body);
                float env = Mathf.Exp(-tm * decay) * Mathf.Clamp01(tm * 2000f);
                data[i] = Mathf.Clamp((noise * 0.45f * Mathf.Clamp01(body * 4f) + low * 0.45f / Mathf.Sqrt(body)) * env * volume, -1f, 1f);
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>The laser sword's: a low mains-like buzz that loops without a click.</summary>
        static AudioClip MakeHum()
        {
            const int rate = 22050;
            var data = new float[rate];
            for (int i = 0; i < rate; i++)
            {
                float t = (float)i / rate * Mathf.PI * 2f;
                data[i] = (Mathf.Sin(t * 92f) * 0.5f + Mathf.Sin(t * 184f) * 0.25f + Mathf.Sin(t * 277f) * 0.12f) * (0.8f + 0.2f * Mathf.Sin(t * 6f));
            }
            var clip = AudioClip.Create("Hum", rate, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Hum(bool on)
        {
            if (hum == null)
            {
                if (!on) return;
                hum = gameObject.AddComponent<AudioSource>();
                hum.clip = MakeHum();
                hum.loop = true;
                hum.volume = 0.12f;
            }
            if (hum.isPlaying != on) { if (on) hum.Play(); else hum.Stop(); }
        }

        public void Holster()
        {
            if (!Equipped) return;
            Equipped = false;
            reloading = false;
            spin = 0f;
            Now.model.SetActive(false);
            swingLands = false;
            Hum(false);
            if (briefcase != null) briefcase.SetActive(true);
            Apply(false, false);
        }

        void Draw(int index)
        {
            if (Equipped && index == current) return;
            if (Equipped) Now.model.SetActive(false);
            current = index;
            Equipped = true;
            reloading = false;                  // changing guns abandons a reload
            spin = 0f;
            nextShot = Time.time + 0.25f;
            swingLands = false;
            if (Now.melee) lastMelee = index;
            Hum(Now.energy);
            Now.model.SetActive(true);
            if (briefcase != null) briefcase.SetActive(false);
            flash.transform.SetParent(Now.muzzle, false);
            flashBall.transform.SetParent(Now.muzzle, false);
        }

        void OnDisable()
        {
            // Getting into a vehicle switches this off: let go of the camera and leave no flash hanging
            if (cam != null) cam.aiming = 0;
            flameUntil = 0f;
            swingLands = false;
            Hum(false);
            Flames.Run(stream, false);
            if (flash != null) flash.enabled = false;
            if (flashBall != null) flashBall.SetActive(false);
            if (tracers != null) foreach (var t in tracers) if (t != null) t.enabled = false;
            foreach (var s in sparks) if (s.t != null) Destroy(s.t.gameObject);
            sparks.Clear();
        }

        void Apply(bool drawn, bool aimIn)
        {
            if (controller != null) controller.faceCamera = drawn;
            if (cam != null)
            {
                cam.aiming = drawn ? (aimIn ? 2 : 1) : 0;
                if (drawn) cam.aimZoom = Now.zoom;
            }
            if (animator != null)
            {
                animator.aiming = drawn;
                if (drawn) { animator.aimPose = Now.pose; animator.foregrip = Now.foregrip; }
                if (cam != null) animator.aimPitch = cam.Pitch;
            }
        }

        void Update()
        {
            UpdateEffects();
            if (weapons.Count == 0) return;
            int slot = GameInput.WeaponSlotPressed;
            if (slot >= 0 && slot < weapons.Count)
            {
                if (owned[slot]) Draw(slot);
                else if (Wallet.Instance != null) Wallet.Instance.Say($"You haven't got the {weapons[slot].name.ToLowerInvariant()} yet", Color.white);
            }
            else if (GameInput.MeleePressed) DrawMelee();
            else if (GameInput.NextWeaponPressed) Draw(Equipped ? Along(current, 1) : current);
            else if (GameInput.PreviousWeaponPressed) Draw(Equipped ? Along(current, -1) : current);
            else if (GameInput.EquipPressed) { if (Equipped) Holster(); else Draw(current); }
            if (!Equipped) return;

            var w = Now;
            Apply(true, GameInput.AimHeld && !w.melee);
            if (w.melee) { Melee(w); return; }
            if (reloading && Time.time >= reloadDone)
            {
                reloading = false;
                int load = spare[current] < 0 ? w.magazine - rounds[current] : Mathf.Min(w.magazine - rounds[current], spare[current]);
                rounds[current] += load;
                if (spare[current] > 0) spare[current] -= load;
            }
            if (rounds[current] < w.magazine && GameInput.ReloadPressed) StartReload();

            bool trigger = !reloading && (w.automatic ? GameInput.FireHeld : GameInput.FirePressed);
            bool ready = true;
            if (w.spinUp > 0f)
            {
                spin = Mathf.MoveTowards(spin, trigger ? 1f : 0f, Time.deltaTime / w.spinUp);
                if (w.barrels != null) w.barrels.Rotate(0f, 0f, spin * 1400f * Time.deltaTime, Space.Self);
                ready = spin >= 1f;
            }
            if (!trigger || !ready || Time.time < nextShot) return;
            if (rounds[current] > 0) Fire(w);
            else { audioSource.PlayOneShot(clickClip, 0.6f); nextShot = Time.time + 0.3f; StartReload(); }
        }

        // ------------------------------------------------------------------ melee
        /// <summary>The one used last, or the next along if one's already out.</summary>
        void DrawMelee()
        {
            int from = Equipped && Now.melee ? current + 1 : lastMelee >= 0 ? lastMelee : 0;
            for (int i = 0; i < weapons.Count; i++)
            {
                int at = (from + i) % weapons.Count;
                if (weapons[at].melee && owned[at]) { Draw(at); return; }
            }
        }

        void Melee(Weapon w)
        {
            if (swingLands && Time.time >= swungAt + w.interval * WalkAnimator.SwingHitsAt) { swingLands = false; Land(w); }
            if (trail != null) trail.emitting = Time.time > swungAt + w.interval * 0.25f && Time.time < swungAt + w.interval * 0.6f;
            if (!GameInput.FireHeld || Time.time < nextShot) return;
            nextShot = Time.time + w.interval;
            swungAt = Time.time;
            swingLands = true;
            animator.Swing(w.interval);
            audioSource.pitch = Random.Range(0.85f, 1.15f);
            audioSource.PlayOneShot(shotClips[current], w.soundVolume);
            Trail(w);
        }

        /// <summary>The streak that follows the tip.</summary>
        void Trail(Weapon w)
        {
            if (trail == null)
            {
                trail = new GameObject("Trail").AddComponent<TrailRenderer>();
                trail.material = new Material(Shader.Find("Sprites/Default"));
                trail.time = 0.14f;
                trail.minVertexDistance = 0.04f;
                trail.startWidth = 0.22f;
                trail.endWidth = 0.02f;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (trail.transform.parent != w.muzzle)
            {
                trail.transform.SetParent(w.muzzle, false);
                trail.transform.localPosition = Vector3.back * 0.1f;
                trail.emitting = false;
                trail.Clear();
            }
            var colour = w.energy ? new Color(0.35f, 1f, 0.55f, 0.75f) : new Color(1f, 1f, 1f, 0.22f);
            trail.startColor = colour;
            trail.endColor = new Color(colour.r, colour.g, colour.b, 0f);
        }

        /// <summary>The swing connects: everyone and everything loose in front, and whatever is straight ahead takes the damage.</summary>
        void Land(Weapon w)
        {
            var camera = Camera.main;
            Vector3 way = camera != null ? camera.transform.forward : transform.forward;
            bool struck = false;
            var done = new HashSet<Component>();
            foreach (var c in Physics.OverlapSphere(Chest + way * w.reach * 0.5f, w.reach * 0.65f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c.transform.IsChildOf(transform)) continue;
                Vector3 to = c.bounds.ClosestPoint(Chest) - Chest;
                to.y = 0f;
                var flat = new Vector3(way.x, 0f, way.z);
                if (to.sqrMagnitude > 0.1f && Vector3.Angle(to, flat) > 65f || Blocked(c)) continue;
                if (TownLife.Instance != null && TownLife.Instance.Struck(c, flat.normalized * Mathf.Clamp(w.impulse / 30f, 2f, 8f))) { struck = true; continue; }
                if (Net != null && Net.IsPlayer(c)) { Net.HurtPlayer(c, c.bounds.center, w.Damage, Harm.Melee, flat.normalized * 5f); struck = true; continue; }
                var k = c.GetComponentInParent<Knockable>();
                Component thing = k != null ? (Component)k : c.attachedRigidbody;
                if (thing == null || !done.Add(thing)) continue;
                if (Net != null) Net.HurtPlayer(c, c.bounds.center, w.Damage, Harm.Melee, Vector3.zero);      // whoever is in that car
                Vector3 push = (flat.normalized + Vector3.up * 0.25f) * w.impulse, point = c.bounds.ClosestPoint(Chest + way * w.reach * 0.6f);
                if (k != null) { if (k.Released || k.Mass <= w.maxKnockMass) { k.Release(push, point); PutOutLamp(k.transform); struck = true; } }
                else if (!c.attachedRigidbody.isKinematic) { c.attachedRigidbody.AddForceAtPosition(push, point, ForceMode.Impulse); struck = true; }
            }

            // Straight ahead first, then a little to either side
            var from = camera != null ? camera.transform.position : Chest;
            float ahead = Vector3.Dot(Chest - from, way);
            foreach (float turn in new[] { 0f, -14f, 14f })
            {
                var ray = new Ray(from, Quaternion.AngleAxis(turn, Vector3.up) * way);
                if (!FirstHit(ray, ahead + w.reach, out var hit)) continue;
                struck = true;
                Spark(hit.point + hit.normal * 0.03f, w.energy ? 0.3f : 0.12f, 0.15f);
                if (hit.collider.GetComponentInParent<WalkAnimator>() != null) break;       // a person
                if (w.energy) Hole(hit, 0.35f, Flames.Scorch);
                if (Destruction.Instance != null) Destruction.Instance.Bullet(hit, ray.direction, w.smash);
                break;
            }
            if (!struck) return;
            audioSource.PlayOneShot(thudClip, w.energy ? 0.35f : 0.8f);
            if (cam != null) cam.Kick(Mathf.Min(w.recoil, 2.5f));
            if (TownLife.Instance != null) TownLife.Instance.Frighten(transform.position, 10f);
        }

        /// <summary>Is there a wall between us and it?</summary>
        bool Blocked(Collider c)
            => Physics.Linecast(Chest, c.bounds.center, out var hit, Shapes.SolidLayers, QueryTriggerInteraction.Ignore)
                && hit.collider != c && hit.collider.attachedRigidbody == null && hit.distance < (c.bounds.ClosestPoint(Chest) - Chest).magnitude;

        void StartReload()
        {
            if (reloading || spare[current] == 0) return;
            reloading = true;
            reloadDone = Time.time + Now.reload;
        }

        static Multiplayer Net => Multiplayer.Instance;

        Vector3 Chest => transform.position + Vector3.up * 1.4f;

        /// <summary>Can a shot hit this? Not ourselves, and not invisible walls.</summary>
        public static bool IsTarget(RaycastHit h, Transform shooter)
            => !h.collider.transform.IsChildOf(shooter) && (h.collider.GetComponent<Renderer>() != null || h.collider.attachedRigidbody != null);

        /// <summary>The first thing along a line of sight, ignoring anything between the camera and the player.</summary>
        bool FirstHit(Ray ray, float range, out RaycastHit first)
        {
            first = default;
            float best = float.MaxValue;
            foreach (var h in Physics.RaycastAll(ray, range, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.distance >= best || !IsTarget(h, transform)) continue;
                if (Vector3.Dot(h.point - Chest, ray.direction) < 0.3f) continue;
                best = h.distance;
                first = h;
            }
            return best < float.MaxValue;
        }

        void Fire(Weapon w)
        {
            rounds[current]--;
            if (TownLife.Instance != null) TownLife.Instance.Frighten(transform.position, 28f);
            nextShot = Time.time + w.interval;
            var camera = Camera.main;
            Ray aim = camera != null ? camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)) : new Ray(Chest, transform.forward);

            flash.enabled = true;
            flashBall.SetActive(!w.flame);
            flashBall.transform.localScale = Vector3.one * Random.Range(0.1f, 0.18f) * (w.pellets > 1 || w.rocket ? 1.6f : 1f);
            flashOff = Time.time + 0.05f;
            audioSource.pitch = Random.Range(0.94f, 1.05f);
            audioSource.PlayOneShot(shotClips[current], w.soundVolume);
            if (cam != null) cam.Kick(w.recoil);

            if (w.flame) Spray(w, aim);
            else if (w.rocket)
            {
                Vector3 goal = FirstHit(aim, w.range, out var ahead) ? ahead.point : aim.GetPoint(w.range);
                if (Net != null) Net.TellShot(current, goal);
                Rocket.Launch(transform, false, Chest, w.muzzle.position, goal, w.range, rocketMat, sparkMat);
            }
            else
            {
                float spread = w.spread * (GameInput.AimHeld && w.pellets == 1 ? 0.5f : 1f);
                var basis = Quaternion.LookRotation(aim.direction);
                for (int i = 0; i < w.pellets; i++)
                {
                    Vector2 off = Random.insideUnitCircle * spread;
                    Shoot(w, new Ray(aim.origin, basis * Quaternion.Euler(off.y, off.x, 0f) * Vector3.forward), tracers[i]);
                }
                if (Net != null) Net.TellShot(current, tracers[0].GetPosition(1));
                tracerOff = Time.time + 0.05f;
            }
            if (rounds[current] == 0) StartReload();
        }

        /// <summary>A lick of flame: knocks people down and sets fire to whatever is in front of the nozzle.</summary>
        void Spray(Weapon w, Ray aim)
        {
            flameUntil = Time.time + w.interval + 0.08f;
            if (stream == null) stream = Flames.Stream(w.muzzle);
            float ahead = Vector3.Dot(Chest - aim.origin, aim.direction);
            stream.transform.rotation = Quaternion.LookRotation(aim.GetPoint(ahead + w.range) - w.muzzle.position);
            Vector2 off = Random.insideUnitCircle * w.spread;
            var ray = new Ray(aim.origin, Quaternion.LookRotation(aim.direction) * Quaternion.Euler(off.y, off.x, 0f) * Vector3.forward);
            if (!FirstHit(ray, ahead + w.range, out var hit)) return;
            if (Net != null && Net.HurtPlayer(hit.collider, hit.point, w.Damage, Harm.Fire, Vector3.zero)) return;
            if (TownLife.Instance != null && TownLife.Instance.Struck(hit.collider, ray.direction * 2f)) return;
            if (hit.collider.GetComponentInParent<WalkAnimator>() != null) return;       // another player
            if (Burning.Light(hit)) Hole(hit, 0.9f, Flames.Scorch);
            if (Destruction.Instance != null) Destruction.Instance.Bullet(hit, ray.direction, 0.05f);
        }

        void Shoot(Weapon w, Ray ray, LineRenderer tracer)
        {
            bool found = FirstHit(ray, w.range, out var hit);
            tracer.enabled = true;
            tracer.SetPosition(0, w.muzzle.position);
            tracer.SetPosition(1, found ? hit.point : ray.GetPoint(w.range));
            if (!found) return;

            Spark(hit.point + hit.normal * 0.02f, 0.18f, 0.15f);
            if (Net != null && Net.HurtPlayer(hit.collider, hit.point, w.Damage, Harm.Shot, ray.direction * Mathf.Min(3f, w.impulse / 60f))) return;
            if (TownLife.Instance != null && TownLife.Instance.Struck(hit.collider, ray.direction * 2f)) return;
            Hole(hit);

            // Physics: free props this gun is strong enough to move, shove anything already loose
            var k = hit.collider.GetComponentInParent<Knockable>();
            if (k != null && !k.Released && k.Mass <= w.maxKnockMass) k.Release(ray.direction * w.impulse, hit.point);
            else if (hit.rigidbody != null && !hit.rigidbody.isKinematic) hit.rigidbody.AddForceAtPosition(ray.direction * w.impulse, hit.point, ForceMode.Impulse);

            if (hit.collider.transform.parent != null) PutOutLamp(hit.collider.transform.parent);

            // Harder-hitting guns break things sooner: a sniper round goes through a wall, a pistol needs three or four
            if (Destruction.Instance != null) Destruction.Instance.Bullet(hit, ray.direction, w.impulse / 120f);
        }

        /// <summary>If this is a street light, its lamp goes out.</summary>
        public void PutOutLamp(Transform streetLight)
        {
            if (streetLight.name != "StreetLight") return;
            var lamp = streetLight.Find("Lamp");
            if (lamp != null) lamp.GetComponent<Renderer>().sharedMaterial = unlitLamp;
        }

        /// <summary>Another player's shot: the flash, the streak and the noise. What it did arrives separately.</summary>
        public void ShowOther(Weapon w, int index, Vector3 end, Transform shooter)
        {
            if (shotClips == null || index >= shotClips.Length) return;
            Vector3 from = w.muzzle.position;
            var ear = Camera.main != null ? Camera.main.transform.position : from;
            float far = (from - ear).magnitude;
            AudioSource.PlayClipAtPoint(shotClips[index], ear + Vector3.ClampMagnitude(from - ear, 3f), w.soundVolume * Mathf.Clamp01(1.05f - far / 150f));
            if (w.rocket) { Rocket.Launch(shooter, true, shooter.position + Vector3.up * 1.4f, from, end, w.range, rocketMat, sparkMat); return; }
            var go = new GameObject("Tracer");
            go.transform.position = from;
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.startWidth = 0.03f;
            line.endWidth = 0.015f;
            line.sharedMaterial = sparkMat;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.SetPosition(0, from);
            line.SetPosition(1, end);
            var l = go.AddComponent<Light>();
            l.range = 6f;
            l.intensity = 4f;
            l.color = new Color(1f, 0.8f, 0.45f);
            Destroy(go, 0.06f);
        }

        /// <summary>The fireball and bang of a rocket going off.</summary>
        public void ExplosionAt(Vector3 at)
        {
            Spark(at, 5f, 0.45f);
            for (int i = 0; i < 10; i++) Spark(at + Random.insideUnitSphere * 2.2f, Random.Range(0.8f, 2f), Random.Range(0.25f, 0.6f));
            var ear = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(boomClip, ear + Vector3.ClampMagnitude(at - ear, 3f), 1f);
        }

        void Spark(Vector3 at, float size, float life)
        {
            var s = Shapes.Ball(null, "Spark", at, Vector3.one * size, sparkMat, false);
            Shapes.NoShadows(s);
            sparks.Add((s.transform, Time.time + life, life, size));
        }

        void Hole(RaycastHit hit) => Hole(hit, 0.07f, holeMat);

        void Hole(RaycastHit hit, float size, Material mat)
        {
            var hole = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(hole.GetComponent<Collider>());
            hole.name = "BulletHole";
            hole.GetComponent<Renderer>().sharedMaterial = mat;
            Shapes.NoShadows(hole);
            hole.transform.SetPositionAndRotation(hit.point + hit.normal * 0.005f, Quaternion.LookRotation(-hit.normal));
            hole.transform.localScale = Vector3.one * size;
            // Ride along with whatever it's on if that can move (its rigidbody's root isn't scaled, unlike the shapes)
            if (hit.rigidbody != null) hole.transform.SetParent(hit.rigidbody.transform, true);
            holes.Enqueue(hole);
            if (holes.Count > 120) Destroy(holes.Dequeue());
        }

        /// <summary>Takes away the marks on a piece of wall that has just been knocked out.</summary>
        public void ClearHoles(Bounds where)
        {
            foreach (var h in holes) if (h != null && where.Contains(h.transform.position)) h.SetActive(false);
        }

        void UpdateEffects()
        {
            Flames.Run(stream, Flaming);
            if (flash != null && flash.enabled && Time.time > flashOff) { flash.enabled = false; flashBall.SetActive(false); }
            if (tracers != null && Time.time > tracerOff) foreach (var tr in tracers) tr.enabled = false;
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var (t, end, life, size) = sparks[i];
                if (t == null || Time.time > end) { if (t != null) Destroy(t.gameObject); sparks.RemoveAt(i); continue; }
                t.localScale = Vector3.one * size * ((end - Time.time) / life);
            }
        }

        void OnGUI()
        {
            if (!Equipped) return;
            if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
            float cx = Screen.width / 2f, cy = Screen.height / 2f;
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.9f);
            const float gap = 4f, len = 8f, th = 2f;
            GUI.DrawTexture(new Rect(cx - gap - len, cy - th / 2f, len, th), white);
            GUI.DrawTexture(new Rect(cx + gap, cy - th / 2f, len, th), white);
            GUI.DrawTexture(new Rect(cx - th / 2f, cy - gap - len, th, len), white);
            GUI.DrawTexture(new Rect(cx - th / 2f, cy + gap, th, len), white);
            if (Net != null && Time.time < Net.HitAt + 0.18f)
            {
                // We got someone
                GUI.color = new Color(1f, 0.2f, 0.15f, 0.95f);
                for (int i = 6; i <= 13; i++)
                    foreach (var (sx, sy) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }) GUI.DrawTexture(new Rect(cx + sx * i - 1f, cy + sy * i - 1f, 2f, 2f), white);
            }
            GUI.color = old;

            if (ammoStyle == null)
                ammoStyle = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(12, 12, 8, 8) };
            string text = Now.melee ? Now.name : $"{current + 1}  {Now.name}    " + (reloading ? "Reloading…" : $"{rounds[current]} / {(spare[current] < 0 ? "∞" : spare[current].ToString())}");
            var size = ammoStyle.CalcSize(new GUIContent(text));
            GUI.Box(new Rect(Screen.width - size.x - 20f, Screen.height - size.y - 24f, size.x, size.y), text, ammoStyle);
        }
    }
}
