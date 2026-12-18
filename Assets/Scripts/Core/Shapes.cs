using UnityEngine;
using UnityEngine.Rendering;

namespace OfficeSupply
{
    /// <summary>Small helpers for assembling objects out of Unity primitives.</summary>
    public static class Shapes
    {
        /// <summary>Layers that block the camera and hold vehicles up: not the player or glass (2), nor small debris.</summary>
        public const int SolidLayers = ~((1 << 2) | (1 << Destruction.DebrisLayer));

        public static GameObject Make(PrimitiveType type, Transform parent, string name, Vector3 localPos,
            Vector3 localScale, Material mat, bool collider = true, Quaternion? localRot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            else if (type == PrimitiveType.Cylinder)
            {
                // The primitive's CapsuleCollider can't be shorter than it is wide, so a flat disc (a roundabout, a
                // table top) would collide as a sphere as wide as the disc. Collide with the cylinder's own shape.
                Object.DestroyImmediate(go.GetComponent<Collider>());
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                mc.convex = true;   // a cylinder is convex, and convex colliders also work under rigidbodies
            }
            return go;
        }

        public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            bool collider = true, Quaternion? rot = null)
            => Make(PrimitiveType.Cube, parent, name, pos, size, mat, collider, rot);

        public static GameObject Cyl(Transform parent, string name, Vector3 pos, float diameter, float height,
            Material mat, bool collider = true, Quaternion? rot = null)
            => Make(PrimitiveType.Cylinder, parent, name, pos, new Vector3(diameter, height * 0.5f, diameter), mat, collider, rot);

        public static GameObject Ball(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            bool collider = true)
            => Make(PrimitiveType.Sphere, parent, name, pos, size, mat, collider);

        public static GameObject MeshObj(Transform parent, string name, Mesh mesh, Material mat,
            Vector3 localPos = default, Quaternion? localRot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static Transform Group(Transform parent, string name, Vector3 localPos = default, float yaw = 0f)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        public static void NoShadows(GameObject go)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
        }

        /// <summary>World-space text label using the built-in legacy font.</summary>
        public static TextMesh Label(Transform parent, string name, string text, Vector3 pos, float yaw,
            float charSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                tm.font = font;
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            go.AddComponent<WorldText>();       // hidden by things in front of it, unlike the built-in font material
            return tm;
        }
    }
}
