using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Resources 底下的圖轉成 Sprite、bgm 用串流
public class ImportRules : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/") || !assetPath.EndsWith(".png")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite;
        t.spriteImportMode = SpriteImportMode.Single;
        t.mipmapEnabled = false;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = true;
    }

    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("/Resources/") || !System.IO.Path.GetFileName(assetPath).StartsWith("bgm")) return;
        var a = (AudioImporter)assetImporter;
        var s = a.defaultSampleSettings;
        s.loadType = AudioClipLoadType.Streaming;
        a.defaultSampleSettings = s;
    }
}

public static class Setup
{
    public const string ScenePath = "Assets/Scenes/Main.unity";

    // 建場景和專案設定（只需跑一次）
    public static void Build()
    {
        PlayerSettings.productName = "Glowfeather Chapter1";
        PlayerSettings.colorSpace = ColorSpace.Gamma; // 介面顏色和 Godot 版一致
        PlayerSettings.runInBackground = true;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic = true;
        cam.transform.position = new Vector3(0, 0, -10);
        new GameObject("Game", typeof(Main));
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("RESULT setup ok");
    }
}
