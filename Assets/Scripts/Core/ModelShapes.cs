using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// Ready-made models (cars, guns, trees, furniture) from Resources/Models. Tools/Models/bake.py made the files: each
    /// holds a few named parts, already sized, facing +Z and with the game's own names for what their surfaces are made of.
    /// Anything without a file is built from plain shapes instead.
    /// </summary>
    public static class ModelShapes
    {
        sealed class Shape { public Mesh Mesh; public string[] Looks; }

        static readonly Dictionary<string, Dictionary<string, Shape>> loaded = new Dictionary<string, Dictionary<string, Shape>>();

        public static bool Has(string model) => Find(model) != null;

        public static Bounds Size(string model, string part) => Find(model)[part].Mesh.bounds;

        /// <summary>Puts one part of a model in the scene. It has no collider.</summary>
        /// <param name="swap">Surfaces to give another material, like a car's paint.</param>
        public static GameObject Place(Transform parent, string model, string part, Vector3 pos = default, float yaw = 0f,
            Vector3? scale = null, params (string look, Material material)[] swap)
        {
            var shape = Find(model)[part];
            var materials = new Material[shape.Looks.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                foreach (var (look, material) in swap) if (look == shape.Looks[i]) materials[i] = material;
                if (materials[i] == null) materials[i] = Look(shape.Looks[i]);
            }
            var go = Shapes.MeshObj(parent, part, shape.Mesh, materials[0], pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = scale ?? Vector3.one;
            go.GetComponent<MeshRenderer>().sharedMaterials = materials;
            return go;
        }

        /// <summary>A solid piece of furniture: the part named like the model, with a box round it to bump into.</summary>
        public static GameObject Furniture(Transform parent, string model, Vector3 pos, float yaw, Vector3? scale = null,
            params (string look, Material material)[] swap)
        {
            var go = Place(parent, model, model, pos, yaw, scale, swap);
            var size = Size(model, model);
            var box = go.AddComponent<BoxCollider>();
            box.center = size.center;
            box.size = size.size;
            return go;
        }

        static Dictionary<string, Shape> Find(string model)
        {
            if (loaded.TryGetValue(model, out var parts))
            {
                bool whole = true;                                  // a shape goes when the scene it was made in does
                foreach (var s in parts.Values) whole &= s.Mesh != null;
                if (whole) return parts;
            }
            var file = Resources.Load<TextAsset>("Models/" + model);
            if (file == null) return null;
            parts = new Dictionary<string, Shape>();
            using (var r = new BinaryReader(new MemoryStream(file.bytes)))
            {
                if (r.ReadInt32() != 0x314D534F) return null;       // "OSM1"
                for (int n = r.ReadByte(); n > 0; n--)
                {
                    string name = r.ReadString();
                    var at = new Vector3[r.ReadUInt16()];
                    var normals = new Vector3[at.Length];
                    for (int i = 0; i < at.Length; i++)
                    {
                        at[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        normals[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
                    }
                    var mesh = new Mesh { name = model + " " + name, vertices = at, normals = normals };
                    var looks = new string[r.ReadByte()];
                    mesh.subMeshCount = looks.Length;
                    for (int s = 0; s < looks.Length; s++)
                    {
                        looks[s] = r.ReadString();
                        var order = new int[r.ReadInt32()];
                        for (int i = 0; i < order.Length; i++) order[i] = r.ReadUInt16();
                        mesh.SetTriangles(order, s, false);
                    }
                    mesh.RecalculateBounds();
                    parts[name] = new Shape { Mesh = mesh, Looks = looks };
                }
            }
            loaded[model] = parts;
            return parts;
        }

        static Material Look(string look)
        {
            switch (look)
            {
                case "White": return Palette.Get("CarWhite", new Color(0.9f, 0.9f, 0.91f), 0.8f, 0.2f);
                case "TaxiYellow": return Palette.Get("TaxiYellow", new Color(0.95f, 0.72f, 0.1f), 0.8f, 0.2f);
                case "Black": return Palette.Get("BlackPlastic", new Color(0.08f, 0.08f, 0.09f), 0.5f);
                case "Glass": return Palette.Get("CarGlass", new Color(0.08f, 0.1f, 0.13f), 0.95f, 0.4f);
                case "Chrome": case "Hub": return Palette.Get("Chrome", new Color(0.8f, 0.8f, 0.82f), 0.9f, 1f);
                case "Tyre": return Palette.Get("Tyre", new Color(0.05f, 0.05f, 0.05f), 0.2f);
                case "Headlight": return Palette.Emissive("Headlight", new Color(1f, 0.95f, 0.8f), 1.2f);
                case "Taillight": return Palette.Emissive("Taillight", new Color(0.8f, 0.05f, 0.05f), 1.2f);
                case "RedLamp": return Palette.Emissive("RedLamp", new Color(1f, 0.08f, 0.08f), 1.2f);
                case "BlueLamp": return Palette.Emissive("BlueLamp", new Color(0.08f, 0.25f, 1f), 1.4f);

                case "GunBlack": case "GunBlack2": return Palette.Get("GunGrip", new Color(0.06f, 0.06f, 0.06f), 0.25f);
                case "GunDarkMetal": return Palette.Get("Gunmetal", new Color(0.12f, 0.12f, 0.13f), 0.55f, 0.7f);
                case "GunMetal": case "GunGrey": return Palette.Get("GunmetalLight", new Color(0.26f, 0.26f, 0.28f), 0.6f, 0.7f);
                case "GunLightMetal": return Palette.Get("GunSteel", new Color(0.5f, 0.51f, 0.53f), 0.7f, 0.8f);
                case "GunWood": return Palette.Get("GunWood", new Color(0.36f, 0.2f, 0.1f), 0.45f);
                case "GunDarkWood": return Palette.Get("GunWoodDark", new Color(0.24f, 0.13f, 0.07f), 0.45f);
                case "GunGreen": return Palette.Get("GunOlive", new Color(0.27f, 0.31f, 0.17f), 0.3f);
                case "GunGlass": return Palette.Get("TowerGlass", new Color(0.1f, 0.16f, 0.22f), 0.95f, 0.6f);

                case "Bark": return Palette.Get("Bark", new Color(0.32f, 0.22f, 0.14f), 0.15f);
                case "Leaves": return Palette.Get("TreeLeaf", new Color(0.18f, 0.42f, 0.16f), 0.15f);

                case "Wood": return Palette.Get("FurnitureWood", new Color(0.58f, 0.38f, 0.22f), 0.35f);
                case "DarkWood": return Palette.Get("FurnitureDarkWood", new Color(0.32f, 0.19f, 0.11f), 0.35f);
                case "Pages": return Palette.Get("Paper", new Color(0.97f, 0.97f, 0.95f), 0.2f);
                case "Sofa": return Palette.Get("CoverBlue", new Color(0.16f, 0.26f, 0.48f), 0.3f);
                case "Cover2": return Palette.Get("CoverGreen", new Color(0.18f, 0.38f, 0.2f), 0.3f);
                case "Cover3": return Palette.Get("CoverRed", new Color(0.5f, 0.15f, 0.13f), 0.3f);
                default: return Palette.Get("CoverBrown", new Color(0.42f, 0.28f, 0.16f), 0.3f);
            }
        }

        /// <summary>Cuts a part up by where its triangles are, for when it's smashed. The original is switched off.</summary>
        /// <param name="piece">Which piece a place on it (in its own terms) belongs to.</param>
        public static void Split(MeshRenderer whole, System.Func<Vector3, int> piece)
        {
            var mesh = whole.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] at = mesh.vertices, normals = mesh.normals;
            var materials = whole.sharedMaterials;
            var pieces = new SortedDictionary<int, List<int>[]>();
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var order = mesh.GetTriangles(s);
                for (int i = 0; i < order.Length; i += 3)
                {
                    int which = piece((at[order[i]] + at[order[i + 1]] + at[order[i + 2]]) / 3f);
                    if (!pieces.TryGetValue(which, out var subs)) pieces[which] = subs = new List<int>[mesh.subMeshCount];
                    var list = subs[s] ?? (subs[s] = new List<int>());
                    for (int c = 0; c < 3; c++) list.Add(order[i + c]);
                }
            }
            var t = whole.transform;
            foreach (var p in pieces)
            {
                // Only the corners it uses, moved so the middle of the piece is where it turns about
                var map = new Dictionary<int, int>();
                var corners = new List<Vector3>();
                var facing = new List<Vector3>();
                var orders = new List<List<int>>();
                var looks = new List<Material>();
                for (int s = 0; s < p.Value.Length; s++)
                {
                    if (p.Value[s] == null) continue;
                    var order = new List<int>(p.Value[s].Count);
                    foreach (int v in p.Value[s])
                    {
                        if (!map.TryGetValue(v, out int n)) { map[v] = n = corners.Count; corners.Add(at[v]); facing.Add(normals[v]); }
                        order.Add(n);
                    }
                    orders.Add(order);
                    looks.Add(materials[Mathf.Min(s, materials.Length - 1)]);
                }
                var box = new Bounds(corners[0], Vector3.zero);
                foreach (var c in corners) box.Encapsulate(c);
                for (int i = 0; i < corners.Count; i++) corners[i] -= box.center;
                var part = new Mesh { name = mesh.name + " piece" };
                part.SetVertices(corners);
                part.SetNormals(facing);
                part.subMeshCount = orders.Count;
                for (int s = 0; s < orders.Count; s++) part.SetTriangles(orders[s], s);
                var go = Shapes.MeshObj(t.parent, whole.name, part, looks[0], t.localPosition + t.localRotation * Vector3.Scale(t.localScale, box.center), t.localRotation);
                go.transform.localScale = t.localScale;
                go.GetComponent<MeshRenderer>().sharedMaterials = looks.ToArray();
            }
            whole.gameObject.SetActive(false);
        }
    }
}
