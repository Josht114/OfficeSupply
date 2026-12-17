using System.Collections.Generic;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// The player's pistol. G draws or holsters it (it swaps with the briefcase); while drawn the camera goes over the
    /// shoulder and the player faces where it looks. Left click fires at the crosshair, right click aims in closer,
    /// R reloads (it also reloads itself when empty). Shots knock loose light props, shove anything already loose,
    /// leave bullet holes and sparks, and put out street lamps.
    /// </summary>
    public class Gun : MonoBehaviour
    {
        public GameObject model;        // the pistol in the right hand
        public GameObject briefcase;    // hidden while the pistol is out
        public Transform muzzle;
        public int magazine = 12;
        public float fireInterval = 0.18f, reloadTime = 1.3f, range = 250f, impulse = 40f;

        public bool Equipped { get; private set; }

        int rounds;
        float nextShot, reloadDone;
        PlayerController controller;
        WalkAnimator animator;
        ThirdPersonCamera cam;
        Light flash;
        GameObject flashBall;
        LineRenderer tracer;
        float flashOff, tracerOff;
        AudioSource audioSource;
        AudioClip shotClip, clickClip;
        readonly Queue<GameObject> holes = new Queue<GameObject>();
        readonly List<(Transform t, float end, float life)> sparks = new List<(Transform, float, float)>();
        Material holeMat, sparkMat, unlitLamp;
        GUIStyle ammoStyle;
        Texture2D white;

        bool Reloading => Time.time < reloadDone;

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            animator = GetComponent<WalkAnimator>();
            rounds = magazine;
            if (model != null) model.SetActive(false);
        }

        void Start()
        {
            if (Camera.main != null) cam = Camera.main.GetComponent<ThirdPersonCamera>();
            // Made here rather than through Palette's shared cache, so playing never writes material assets
            holeMat = Palette.Create("BulletHole", new Palette.Spec { color = new Color(0.05f, 0.05f, 0.05f), smoothness = 0.1f, emission = Color.black });
            sparkMat = Palette.Create("MuzzleFlash", new Palette.Spec { color = new Color(1f, 0.75f, 0.3f), smoothness = 0.6f, emission = new Color(1f, 0.75f, 0.3f) * 3f });
            unlitLamp = Palette.Create("StreetLampBroken", new Palette.Spec { color = new Color(0.2f, 0.2f, 0.2f), smoothness = 0.6f, emission = Color.black });

            var flashGo = new GameObject("MuzzleLight");
            flashGo.transform.SetParent(muzzle, false);
            flash = flashGo.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 6f;
            flash.intensity = 4f;
            flash.color = new Color(1f, 0.8f, 0.45f);
            flash.enabled = false;
            flashBall = Shapes.Ball(muzzle, "Flash", Vector3.zero, Vector3.one * 0.12f, sparkMat, false);
            flashBall.SetActive(false);

            var tracerGo = new GameObject("Tracer");
            tracer = tracerGo.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.startWidth = 0.025f;
            tracer.endWidth = 0.01f;
            tracer.sharedMaterial = sparkMat;
            tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tracer.enabled = false;

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0f;
            shotClip = MakeShot("Gunshot", 0.35f, 1f, 22f);
            clickClip = MakeShot("DryClick", 0.03f, 0.25f, 400f);
        }

        /// <summary>A synthesised report: a burst of noise with a sharp attack and an exponential tail.</summary>
        static AudioClip MakeShot(string name, float seconds, float volume, float decay)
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
                low = Mathf.Lerp(low, noise, 0.25f);                       // some body under the crack
                float env = Mathf.Exp(-tm * decay) * Mathf.Clamp01(tm * 2000f);
                data[i] = Mathf.Clamp((noise * 0.45f + low * 0.9f) * env * volume, -1f, 1f);
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Holster()
        {
            if (!Equipped) return;
            Equipped = false;
            if (model != null) model.SetActive(false);
            if (briefcase != null) briefcase.SetActive(true);
            Apply(false, false);
        }

        void Draw()
        {
            Equipped = true;
            if (model != null) model.SetActive(true);
            if (briefcase != null) briefcase.SetActive(false);
        }

        void OnDisable()
        {
            // Getting into a car switches the player off: let go of the camera
            if (cam != null) { cam.aiming = 0; }
        }

        void Apply(bool drawn, bool aimIn)
        {
            if (controller != null) controller.faceCamera = drawn;
            if (cam != null) cam.aiming = drawn ? (aimIn ? 2 : 1) : 0;
            if (animator != null)
            {
                animator.aimRightArm = drawn;
                if (cam != null) animator.aimPitch = cam.Pitch;
            }
        }

        void Update()
        {
            UpdateEffects();
            if (GameInput.EquipPressed) { if (Equipped) Holster(); else Draw(); }
            if (!Equipped) return;

            Apply(true, GameInput.AimHeld);
            if (!Reloading && rounds < magazine && GameInput.ReloadPressed) StartReload();
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (locked && GameInput.FirePressed && Time.time >= nextShot && !Reloading)
            {
                if (rounds > 0) Fire();
                else { audioSource.PlayOneShot(clickClip, 0.6f); StartReload(); }
            }
        }

        void StartReload()
        {
            reloadDone = Time.time + reloadTime;
            rounds = magazine;
        }

        void Fire()
        {
            rounds--;
            nextShot = Time.time + fireInterval;
            var camera = Camera.main;
            Ray ray = camera != null ? camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)) : new Ray(muzzle.position, transform.forward);

            // First thing the crosshair is on, ignoring ourselves, invisible walls and anything behind the muzzle
            Vector3 target = ray.GetPoint(range);
            RaycastHit? found = null;
            var all = Physics.RaycastAll(ray, range, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(all, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in all)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponent<Renderer>() == null && h.collider.attachedRigidbody == null) continue;
                if (Vector3.Dot(h.point - muzzle.position, ray.direction) < 0.05f) continue;
                found = h;
                target = h.point;
                break;
            }

            // Effects
            flash.enabled = true;
            flashBall.SetActive(true);
            flashBall.transform.localScale = Vector3.one * Random.Range(0.1f, 0.18f);
            flashOff = Time.time + 0.05f;
            tracer.enabled = true;
            tracer.SetPosition(0, muzzle.position);
            tracer.SetPosition(1, target);
            tracerOff = Time.time + 0.05f;
            audioSource.pitch = Random.Range(0.92f, 1.06f);
            audioSource.PlayOneShot(shotClip, 0.9f);
            if (cam != null) cam.Kick(1.4f);

            if (found == null) return;
            var hit = found.Value;
            Vector3 dir = (target - muzzle.position).normalized;
            Spark(hit.point + hit.normal * 0.02f);
            Hole(hit);

            // Physics: free light props, shove anything already loose
            var k = hit.collider.GetComponentInParent<Knockable>();
            if (k != null && !k.Released && k.Mass <= 60f) k.Release(dir * impulse, hit.point);
            else if (hit.rigidbody != null && !hit.rigidbody.isKinematic) hit.rigidbody.AddForceAtPosition(dir * impulse, hit.point, ForceMode.Impulse);

            // Shooting a street light's pole puts its lamp out
            var light = hit.collider.transform.parent;
            if (light != null && light.name == "StreetLight")
            {
                var lamp = light.Find("Lamp");
                if (lamp != null) lamp.GetComponent<Renderer>().sharedMaterial = unlitLamp;
            }
        }

        void Spark(Vector3 at)
        {
            var s = Shapes.Ball(null, "Spark", at, Vector3.one * 0.18f, sparkMat, false);
            Shapes.NoShadows(s);
            sparks.Add((s.transform, Time.time + 0.15f, 0.15f));
        }

        void Hole(RaycastHit hit)
        {
            var hole = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(hole.GetComponent<Collider>());
            hole.name = "BulletHole";
            hole.GetComponent<Renderer>().sharedMaterial = holeMat;
            Shapes.NoShadows(hole);
            hole.transform.SetPositionAndRotation(hit.point + hit.normal * 0.005f, Quaternion.LookRotation(-hit.normal));
            hole.transform.localScale = Vector3.one * 0.07f;
            // Ride along with whatever it's on if that can move (its rigidbody's root isn't scaled, unlike the shapes)
            if (hit.rigidbody != null) hole.transform.SetParent(hit.rigidbody.transform, true);
            holes.Enqueue(hole);
            if (holes.Count > 60) Destroy(holes.Dequeue());
        }

        void UpdateEffects()
        {
            if (flash != null && flash.enabled && Time.time > flashOff) { flash.enabled = false; flashBall.SetActive(false); }
            if (tracer != null && tracer.enabled && Time.time > tracerOff) tracer.enabled = false;
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var (t, end, life) = sparks[i];
                if (t == null || Time.time > end) { if (t != null) Destroy(t.gameObject); sparks.RemoveAt(i); continue; }
                t.localScale = Vector3.one * 0.18f * ((end - Time.time) / life);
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
            GUI.color = old;

            if (ammoStyle == null)
                ammoStyle = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(12, 12, 8, 8) };
            string text = Reloading ? "Reloading…" : $"{rounds} / {magazine}";
            var size = ammoStyle.CalcSize(new GUIContent(text));
            GUI.Box(new Rect(Screen.width - size.x - 20f, Screen.height - size.y - 24f, size.x, size.y), text, ammoStyle);
        }
    }
}
