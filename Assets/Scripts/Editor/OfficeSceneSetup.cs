using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OfficeSupply.EditorTools
{
    /// <summary>
    /// Generates Assets/Scenes/Office.unity (with materials saved under Assets/Generated/Materials).
    /// Runs automatically the first time the project is opened; rerun any time from the
    /// "Office Supply" menu.
    /// </summary>
    [InitializeOnLoad]
    public static class OfficeSceneSetup
    {
        const string ScenePath = "Assets/Scenes/Office.unity";
        const string MaterialFolder = "Assets/Generated/Materials";

        static OfficeSceneSetup()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (File.Exists(ScenePath) || SessionState.GetBool("OfficeSupply.AutoBuilt", false)) return;
                SessionState.SetBool("OfficeSupply.AutoBuilt", true);
                Debug.Log("[Office Supply] First open: generating the office scene...");
                BuildScene();
            };
        }

        [MenuItem("Office Supply/Rebuild Office Scene")]
        public static void BuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Palette.ClearCache();
            Palette.Factory = SaveMaterial;
            try
            {
                OfficeWorld.BuildAll();
            }
            finally
            {
                Palette.Factory = null;
                Palette.ClearCache();
            }
            AssetDatabase.SaveAssets();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[Office Supply] Office scene saved to " + ScenePath + ". Press Play!");
        }

        [MenuItem("Office Supply/Open Office Scene")]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { BuildScene(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        static Material SaveMaterial(string name, Palette.Spec spec)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = Palette.Create(name, spec);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                Palette.Apply(mat, spec);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        // Entry point for command-line builds:  Unity -batchmode -executeMethod OfficeSupply.EditorTools.OfficeSceneSetup.BuildFromCommandLine -quit
        public static void BuildFromCommandLine()
        {
            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Palette.ClearCache();
            Palette.Factory = SaveMaterial;
            try { OfficeWorld.BuildAll(); }
            finally { Palette.Factory = null; Palette.ClearCache(); }
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
