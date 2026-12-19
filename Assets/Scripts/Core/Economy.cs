using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OfficeSupply
{
    /// <summary>
    /// Keeps the frame rate up. The town is some 18,000 separate parts, so most of the work is in telling the graphics
    /// card about each one, again for its shadow and again for every lamp near it. This stops drawing parts too small to
    /// make out from where the camera is, keeps shadows to what's nearby, and puts out lamps too far off to see.
    /// F3 shows the frame rate.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class Economy : MonoBehaviour
    {
        /// <summary>Layers for parts by size. They're solid like any other: only drawing treats them differently.</summary>
        const int FirstLayer = 20;

        // Up to this size (metres, roughly how wide it looks), seen this far off, with a shadow this far off
        static readonly (float size, float seen, float shadow)[] Sizes = { (0.2f, 40f, 12f), (0.6f, 90f, 30f), (1.5f, 160f, 55f) };
        const float ShadowsTo = 60f, LampsBeyondTheirReach = 35f;

        readonly List<Light> lamps = new List<Light>();
        readonly List<FarCar> cars = new List<FarCar>();
        Camera cam;
        float nextLook, counted;
        int frames;
        string rate = "";
        bool showRate;
        GUIStyle style;

        public static void Begin()
        {
            var e = new GameObject("Economy").AddComponent<Economy>();
            e.cam = Camera.main;

            QualitySettings.shadowDistance = ShadowsTo;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowResolution = UnityEngine.ShadowResolution.VeryHigh;       // over a shorter distance, so no less sharp
            QualitySettings.pixelLightCount = Mathf.Min(QualitySettings.pixelLightCount, 2);

            float[] seen = new float[32], shadow = new float[32];               // 0 is as far as everything else
            for (int i = 0; i < Sizes.Length; i++) (seen[FirstLayer + i], shadow[FirstLayer + i]) = (Sizes[i].seen, Sizes[i].shadow);
            if (e.cam != null)
            {
                e.cam.farClipPlane = Mathf.Min(e.cam.farClipPlane, RenderSettings.fogEndDistance + 10f);     // it's all fog past that
                e.cam.layerCullDistances = seen;
                e.cam.layerCullSpherical = true;                                // so turning round doesn't change what's drawn
            }
            Light sun = null;
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (l.type == LightType.Directional) { l.layerShadowCullDistances = shadow; sun = l; }
                else e.lamps.Add(l);

            int scenery = 0, merged = 0, hidden = 0;
            var apart = new List<GameObject>();
            var world = Destruction.Instance != null ? Destruction.Instance.transform : null;
            Physics.SyncTransforms();

            // Anything on a layer of its own already (glass, people, the player) is left there
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                bool isFixed = r.GetComponentInParent<Rigidbody>(true) == null;
                if (isFixed && r.gameObject.activeInHierarchy && r.enabled && r.GetComponentInParent<PlayerController>(true) == null && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null)
                {
                    scenery++;
                    if (r.isPartOfStaticBatch) merged++;
                    else if (world != null && f.sharedMesh.isReadable && r.transform.IsChildOf(world)) apart.Add(r.gameObject);
                }
                if (r.gameObject.layer != 0) continue;
                float size = Across(r);
                if (isFixed && sun != null && r.shadowCastingMode != ShadowCastingMode.Off && (r.bounds.max.y < 0.3f || Shaded(r, size, -sun.transform.forward)))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    hidden++;
                }
                if (r.name == "Trunk") continue;                                   // or the rest of the tree would hang in the air
                for (int i = 0; i < Sizes.Length; i++)
                    if (size < Sizes[i].size) { r.gameObject.layer = FirstLayer + i; break; }
            }

            // Fixed things can be handed over many at a time once they're merged. Unity does that for scenes it has saved if
            // it's switched on for the project; otherwise it's done here
            if (world != null && merged == 0 && apart.Count > 0) StaticBatchingUtility.Combine(apart.ToArray(), world.gameObject);
            foreach (var k in FindObjectsByType<Knockable>(FindObjectsInactive.Exclude))
            {
                if (!k.isCar || k.GetComponent<Rideable>() != null) continue;
                var car = new FarCar(k);
                if (!car.Gone) e.cars.Add(car);
            }

            // Each screen of ours is placed by hand, so there's no need to lay it out first. (The multiplayer panel isn't)
            foreach (var b in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
                if (b.GetType().Namespace == nameof(OfficeSupply) && !(b is Multiplayer)) b.useGUILayout = false;

            if (!Application.isEditor && !Debug.isDebugBuild) return;
            e.gameObject.AddComponent<FrameLog>();
            Debug.Log($"[Office Supply] {scenery} fixed parts, {merged} merged by Unity, {(merged == 0 ? apart.Count : 0)} merged now; {hidden} shadows nobody sees left out; {e.cars.Count} cars simplified when far off");
        }

        /// <summary>In the shadow of something much bigger, like a roof, so its own shadow doesn't show.</summary>
        static bool Shaded(MeshRenderer r, float size, Vector3 towardsSun)
            => size < Sizes[Sizes.Length - 1].size
                && Physics.Raycast(r.bounds.center, towardsSun, out var hit, 60f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore)
                && hit.collider.attachedRigidbody == null && Across(hit.collider.bounds.size) > Mathf.Max(2f, size * 3f);

        /// <summary>How big a part looks: long thin things count as smaller than their length.</summary>
        static float Across(MeshRenderer r)
        {
            Vector3 b = Vector3.Scale(r.localBounds.size, r.transform.lossyScale);
            // (parts already merged for drawing give their bounds in the world's terms)
            if (r.isPartOfStaticBatch) b = r.bounds.size;
            return Across(b);
        }

        static float Across(Vector3 b)
        {
            float x = Mathf.Abs(b.x), y = Mathf.Abs(b.y), z = Mathf.Abs(b.z), least = Mathf.Min(x, Mathf.Min(y, z)), most = Mathf.Max(x, Mathf.Max(y, z));
            return Mathf.Sqrt(most * (x + y + z - least - most));
        }

        void LateUpdate()
        {
            if (GameInput.ShowRatePressed) showRate = !showRate;
            frames++;
            counted += Time.unscaledDeltaTime;
            if (counted >= 0.5f)
            {
                if (showRate) rate = $"{frames / counted:0} frames a second   ·   {counted / frames * 1000f:0.0} ms each";
                counted = 0f;
                frames = 0;
            }

            if (cam == null || Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.25f;
            Vector3 eye = cam.transform.position;
            for (int i = cars.Count - 1; i >= 0; i--) { if (cars[i].Gone) cars.RemoveAt(i); else cars[i].Look(eye); }
            foreach (var l in lamps)
            {
                if (l == null) continue;
                // Not switched off as such: that's how a smashed lamp is told from a working one
                float reach = l.range + LampsBeyondTheirReach;
                int lit = (l.transform.position - eye).sqrMagnitude < reach * reach ? ~0 : 0;
                if (l.cullingMask != lit) l.cullingMask = lit;
            }
        }

        void OnGUI()
        {
            if (!showRate || Event.current.type != EventType.Repaint) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperCenter };
                style.normal.textColor = Color.white;
            }
            CharacterPicker.Say(new Rect(Screen.width / 2f - 200f, 8f, 400f, 24f), rate, style);
        }
    }
}
