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
        const string VersionFile = "Assets/Generated/SceneVersion.txt";

        /// <summary>Bump when the generated content changes; the scene is rebuilt on next editor load.</summary>
        const string ContentVersion = "19";

        /// <summary>Also rebuilt when the ready-made player model is added or taken away.</summary>
        static string SceneVersion => ContentVersion + (File.Exists(CharacterImport.Folder + "Suit.fbx") ? " with Suit" : "");

        static bool SceneIsCurrent =>
            File.Exists(ScenePath) && File.Exists(VersionFile) && File.ReadAllText(VersionFile).Trim() == SceneVersion;

        static OfficeSceneSetup()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += RebuildIfOld;
            EditorApplication.playModeStateChanged += change => { if (change == PlayModeStateChange.EnteredEditMode) RebuildIfOld(); };
        }

        /// <summary>Once for each version while the editor is open. The scene can't be replaced while playing, so that waits for Stop.</summary>
        static void RebuildIfOld()
        {
            string done = "OfficeSupply.Rebuilt.v" + SceneVersion;
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneIsCurrent || SessionState.GetBool(done, false)) return;
            SessionState.SetBool(done, true);
            Debug.Log("[Office Supply] Generated content changed: rebuilding the office scene...");
            BuildScene();
        }

        [MenuItem("Office Supply/Rebuild Office Scene")]
        public static void BuildScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Office Supply] Stop the game first, then rebuild the scene.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!ModelShapes.Has("Saloon")) Debug.LogWarning("[Office Supply] The models in Assets/Resources/Models are missing, so plain shapes are used instead.");

            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Palette.ClearCache();
            Palette.Factory = SaveMaterial;
            try
            {
                OfficeWorld.BuildAll();
                MarkStatic();
            }
            finally
            {
                Palette.Factory = null;
                Palette.ClearCache();
            }
            AssetDatabase.SaveAssets();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            File.WriteAllText(VersionFile, SceneVersion);
            AssetDatabase.ImportAsset(VersionFile);
            ExportTownMap();
            Debug.Log("[Office Supply] Office scene saved to " + ScenePath + ". Press Play!");
        }

        /// <summary>Writes the 2D town map (Docs/TownMap.svg, next to the Assets folder) from the town layout.</summary>
        [MenuItem("Office Supply/Export Town Map")]
        public static void ExportTownMap()
        {
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), TownMapSvg.DefaultPath);
            TownMapSvg.Write(path);
            Debug.Log("[Office Supply] Town map written to " + path);
        }

        [MenuItem("Office Supply/Open Office Scene")]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { BuildScene(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        static void MarkStatic()
        {
            if (OfficeWorld.WorldRoot == null) return;
            // Everything except things that can move (knockable props and cars have a rigidbody)
            foreach (var tr in OfficeWorld.WorldRoot.GetComponentsInChildren<Transform>(true))
                if (tr.GetComponentInParent<Rigidbody>(true) == null)
                    GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.BatchingStatic);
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
            try { OfficeWorld.BuildAll();
                MarkStatic(); }
            finally { Palette.Factory = null; Palette.ClearCache(); }
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            File.WriteAllText(VersionFile, SceneVersion);
        }
    }
}
