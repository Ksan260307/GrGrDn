#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// プロジェクトを ひらいた とき、あそべる じょうたい まで じどうで ととのえる。
/// シーンの てづくり はいせん は ひつようない —— ゲームは すべて コードから たちあがる。
/// </summary>
[InitializeOnLoad]
public static class GgdProjectSetup
{
    const string SceneDir = "Assets/Scenes";
    const string ScenePath = SceneDir + "/Main.unity";

    static GgdProjectSetup()
    {
        EditorApplication.delayCall += Setup;
    }

    [MenuItem("がらがらどん/シーンを つくりなおす")]
    public static void Rebuild()
    {
        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        Setup();
    }

    [MenuItem("がらがらどん/Windows ビルド")]
    public static void BuildWindows()
    {
        Setup();
        var opt = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Build/GaraGaraDon.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(opt);
        Debug.Log("ビルド けっか: " + report.summary.result + " / " + report.summary.totalSize + " bytes");
    }

    static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;

        if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets", "Scenes");

        bool created = false;
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("GaraGaraDon");
            go.AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            created = true;
        }

        // ビルドせってい に のせる。
        bool listed = false;
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path == ScenePath) { listed = true; break; }
        if (!listed)
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.companyName = "GrGrDn";
        PlayerSettings.productName = "がらがらどん";
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;

        // まだ なにも ひらいていない なら、Main を ひらく。
        var active = SceneManager.GetActiveScene();
        if (created || string.IsNullOrEmpty(active.path))
        {
            if (!active.isDirty) EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
#endif
