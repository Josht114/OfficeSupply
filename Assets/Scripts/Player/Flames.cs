using UnityEngine;

namespace OfficeSupply
{
    /// <summary>Fire made of particles: the flamethrower's jet, things burning, and the jetpack's exhaust.</summary>
    public static class Flames
    {
        static Material flame, scorch;
        static Texture2D soft;

        static Texture2D Soft()
        {
            if (soft != null) return soft;
            const int n = 64;
            soft = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "SoftDot", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - n / 2f + 0.5f, y - n / 2f + 0.5f).magnitude / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    soft.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
            soft.Apply();
            return soft;
        }

        /// <summary>A soft-edged dot in one colour, not affected by light.</summary>
        public static Material Flat(string name, Color colour)
            => new Material(Shader.Find("Sprites/Default")) { name = name, mainTexture = Soft(), color = colour };

        /// <summary>A soft black mark for burnt walls.</summary>
        public static Material Scorch => scorch != null ? scorch : scorch = Flat("Scorch", new Color(0.02f, 0.015f, 0.01f, 0.85f));

        /// <summary>The flamethrower's: about 9 m long, stopped by walls.</summary>
        public static ParticleSystem Stream(Transform parent)
        {
            var ps = Make(parent, "Flames", 110f, 0.45f, 0.65f, 13f, 16f, 0.18f, 0.4f, 4f, 5f, -0.15f, true);
            var hit = ps.collision;
            hit.enabled = true;
            hit.type = ParticleSystemCollisionType.World;
            hit.quality = ParticleSystemCollisionQuality.Medium;
            hit.collidesWith = Shapes.SolidLayers;
            hit.bounce = 0.05f;
            hit.dampen = 0.8f;
            hit.lifetimeLoss = 0.4f;
            hit.radiusScale = 0.2f;
            return ps;
        }

        /// <summary>A fire burning on something.</summary>
        public static ParticleSystem Fire(Transform parent) => Make(parent, "Fire", 26f, 0.5f, 1f, 0.6f, 1.4f, 0.35f, 0.75f, 1.2f, 14f, -0.12f, true);

        /// <summary>One nozzle of the jetpack, pointing along the parent's +Z.</summary>
        public static ParticleSystem Jet(Transform parent) => Make(parent, "Jet", 70f, 0.12f, 0.28f, 7f, 10f, 0.1f, 0.18f, 1.6f, 4f, 0f, false);

        public static void Run(ParticleSystem ps, bool on)
        {
            if (ps == null) return;
            var emission = ps.emission;
            if (emission.enabled != on) emission.enabled = on;
        }

        static ParticleSystem Make(Transform parent, string name, float rate, float lifeMin, float lifeMax, float speedMin, float speedMax,
            float sizeMin, float sizeMax, float growth, float angle, float gravity, bool smoky)
        {
            if (flame == null) flame = Flat("Flame", Color.white);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = 2;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = gravity;
            main.maxParticles = 160;

            var emission = ps.emission;
            emission.rateOverTime = rate;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = 0.02f;

            var fade = new Gradient();
            fade.SetKeys(new[]
            {
                new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.6f, 0.12f), 0.3f),
                new GradientColorKey(new Color(0.85f, 0.2f, 0.04f), 0.65f), new GradientColorKey(smoky ? new Color(0.12f, 0.1f, 0.1f) : new Color(0.8f, 0.2f, 0.05f), 1f),
            }, new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.75f, 0.5f), new GradientAlphaKey(0f, 1f) });
            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            colour.color = fade;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, growth > 2f ? 0.4f : 1f, 1f, growth));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = flame;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }
    }

    /// <summary>A fire on something: burns for a few seconds, weakening what it's on until that gives way.</summary>
    public class Burning : MonoBehaviour
    {
        const int Most = 30;
        static int count;
        static readonly System.Collections.Generic.List<Burning> all = new System.Collections.Generic.List<Burning>();

        RaycastHit on;
        bool fixedThing;
        float until, next;
        ParticleSystem fire;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Forget() { count = 0; all.Clear(); }

        /// <summary>Is anything alight this close?</summary>
        public static bool Near(Vector3 at, float distance)
        {
            foreach (var b in all) if (b.fire != null && (b.transform.position - at).sqrMagnitude < distance * distance) return true;
            return false;
        }

        /// <summary>Sets fire to a spot, unless it's already alight or there's enough burning. True if it caught.</summary>
        public static bool Light(RaycastHit hit)
        {
            if (count >= Most) return false;
            foreach (var b in FindObjectsByType<Burning>(FindObjectsInactive.Exclude))
                if ((b.transform.position - hit.point).sqrMagnitude < 0.8f) { b.until = Mathf.Max(b.until, Time.time + 3f); return false; }
            var go = new GameObject("Burning");
            go.transform.SetPositionAndRotation(hit.point + hit.normal * 0.05f, Quaternion.LookRotation(Vector3.up));
            if (hit.rigidbody != null) go.transform.SetParent(hit.rigidbody.transform, true);
            var burning = go.AddComponent<Burning>();
            burning.on = hit;
            burning.fixedThing = hit.rigidbody == null;
            burning.until = Time.time + Random.Range(5f, 8f);
            burning.next = Time.time + 0.6f;
            burning.fire = Flames.Fire(go.transform);
            Flames.Run(burning.fire, true);
            return true;
        }

        void Awake() { count++; all.Add(this); }
        void OnDestroy() { count--; all.Remove(this); }

        void Update()
        {
            if (fire == null) return;
            bool gone = on.collider == null || !on.collider.enabled;
            if (Time.time > until || gone)
            {
                // Let the last flames finish
                Flames.Run(fire, false);
                fire = null;
                Destroy(gameObject, 1.2f);
                return;
            }
            transform.rotation = Quaternion.LookRotation(Vector3.up);       // flames rise, whichever way up it ends
            if (Time.time < next) return;
            next = Time.time + 0.6f;
            if (fixedThing && Destruction.Instance != null) Destruction.Instance.Bullet(on, -on.normal, 0.12f);
        }
    }
}
