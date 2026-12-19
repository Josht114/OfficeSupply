using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// A car is several separate parts, some in many materials. From a distance they're swapped for a single plain shape, shared by every car
    /// of the same build.
    /// </summary>
    public sealed class FarCar
    {
        public const string Name = "FarCar";
        const float SwapAt = 42f, SwapBackAt = 37f;

        static readonly Dictionary<string, Mesh> shapes = new Dictionary<string, Mesh>();

        readonly Transform car;
        readonly List<MeshRenderer> parts = new List<MeshRenderer>();
        readonly MeshRenderer plain;
        bool far;

        public bool Gone => car == null || plain == null;

        public FarCar(Knockable k)
        {
            car = k.transform;
            k.GetComponentsInChildren(true, parts);
            parts.RemoveAll(r => !r.enabled || r.GetComponent<MeshFilter>() == null);

            // Lamps, mirrors and hubs can't be made out; the tyres go in with the bumpers
            var materials = new List<Material>();
            var groups = new List<List<CombineInstance>>();
            var key = new StringBuilder();
            Material black = null;
            foreach (var r in parts) foreach (var m in r.sharedMaterials) if (m != null && m.name == "BlackPlastic") black = m;
            foreach (var r in parts)
            {
                if (r.name == "Headlight" || r.name == "Taillight" || r.name == "Mirror" || r.name == "Hub") continue;
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var place = car.worldToLocalMatrix * r.transform.localToWorldMatrix;
                var looks = r.sharedMaterials;
                for (int s = 0; s < Mathf.Min(mesh.subMeshCount, looks.Length); s++)
                {
                    var material = r.name == "Tyre" && black != null ? black : looks[s];
                    int at = materials.IndexOf(material);
                    if (at < 0) { at = materials.Count; materials.Add(material); groups.Add(new List<CombineInstance>()); }
                    groups[at].Add(new CombineInstance { mesh = mesh, subMeshIndex = s, transform = place });
                    key.Append(at);
                }
                key.Append(mesh.name).Append(((Vector3)place.GetColumn(3)).ToString("F2")).Append(r.transform.localScale.ToString("F2"));
            }
            if (groups.Count == 0) return;

            if (!shapes.TryGetValue(key.ToString(), out var shape) || shape == null)
            {
                var pieces = new CombineInstance[groups.Count];
                for (int i = 0; i < pieces.Length; i++)
                {
                    var one = new Mesh();
                    one.CombineMeshes(groups[i].ToArray(), true, true);
                    pieces[i] = new CombineInstance { mesh = one, transform = Matrix4x4.identity };
                }
                shape = new Mesh { name = Name };
                shape.CombineMeshes(pieces, false, false);
                foreach (var p in pieces) Object.Destroy(p.mesh);
                shapes[key.ToString()] = shape;
            }
            var go = new GameObject(Name);
            go.transform.SetParent(car, false);
            go.AddComponent<MeshFilter>().sharedMesh = shape;
            plain = go.AddComponent<MeshRenderer>();
            plain.sharedMaterials = materials.ToArray();
            plain.enabled = false;
        }

        public void Look(Vector3 eye)
        {
            float gap = (car.position - eye).sqrMagnitude;
            if (far ? gap < SwapBackAt * SwapBackAt : gap > SwapAt * SwapAt) Swap(!far);
        }

        void Swap(bool toFar)
        {
            far = toFar;
            plain.enabled = far;
            foreach (var r in parts) if (r != null) r.enabled = !far;
        }

        /// <summary>Before a car comes apart: takes the plain shape away and leaves the real parts showing.</summary>
        public static void TakeApart(Knockable k)
        {
            var plain = k.transform.Find(Name);
            if (plain == null) return;
            foreach (var r in k.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = true;
            Object.DestroyImmediate(plain.gameObject);
        }
    }
}
