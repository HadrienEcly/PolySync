using System;
using System.IO;
using UnityEngine;

[Serializable]
public class PolySyncProjectSettingsData
{
    [Header("Project Data")]
    public string dataRootFolderName = "PolySync";

    [Header("Subfolders")]
    public string logsFolderName = "Logs";
    public string generatedFolderName = "PolySync/Generated";
    public string cacheFolderName = "Cache";

    [Header("Generated")]
    public string generatedTTSFolderName = "TTS";

    [Header("Editor Cache")]
    public bool useLibraryForEditorCache = true;

    [Header("Unity Asset Config")]
    public string assetsConfigRoot = "Assets/PolySync/Config";
    public string elevenLabsVoicesAssetFolder = "Assets/PolySync/Config/ElevenLabs/Voices";

    [Header("Debug")]
    [Tooltip("If enabled, PolySync debug messages are printed in the Unity Console.")]
    public bool debugConsoleLog = true;
}

public static class PolySyncProjectSettings
{
    private static PolySyncProjectSettingsData cached;

    public static PolySyncProjectSettingsData Data
    {
        get
        {
            if (cached == null)
                cached = Load();

            return cached;
        }
    }

    public static string ProjectRoot
    {
        get
        {
        #if UNITY_EDITOR
                    return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        #else
                    return Application.persistentDataPath;
        #endif
                }
    }

    public static string SettingsFilePath
    {
        get
        {
        #if UNITY_EDITOR
                    return Path.Combine(ProjectRoot, "ProjectSettings", "PolySyncSettings.json");
        #else
                    return Path.Combine(Application.persistentDataPath, "PolySyncSettings.json");
        #endif
                }
    }

    public static PolySyncProjectSettingsData Load()
    {
        string path = SettingsFilePath;

        if (!File.Exists(path))
            return new PolySyncProjectSettingsData();

        try
        {
            string json = File.ReadAllText(path);
            PolySyncProjectSettingsData data = JsonUtility.FromJson<PolySyncProjectSettingsData>(json);

            return data ?? new PolySyncProjectSettingsData();
        }
        catch (Exception e)
        {
            PolySyncDebug.LogWarning($"[PolySyncProjectSettings] Could not load settings: {e.Message}");
            return new PolySyncProjectSettingsData();
        }
    }

    public static void Save()
    {
        Save(Data);
    }

    public static void Save(PolySyncProjectSettingsData data)
    {
        if (data == null)
            data = new PolySyncProjectSettingsData();

        cached = data;

        string path = SettingsFilePath;
        string directory = Path.GetDirectoryName(path);

        if (!Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(path, json);

        #if UNITY_EDITOR
                UnityEditor.AssetDatabase.Refresh();
        #endif
    }

    public static void Reload()
    {
        cached = Load();
    }

    public static void ResetToDefault()
    {
        cached = new PolySyncProjectSettingsData();
        Save(cached);
    }
}