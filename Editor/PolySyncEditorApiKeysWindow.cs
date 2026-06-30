#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public class PolySyncEditorApiKeysWindow : EditorWindow
{
    private string serviceName = ApiKeyServiceNames.ElevenLabs;
    private string apiKey = "";
    private string prefix = "POLYSYNC_";

    [MenuItem("Tools/PolySync/API Keys")]
    public static void OpenWindow()
    {
        GetWindow<PolySyncEditorApiKeysWindow>("PolySync API Keys");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("PolySync API Keys", EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "This tool uses environment variables only. No key is stored in Unity scenes, assets, ProjectSettings, or JSON files.",
            MessageType.Info
        );

        EditorGUILayout.Space();

        serviceName = EditorGUILayout.TextField("Service Name", serviceName);
        prefix = EditorGUILayout.TextField("Prefix", prefix);

        string envName = prefix + EnvVarApiKeyProvider.Normalize(serviceName);

        EditorGUILayout.LabelField("Environment Variable");
        EditorGUILayout.SelectableLabel(envName, EditorStyles.textField, GUILayout.Height(18));

        string currentValue = Environment.GetEnvironmentVariable(envName);

        if (string.IsNullOrWhiteSpace(currentValue))
        {
            EditorGUILayout.HelpBox("No value currently found for this Unity process.", MessageType.Warning);
        }
        else
        {
            EditorGUILayout.HelpBox("A value is currently available for this Unity process.", MessageType.Info);
        }

        EditorGUILayout.Space();

        apiKey = EditorGUILayout.PasswordField("New API Key", apiKey);

        using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(apiKey)))
        {
            if (GUILayout.Button("Set For Current Unity Session"))
            {
                Environment.SetEnvironmentVariable(
                    envName,
                    apiKey,
                    EnvironmentVariableTarget.Process
                );

                PolySyncDebug.Log($"[PolySync API Keys] Set process environment variable: {envName}");
            }

            if (GUILayout.Button("Set As User Environment Variable"))
            {
                try
                {
                    Environment.SetEnvironmentVariable(
                        envName,
                        apiKey,
                        EnvironmentVariableTarget.User
                    );

                    Environment.SetEnvironmentVariable(
                        envName,
                        apiKey,
                        EnvironmentVariableTarget.Process
                    );

                    PolySyncDebug.Log($"[PolySync API Keys] Set user environment variable: {envName}");
                }
                catch (Exception e)
                {
                    PolySyncDebug.LogError($"[PolySync API Keys] Failed to set user environment variable: {e.Message}");
                }
            }
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("Refresh"))
        {
            Repaint();
        }

        EditorGUILayout.HelpBox(
            "User environment variables can require restarting Unity or the terminal/build process depending on the OS.",
            MessageType.None
        );
    }
}
#endif