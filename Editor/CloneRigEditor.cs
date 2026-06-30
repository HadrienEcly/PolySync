using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CloneRig))]
public class CloneRigEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Auto Collect", EditorStyles.boldLabel);

        CloneRig cloneRig = (CloneRig)target;

        if (GUILayout.Button("Collect Child Meshes", GUILayout.Height(26)))
        {
            Undo.RecordObject(cloneRig, "Collect Child Meshes");
            cloneRig.CollectChildMeshes();
            EditorUtility.SetDirty(cloneRig);
        }

        if (GUILayout.Button("Collect Child Transforms", GUILayout.Height(26)))
        {
            Undo.RecordObject(cloneRig, "Collect Child Transforms");
            cloneRig.CollectChildTransforms();
            EditorUtility.SetDirty(cloneRig);
        }

        if (GUILayout.Button("Collect All Children", GUILayout.Height(30)))
        {
            Undo.RecordObject(cloneRig, "Collect All Children");
            cloneRig.CollectAllChildren();
            EditorUtility.SetDirty(cloneRig);
        }

        EditorGUILayout.Space();

        EditorGUILayout.HelpBox(
            "Collect Child Meshes fills the mesh list with SkinnedMeshRenderers found under this CloneRig. " +
            "If 'Only Meshes With BlendShapes' is enabled, meshes without blendshapes are ignored.\n\n" +
            "Collect Child Transforms fills the driven transform list with all child transforms. " +
            "This is useful for jaw, tongue, lips, and rig controls.",
            MessageType.Info
        );
    }
}