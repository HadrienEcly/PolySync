#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class PolySyncSettingsEditor
{
    [SettingsProvider]
    public static SettingsProvider CreatePolySyncSettingsProvider()
    {
        SettingsProvider provider = new SettingsProvider("Project/PolySync", SettingsScope.Project)
        {
            label = "PolySync",

            guiHandler = searchContext =>
            {
                PolySyncProjectSettingsData data = PolySyncProjectSettings.Data;

                EditorGUILayout.LabelField("PolySync Settings", EditorStyles.boldLabel);
                EditorGUILayout.Space();

                EditorGUILayout.HelpBox(
                    "These settings are project-level and non-sensitive. API keys should not be stored here.",
                    MessageType.Info
                );

                EditorGUILayout.Space();

                EditorGUI.BeginChangeCheck();

                EditorGUILayout.LabelField("Debug", EditorStyles.boldLabel);

                data.debugConsoleLog = EditorGUILayout.Toggle(
                    "Debug Console Log",
                    data.debugConsoleLog
                );

                EditorGUILayout.LabelField("Project Data Paths", EditorStyles.boldLabel);

                data.dataRootFolderName = EditorGUILayout.TextField(
                    "Data Root Folder",
                    data.dataRootFolderName
                );

                data.logsFolderName = EditorGUILayout.TextField(
                    "Logs Folder",
                    data.logsFolderName
                );



                data.cacheFolderName = EditorGUILayout.TextField(
                    "Cache Folder",
                    data.cacheFolderName
                );

                data.useLibraryForEditorCache = EditorGUILayout.Toggle(
                    "Use Library For Editor Cache",
                    data.useLibraryForEditorCache
                );

                EditorGUILayout.Space();

                EditorGUILayout.LabelField("Unity Asset Config Paths", EditorStyles.boldLabel);

                data.assetsConfigRoot = EditorGUILayout.TextField(
                    "Assets Config Root",
                    data.assetsConfigRoot
                );
                    data.generatedFolderName = EditorGUILayout.TextField(
                    "Generated Folder",
                    data.generatedFolderName
                );

                data.generatedTTSFolderName = EditorGUILayout.TextField(
                    "Generated TTS Folder",
                    data.generatedTTSFolderName
                );

                data.elevenLabsVoicesAssetFolder = EditorGUILayout.TextField(
                    "ElevenLabs Voices Folder",
                    data.elevenLabsVoicesAssetFolder
                );

                if (EditorGUI.EndChangeCheck())
                {
                    PolySyncProjectSettings.Save(data);
                }

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Resolved Paths", EditorStyles.boldLabel);

                DrawPath("Settings File", PolySyncProjectSettings.SettingsFilePath);
                DrawPath("Data Root", PolySyncPaths.DataRoot);
                DrawPath("Conversation Logs", PolySyncPaths.ConversationLogs);
                DrawPath("Generated TTS", Path.GetFullPath(PolySyncPaths.GeneratedTTS));
                DrawPath("Cache Root", PolySyncPaths.CacheRoot);
                DrawPath("ElevenLabs Cache", PolySyncPaths.ElevenLabsCache);
                DrawPath("Config Root", Path.GetFullPath(Path.Combine(PolySyncPaths.ProjectRoot, PolySyncPaths.AssetsConfigRoot)));
                DrawPath("Voice Assets", Path.GetFullPath(Path.Combine(PolySyncPaths.ProjectRoot, PolySyncPaths.ElevenLabsVoicesAssetFolder)));

                EditorGUILayout.Space();

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Create Folders"))
                    {
                        CreateFolders(data);
                    }

                    if (GUILayout.Button("Open Data Root"))
                    {
                        OpenFolder(PolySyncPaths.DataRoot);
                    }

                    if (GUILayout.Button("Reset Defaults"))
                    {
                        if (EditorUtility.DisplayDialog(
                            "Reset PolySync Settings",
                            "Reset PolySync project settings to default values?",
                            "Reset",
                            "Cancel"))
                        {
                            PolySyncProjectSettings.ResetToDefault();
                        }
                    }
                }

                EditorGUILayout.Space();
            },

            keywords = new[]
            {
                "PolySync",
                "LipSync",
                "ElevenLabs",
                "TTS",
                "Generated",
                "Cache",
                "Logs"
            }
        };

        return provider;
    }

    private static void DrawPath(string label, string path)
    {
        EditorGUILayout.BeginHorizontal();

        EditorGUILayout.LabelField(label, GUILayout.Width(150));
        EditorGUILayout.SelectableLabel(path, EditorStyles.textField, GUILayout.Height(18));

        if (GUILayout.Button("Open", GUILayout.Width(50)))
        {
            OpenFolder(path);
        }

        EditorGUILayout.EndHorizontal();
    }

    private static void CreateFolders(PolySyncProjectSettingsData data)
    {
        PolySyncPaths.EnsureDirectory(PolySyncPaths.ConversationLogs);
        PolySyncPaths.EnsureDirectory(PolySyncPaths.GeneratedTTS);
        PolySyncPaths.EnsureDirectory(PolySyncPaths.ElevenLabsCache);

        // Utilise les chemins résolus et normalisés ici !
        EnsureAssetFolder(PolySyncPaths.AssetsConfigRoot);
        EnsureAssetFolder(PolySyncPaths.ElevenLabsVoicesAssetFolder);

        AssetDatabase.Refresh();
        PolySyncDebug.Log("[PolySyncSettings] Folders created.");
    }

    private static void OpenFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }

        EditorUtility.RevealInFinder(path);
    }

    private static void EnsureAssetFolder(string assetFolderPath)
    {
    if (string.IsNullOrWhiteSpace(assetFolderPath))
        return;

    assetFolderPath = assetFolderPath.Replace("\\", "/");

    // Applique la même tolérance ici
    if (!assetFolderPath.StartsWith("Assets"))
    {
        assetFolderPath = "Assets/PolySync/" + assetFolderPath.TrimStart('/');
    }

    string[] parts = assetFolderPath.Split('/');
    string current = "Assets";

        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];

            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }

            current = next;
        }
    }
}
#endif