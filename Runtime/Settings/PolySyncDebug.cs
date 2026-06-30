using UnityEngine;

/// <summary>
/// Centralized debug logger for PolySync.
/// 
/// Use this instead of PolySyncDebugLog for optional debug messages.
/// Controlled by Project Settings > PolySync >PolySyncDebug Console Log.
/// </summary>
public static class PolySyncDebug
{
    public static bool Enabled
    {
        get
        {
            return PolySyncProjectSettings.Data != null &&
                   PolySyncProjectSettings.Data.debugConsoleLog;
        }
    }

    public static void Log(string message)
    {
        if (!Enabled)
            return;

       Debug.Log($"[PolySync] {message}");
    }

    public static void LogWarning(string message)
    {
        if (!Enabled)
            return;

       Debug.LogWarning($"[PolySync] {message}");
    }

    public static void LogError(string message)
    {
        // Errors should usually remain visible, even if debug logging is disabled.
       Debug.LogError($"[PolySync] {message}");
    }
}