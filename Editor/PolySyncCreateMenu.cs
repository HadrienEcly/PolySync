using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PolySyncCreateMenu
{

    private const string MenuRoot = "Tools/PolySync/";

    [MenuItem(MenuRoot + "Add Polysync To Scene", priority = 0)]
    public static void AddPipelineToScene()
    {
        string prefabPath = PolySyncPaths.PolySyncPipelinePrefabAssetPath;
        GameObject existing = GameObject.Find("PolySync Pipeline");

        if (existing != null)
        {
            Selection.activeGameObject = existing;
            EditorGUIUtility.PingObject(existing);

            PolySyncDebug.Log("PolySync Pipeline already exists in the scene.");
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        if (prefab == null)
        {
            PolySyncDebug.LogError(
                "Could not find PolySyncPipeline prefab at path:\n" +
                prefabPath +
                "\nMake sure the prefab exists in the package Prefabs folder."
            );
            return;
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);

        if (instance == null)
        {
            PolySyncDebug.LogError("Failed to instantiate PolySync Pipeline prefab.");
            return;
        }

        instance.name = "PolySync Pipeline";

        Undo.RegisterCreatedObjectUndo(instance, "Add PolySync Pipeline");

        Scene activeScene = SceneManager.GetActiveScene();
        SceneManager.MoveGameObjectToScene(instance, activeScene);

        Selection.activeGameObject = instance;
        EditorGUIUtility.PingObject(instance);

        EditorSceneManagerWrapper.MarkSceneDirty(activeScene);

        PolySyncDebug.Log("PolySync Pipeline added to the scene.");
    }
}

/// <summary>
/// Small wrapper to avoid polluting the menu logic.
/// </summary>
internal static class EditorSceneManagerWrapper
{
    public static void MarkSceneDirty(Scene scene)
    {
        if (scene.IsValid())
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}