using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OfficeSupply
{
    /// <summary>
    /// Central place for every material the game uses. Works with the Built-in pipeline
    /// (Standard shader) and URP (Lit shader). In the editor, a factory hook lets the scene
    /// builder save materials as assets so they survive into builds.
    /// </summary>
    public static class Palette
    {
        public struct Spec
        {
            public Color color;
            public float smoothness;
            public float metallic;
            public Color emission;
            public bool transparent;
        }

        /// <summary>Optional override (set by the editor scene builder) that persists materials as assets.</summary>
        public static Func<string, Spec, Material> Factory;

        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static void ClearCache() => Cache.Clear();

        public static Material Get(string name, Color color, float smoothness = 0.2f, float metallic = 0f)
            => Resolve(name, new Spec { color = color, smoothness = smoothness, metallic = metallic, emission = Color.black });

        public static Material Emissive(string name, Color color, float intensity = 1.5f)
            => Resolve(name, new Spec { color = color, smoothness = 0.6f, emission = color * intensity });

        public static Material Transparent(string name, Color color, float smoothness = 0.95f)
            => Resolve(name, new Spec { color = color, smoothness = smoothness, transparent = true, emission = Color.black });

        static Material Resolve(string name, Spec spec)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;
            var mat = Factory != null ? Factory(name, spec) : Create(name, spec);
            Cache[name] = mat;
            return mat;
        }

        static bool UsingURP => GraphicsSettings.currentRenderPipeline != null;

        public static Material Create(string name, Spec spec)
        {
            var mat = new Material(FindShader()) { name = name };
            Apply(mat, spec);
            return mat;
        }

        static Shader FindShader()
        {
            Shader shader = UsingURP ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Diffuse");
            return shader;
        }

        public static void Apply(Material mat, Spec spec)
        {
            if (mat.shader != FindShader()) mat.shader = FindShader();

            mat.color = spec.color;
            // Cars and other things that can move aren't static-batched, so let identical shapes draw instanced
            mat.enableInstancing = true;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", spec.color);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", spec.smoothness);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", spec.smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", spec.metallic);

            if (spec.emission.maxColorComponent > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", spec.emission);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }

            if (spec.transparent) MakeTransparent(mat);
        }

        static void MakeTransparent(Material mat)
        {
            if (UsingURP)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            else
            {
                mat.SetFloat("_Mode", 3f); // Transparent
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_ALPHABLEND_ON");
                mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            mat.SetInt("_SrcBlend", (int)BlendMode.One);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)RenderQueue.Transparent;
        }
    }
}
