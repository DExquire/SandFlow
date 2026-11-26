using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SandFlow.EditorTools
{
    /// <summary>Creates Assets/Scenes/Main.unity with a Bootstrap object on first import.</summary>
    [InitializeOnLoad]
    public static class SandFlowSceneSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        static SandFlowSceneSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ScenePath)) return;
            BuildScene();
        }

        [MenuItem("SandFlow/Rebuild Main Scene")]
        public static void BuildScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject boot = new GameObject("Bootstrap");
            boot.AddComponent<SandFlow.Core.Bootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("SandFlow: Main scene created at " + ScenePath + ". Press Play!");
        }
    }
}
