
#if UNITY_EDITOR
using UnityEditor;

public class PolySyncMenuSettings
{
    [MenuItem("Tools/PolySync/Properties", priority = 0)]
    public static void OpenPolySyncProperties()
    {
        SettingsService.OpenProjectSettings("Project/PolySync");
    }

}
#endif