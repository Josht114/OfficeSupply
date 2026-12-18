using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// Gives a sign's text a material that is hidden by whatever stands in front of it (the built-in font material is
    /// drawn over everything). All signs share one material, made on demand, so nothing needs saving with the scene.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(TextMesh))]
    public class WorldText : MonoBehaviour
    {
        static Material shared;
        static Font sharedFont;

        void OnEnable()
        {
            var mat = MaterialFor(GetComponent<TextMesh>().font);
            if (mat != null) GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static Material MaterialFor(Font font)
        {
            if (font == null) return null;
            if (shared == null)
            {
                var shader = Resources.Load<Shader>("WorldText");
                if (shader == null) return font.material;
                shared = new Material(shader) { name = "WorldText", hideFlags = HideFlags.HideAndDontSave };
                Font.textureRebuilt -= OnFontRebuilt;
                Font.textureRebuilt += OnFontRebuilt;       // the font's texture is remade as new letters are needed
            }
            sharedFont = font;
            shared.mainTexture = font.material.mainTexture;
            return shared;
        }

        static void OnFontRebuilt(Font font)
        {
            if (shared != null && font == sharedFont) shared.mainTexture = font.material.mainTexture;
        }
    }
}
