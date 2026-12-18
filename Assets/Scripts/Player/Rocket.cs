using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// A rocket in flight: goes straight until it meets something, then explodes (see <see cref="Destruction.Blast"/>).
    /// </summary>
    public class Rocket : MonoBehaviour
    {
        const float Speed = 45f, Radius = 7f, Throw = 9f;

        Vector3 direction;
        float left;
        bool spent, ghost;
        Transform shooter;

        /// <param name="ghost">Another player's, only for show: their explosion arrives by itself.</param>
        /// <param name="from">Where to start looking for obstacles (the shooter's chest, so a near wall isn't skipped).</param>
        public static void Launch(Transform shooter, bool ghost, Vector3 from, Vector3 muzzle, Vector3 target, float range, Material body, Material flame)
        {
            var go = new GameObject("Rocket");
            var r = go.AddComponent<Rocket>();
            r.shooter = shooter;
            r.ghost = ghost;
            r.direction = (target - muzzle).normalized;
            r.left = range;
            go.transform.SetPositionAndRotation(muzzle, Quaternion.LookRotation(r.direction));
            Shapes.Cyl(go.transform, "Body", Vector3.zero, 0.09f, 0.45f, body, false, Quaternion.Euler(90f, 0f, 0f));
            Shapes.Ball(go.transform, "Nose", new Vector3(0f, 0f, 0.24f), new Vector3(0.09f, 0.09f, 0.22f), body, false);
            Shapes.Ball(go.transform, "Flame", new Vector3(0f, 0f, -0.35f), new Vector3(0.12f, 0.12f, 0.45f), flame, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 8f;
            l.intensity = 2f;
            l.color = new Color(1f, 0.7f, 0.35f);

            // Anything between the shooter and the muzzle goes off in their face
            Vector3 gap = muzzle - from;
            if (r.Find(from, gap.normalized, gap.magnitude, out var hit)) r.Explode(hit.point + hit.normal * 0.1f);
        }

        bool Find(Vector3 from, Vector3 dir, float distance, out RaycastHit first)
        {
            first = default;
            float best = float.MaxValue;
            foreach (var h in Physics.RaycastAll(from, dir, distance, ~0, QueryTriggerInteraction.Ignore))
                if (h.distance < best && Gun.IsTarget(h, shooter)) { best = h.distance; first = h; }
            return best < float.MaxValue;
        }

        void Update()
        {
            if (spent) return;
            float step = Speed * Time.deltaTime;
            if (Find(transform.position, direction, step, out var hit)) { Explode(hit.point + hit.normal * 0.1f); return; }
            transform.position += direction * step;
            left -= step;
            if (left <= 0f) Explode(transform.position);
        }

        void Explode(Vector3 at)
        {
            spent = true;
            if (!ghost && Destruction.Instance != null) Destruction.Instance.Blast(at, 2.3f, Radius, Throw);
            Destroy(gameObject);
        }
    }
}
