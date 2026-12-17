using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Filiz.EditorTools
{
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Filiz/Kurulumu Calistir")]
        public static void Run()
        {
            Debug.Log("[Filiz] ProjectSetup.Run basladi");
            EnsureScene();
            ApplyPlayerSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Filiz] ProjectSetup.Run tamamlandi");
        }

        static void EnsureScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Bootstrap");
            go.AddComponent<Filiz.GameBootstrap>();
            bool ok = EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Filiz] Sahne kaydedildi: " + ok);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Filiz";
            PlayerSettings.productName = "Filiz";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Gamma;

            var objs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (objs != null && objs.Length > 0)
            {
                var so = new SerializedObject(objs[0]);
                var p = so.FindProperty("activeInputHandler");
                if (p != null && p.intValue != 0)
                {
                    p.intValue = 0;
                    so.ApplyModifiedProperties();
                    Debug.Log("[Filiz] activeInputHandler = 0 (eski Input Manager)");
                }
            }
        }

        [MenuItem("Filiz/Build Windows")]
        public static void BuildWindows()
        {
            EnsureScene();
            ApplyPlayerSettings();
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Build");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Build/Filiz.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Filiz] Build sonucu: " + report.summary.result + " hata: " + report.summary.totalErrors + " boyut: " + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
