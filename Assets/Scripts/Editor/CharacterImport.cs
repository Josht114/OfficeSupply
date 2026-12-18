using UnityEditor;
using UnityEngine;

namespace OfficeSupply.EditorTools
{
    /// <summary>Imports anything put in Resources/Characters as a person, so <see cref="ReadyMadeBody"/> can find its joints.</summary>
    public class CharacterImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Resources/Characters/";

        public override uint GetVersion() => 2;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.isReadable = true;                 // measured when someone puts it on, which a built game can't do otherwise
            importer.importAnimation = false;           // the game poses them itself
            importer.importCameras = importer.importLights = false;
        }

        void OnPostprocessMaterial(Material material)
        {
            if (assetPath.StartsWith(Folder) && material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.15f);
        }
    }
}
