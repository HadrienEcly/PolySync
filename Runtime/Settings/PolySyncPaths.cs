using System;
using System.IO;
using UnityEngine;

public static class PolySyncPaths
{
    public static string ProjectRoot => PolySyncProjectSettings.ProjectRoot;

    public static string DataRoot
    {
        get
        {
            string rootName = CleanFolderName(PolySyncProjectSettings.Data.dataRootFolderName, "PolySync");

        #if UNITY_EDITOR
                    return Path.Combine(ProjectRoot, rootName);
        #else
                    return Path.Combine(Application.persistentDataPath, rootName);
        #endif
                }
    }

    public static string LogsRoot =>
        Path.Combine(DataRoot, CleanFolderName(PolySyncProjectSettings.Data.logsFolderName, "Logs"));

    public static string ConversationLogs =>
        Path.Combine(LogsRoot, "Conversations");

public static string GeneratedRoot
{
    get
    {
        string folderName = CleanFolderName(PolySyncProjectSettings.Data.generatedFolderName, "Generated");
        #if UNITY_EDITOR
                // Dans l'éditeur Unity, on le force à aller dans Assets/Generated
                return Path.Combine(Application.dataPath, folderName);
        #else
                // En build, on conserve ton comportement d'origine (PersistentDataPath)
                return Path.Combine(DataRoot, folderName);
        #endif
            }
        }

    public static string GeneratedTTS =>
        Path.Combine(GeneratedRoot, CleanFolderName(PolySyncProjectSettings.Data.generatedTTSFolderName, "TTS"));

    public static string CacheRoot
    {
        get
        {
            string cacheFolder = CleanFolderName(PolySyncProjectSettings.Data.cacheFolderName, "Cache");

        #if UNITY_EDITOR
                    if (PolySyncProjectSettings.Data.useLibraryForEditorCache)
                        return Path.Combine(ProjectRoot, "Library", "PolySync", cacheFolder);

                    return Path.Combine(DataRoot, cacheFolder);
        #else
                    return Path.Combine(DataRoot, cacheFolder);
        #endif
                }
    }

    public static string ElevenLabsCache =>
        Path.Combine(CacheRoot, "ElevenLabs");
    public static string AssetsConfigRoot =>
    NormalizeAssetPath(PolySyncProjectSettings.Data.assetsConfigRoot, "Assets/PolySync/Config");
#if UNITY_EDITOR
    public const string PackageName = "com.hadrienecly.polysync";

    /// <summary>
    /// Unity AssetDatabase path to the package root.
    /// Must use forward slashes.
    /// </summary>
    public static string PackageRootAssetPath =>
        $"Packages/{PackageName}";

    public static string PackagePrefabsFolder =>
        $"{PackageRootAssetPath}/Prefabs";

    public static string PolySyncPipelinePrefabAssetPath =>
        $"{PackagePrefabsFolder}/PolySync.prefab";
    /// <summary>
    /// Dossier Resources du projet (pas du package) où les CMUDict bakés sont écrits.
    /// Doit rester dans Assets/ pour être accessible via Resources.Load en build.
    /// </summary>
    public static string BakedDictResourcesFolder => "Assets/Resources";
#endif
public static string ElevenLabsVoicesAssetFolder =>
    NormalizeAssetPath(
        PolySyncProjectSettings.Data.elevenLabsVoicesAssetFolder,
        "Assets/PolySync/Config/ElevenLabs/Voices"
    );
    public static string GetTTSGeneratedFolder(Language language, DateTime timestamp)
    {
        string date = timestamp.ToString("yyyy-MM-dd");
        string time = timestamp.ToString("HH-mm-ss");

        return Path.Combine(
            GeneratedTTS,
            language.ToString(),
            date,
            time
        );
    }

    public static void EnsureDirectory(string directory)
    {
        if (!Directory.Exists(directory))
            Directory.CreateDirectory(directory);
    }

    public static void EnsureParentDirectory(string filePath)
    {
        string directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
            EnsureDirectory(directory);
    }

    public static string SanitizeFileName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "untitled";

        foreach (char c in Path.GetInvalidFileNameChars())
            value = value.Replace(c, '_');

        return value.Trim();
    }

    private static string CleanFolderName(string value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
            return fallback;

        value = value.Trim();

        foreach (char c in Path.GetInvalidPathChars())
            value = value.Replace(c.ToString(), "");

        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }
    private static string NormalizeAssetPath(string value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
            return fallback;

        value = value.Trim().Replace("\\", "/");

        // SI le chemin ne commence pas par "Assets", on le traite comme relatif à Assets/PolySync/
        if (!value.StartsWith("Assets"))
        {
            value = "Assets/PolySync/" + value.TrimStart('/');
        }

        while (value.Contains("//"))
            value = value.Replace("//", "/");

        return value.TrimEnd('/');
    }
}