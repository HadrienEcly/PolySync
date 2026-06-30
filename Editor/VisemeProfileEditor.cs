using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(VisemeProfile))]
public class VisemeProfileEditor : Editor
{
    private const float RecordThreshold = 0.01f;
    private static readonly VisemeId[] RequiredVisemes =
{
    VisemeId.SIL,

    VisemeId.A_OPEN,
    VisemeId.E_WIDE,
    VisemeId.I_CLOSE,
    VisemeId.O_ROUND,
    VisemeId.U_ROUND,
    VisemeId.U_UNROUNDED,

    VisemeId.MBP,
    VisemeId.FV,
    VisemeId.TH,
    VisemeId.TDN,
    VisemeId.KG,
    VisemeId.SZ,
    VisemeId.SH_CH,
    VisemeId.L_R,
    VisemeId.W,
    VisemeId.Y,

    VisemeId.NASAL
};
    private bool showAdvancedPhoneOverrides = false;

    // Référence de scène stockée UNIQUEMENT dans l'éditeur (évite le bug du ScriptableObject)
    private CloneRig sceneCloneRig;
    
    // Cache pour mémoriser les positions de repos des bones lors de la session d'édition
    private Dictionary<Transform, (Vector3 pos, Quaternion rot)> baselineCache = new Dictionary<Transform, (Vector3, Quaternion)>();

    [SerializeField] private Vector2 posesScrollPos;
    [SerializeField] private Vector2 assignmentsScrollPos;

    private VisemeProfile profile;
    private string[] poseNamesCache = Array.Empty<string>();

private void OnEnable()
{
    profile = (VisemeProfile)target;

    profile.poses ??= new List<VisemePose>();
    profile.visemeAssignments ??= new List<VisemeAssignment>();
    profile.phoneOverrides ??= new List<PhoneVisemeOverride>();
    profile.assignments ??= new List<PhonemeAssignment>();

    bool migrated = profile.MigrateLegacyAssignmentsIfNeeded();
    if (migrated)
    {
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        PolySyncDebug.Log("VisemeProfileEditor: Migrated legacy ARPABET assignments to universal viseme assignments.");
    }

    CachePoseNames();
}
public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField("Viseme Profile Editor (Multi-Mesh & Joint Rig)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Define facial poses containing both Blendshapes and Joint/Bone offsets.", MessageType.Info);

        // Section de capture corrigée
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Recording & Preview Source", EditorStyles.boldLabel);
        sceneCloneRig = (CloneRig)EditorGUILayout.ObjectField("Scene Clone Rig", sceneCloneRig, typeof(CloneRig), true);
        
        if (sceneCloneRig == null)
        {
            EditorGUILayout.HelpBox("Assign an 'AvatarRig' from your active SCENE to record or preview poses.", MessageType.Warning);
        }
        else
        {
            bool baselineSet = baselineCache.Count > 0;

            // Le bouton devient vert quand la baseline est enregistrée, rouge sinon.
            GUI.backgroundColor = baselineSet ? new Color(0.4f, 0.85f, 0.4f) : new Color(0.9f, 0.35f, 0.35f);
            string baselineLabel = baselineSet
                ? $"Baseline SET ({baselineCache.Count} joints) — Click to Re-record"
                : "SET BASELINE FIRST (required before recording poses)";

            if (GUILayout.Button(baselineLabel)){
                RecordBaseline();
            }
            GUI.backgroundColor = Color.white;

            if (!baselineSet)
            {
                EditorGUILayout.HelpBox("No baseline recorded. Recording or previewing poses without a baseline will produce incorrect offsets.", MessageType.Error);
            }

            // ─────────────────────────────────────────────────────────────────
            // CHANGEMENT : AJOUT DU BOUTON "RESET SCENE RIG"
            // ─────────────────────────────────────────────────────────────────
            EditorGUILayout.Space(2);
            
            // Changement de couleur pour un rouge/orange soft
            GUI.backgroundColor = new Color(0.85f, 0.4f, 0.35f);
            
            if (GUILayout.Button("Reset Scene Rig (Return to 0)", GUILayout.Height(32)))
            {
                // Permet de faire Ctrl+Z dans Unity en cas d'erreur
                Undo.RecordObjects(sceneCloneRig.GetComponentsInChildren<Transform>(), "Reset Scene Rig from Profile");

                // 1. Remise à zéro de TOUTES les Blendshapes du modèle de scène
                foreach (var mesh in sceneCloneRig.meshes)
                {
                    if (mesh == null || mesh.sharedMesh == null) continue;
                    int blendShapeCount = mesh.sharedMesh.blendShapeCount;
                    for (int i = 0; i < blendShapeCount; i++)
                    {
                        mesh.SetBlendShapeWeight(i, 0f);
                    }
                }

                // 2. Remise à zéro des os (Transforms)
                // Option A : Priorité au cache de la session de l'éditeur s'il est valide
                if (baselineCache != null && baselineCache.Count > 0)
                {
                    foreach (var kvp in baselineCache)
                    {
                        if (kvp.Key == null) continue;
                        kvp.Key.localPosition = kvp.Value.pos;
                        kvp.Key.localRotation = kvp.Value.rot;
                    }
                    PolySyncDebug.Log(" Rig reset to 0 using Editor Baseline Cache.");
                }
                // Option B : Si le cache de l'éditeur est vide, secours sur le VisemeMapper de la scène
                else
                {
                    var mapper = sceneCloneRig.GetComponent<VisemeMapper>();
                    if (mapper != null)
                    {
                        mapper.ResetAllTransforms();
                        PolySyncDebug.Log(" Rig reset to 0 using Scene VisemeMapper Baseline.");
                    }
                    else
                    {
                        PolySyncDebug.LogWarning(" Impossible de reset les os : Aucun cache d'éditeur ni de VisemeMapper trouvé sur l'avatar.");
                    }
                }

                // Force la fenêtre de scène à se rafraîchir visuellement instantanément
                SceneView.RepaintAll();
            }

            // Restauration de la couleur par défaut pour la suite de l'inspecteur
            GUI.backgroundColor = Color.white;
            // ─────────────────────────────────────────────────────────────────
        }

        EditorGUILayout.Space();
        DrawPosesPanel();

        EditorGUILayout.Space();
        DrawAssignmentsPanel();

        EditorGUILayout.Space();
        DrawAdvancedPhoneOverridesPanel();

        serializedObject.ApplyModifiedProperties();
    }
        private void RecordBaseline()
    {
        if (sceneCloneRig == null) return;
        baselineCache.Clear();
        foreach (var t in sceneCloneRig.drivenTransforms)
        {
            if (t != null) baselineCache[t] = (t.localPosition, t.localRotation);
        }
        PolySyncDebug.Log("Baseline recorded for " + baselineCache.Count + " joints. Adjust bones now to record a pose!");
    }

    private void DrawPosesPanel()
    {
        EditorGUILayout.LabelField("1. Define Poses", EditorStyles.boldLabel);
        if (GUILayout.Button("Create Default Universal Viseme Pose Names", GUILayout.Height(26)))
        {
            CreateDefaultVisemePoseNames();
        }
        posesScrollPos = EditorGUILayout.BeginScrollView(posesScrollPos, GUILayout.MinHeight(250), GUILayout.MaxHeight(500));
        EditorGUILayout.BeginVertical("box");

        if (profile.poses.Count == 0)
        {
            EditorGUILayout.LabelField("No poses defined. Click '+ New Pose' to start.", EditorStyles.centeredGreyMiniLabel);
        }

        for (int i = 0; i < profile.poses.Count; i++)
        {
            DrawPoseEntry(profile.poses[i], i);
        }

        if (GUILayout.Button("+ New Pose", GUILayout.Height(25)))
        {
            Undo.RecordObject(profile, "Add New Pose");
            profile.poses.Add(new VisemePose { poseName = $"New Pose {profile.poses.Count + 1}" });
            EditorUtility.SetDirty(profile);
            CachePoseNames();
        }

        EditorGUILayout.EndVertical();
        EditorGUILayout.EndScrollView();
    }

    private void DrawPoseEntry(VisemePose pose, int index)
    {
        EditorGUILayout.BeginVertical("box");
        
        // Header de la pose
        EditorGUILayout.BeginHorizontal();
        EditorGUI.BeginChangeCheck();
        string newPoseName = EditorGUILayout.TextField(pose.poseName, EditorStyles.boldLabel);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(profile, "Rename Pose");
            pose.poseName = newPoseName;
            EditorUtility.SetDirty(profile);
            CachePoseNames();
        }

        if (GUILayout.Button("X", GUILayout.Width(24)))
        {
            if (EditorUtility.DisplayDialog("Delete Pose?", $"Delete '{pose.poseName}'?", "Delete", "Cancel"))
            {
                Undo.RecordObject(profile, "Delete Pose");
                profile.poses.RemoveAt(index);
                EditorUtility.SetDirty(profile);
                CachePoseNames();
                GUIUtility.ExitGUI();
            }
        }
        EditorGUILayout.EndHorizontal();

        // LISTE DES BLENDSHAPES (Affichage condensé)
        if (pose.shapes.Count > 0)
        {
            EditorGUILayout.LabelField($"Blendshapes ({pose.shapes.Count})", EditorStyles.miniBoldLabel);
            foreach (var shape in pose.shapes)
            {
                EditorGUILayout.LabelField($"  [{shape.targetMeshName}] {shape.shapeName} : {shape.weight:F2}", EditorStyles.miniLabel);
            }
        }

        // LISTE DES TRANSFORMS (C'était ça qui manquait !)
        if (pose.transforms.Count > 0)
        {
            EditorGUILayout.LabelField($"Joint Transforms ({pose.transforms.Count})", EditorStyles.miniBoldLabel);
            foreach (var t in pose.transforms)
            {
                EditorGUILayout.LabelField($"  [{t.transformName}] Pos Offset: {t.positionOffset}, Rot Offset: {t.rotationOffset}", EditorStyles.miniLabel);
            }
        }

        if (pose.shapes.Count == 0 && pose.transforms.Count == 0)
        {
            EditorGUILayout.HelpBox("Empty Pose. Use 'Record Current Pose' below.", MessageType.None);
        }

        // Actions de Pose
        EditorGUILayout.BeginHorizontal();

        bool rigReady   = sceneCloneRig != null;
        bool baseReady  = baselineCache.Count > 0;
        bool canRecord  = rigReady && baseReady;

        // Record is blocked without a baseline — results would be meaningless.
        using (new EditorGUI.DisabledScope(!canRecord))
        {
            if (GUILayout.Button("Record Current Pose"))
                RecordPoseFromRig(pose);
        }

        // Preview is also blocked — applying transforms without baseline restores nothing.
        using (new EditorGUI.DisabledScope(!canRecord))
        {
            if (GUILayout.Button("Preview"))
                ApplyPoseToRig(pose);
        }

        if (rigReady && !baseReady)
        {
            // Inline warning so the user knows exactly why the buttons are greyed out.
            GUILayout.Label("⚠ Set baseline first", EditorStyles.miniLabel);
        }

        if (GUILayout.Button("Clear Data"))
        {
            Undo.RecordObject(profile, "Clear Pose");
            pose.shapes.Clear();
            pose.transforms.Clear();
            EditorUtility.SetDirty(profile);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(5);
    }
private void DrawAdvancedPhoneOverridesPanel()
{
    showAdvancedPhoneOverrides = EditorGUILayout.Foldout(
        showAdvancedPhoneOverrides,
        "Advanced Phone Overrides",
        true
    );

    if (!showAdvancedPhoneOverrides)
        return;

    EditorGUILayout.HelpBox(
        "Optional. Use this only for exceptional cases. The normal phoneCode -> VisemeId mapping is centralized in PhoneToVisemeNormalizer.",
        MessageType.Warning
    );

    Undo.RecordObject(profile, "Edit Phone Overrides");

    profile.usePhoneOverrides = EditorGUILayout.Toggle(
        "Enable Overrides",
        profile.usePhoneOverrides
    );

    profile.phoneOverrides ??= new List<PhoneVisemeOverride>();

    using (new EditorGUI.DisabledScope(!profile.usePhoneOverrides))
    {
        for (int i = 0; i < profile.phoneOverrides.Count; i++)
        {
            var entry = profile.phoneOverrides[i];
            if (entry == null)
                continue;

            EditorGUILayout.BeginHorizontal("box");

            entry.active = EditorGUILayout.Toggle(entry.active, GUILayout.Width(20));
            entry.phoneCode = EditorGUILayout.TextField(entry.phoneCode, GUILayout.Width(100));
            entry.overrideViseme = (VisemeId)EditorGUILayout.EnumPopup(entry.overrideViseme);

            if (GUILayout.Button("X", GUILayout.Width(24)))
            {
                profile.phoneOverrides.RemoveAt(i);
                EditorUtility.SetDirty(profile);
                GUIUtility.ExitGUI();
            }

            EditorGUILayout.EndHorizontal();
        }

        if (GUILayout.Button("+ Add Phone Override"))
        {
            profile.phoneOverrides.Add(new PhoneVisemeOverride
            {
                active = true,
                phoneCode = "",
                overrideViseme = VisemeId.SIL
            });
        }
    }

    EditorUtility.SetDirty(profile);
}
    private void CreateDefaultVisemePoseNames()
{
    Undo.RecordObject(profile, "Create Default Universal Viseme Pose Names");

    profile.poses ??= new List<VisemePose>();
    profile.visemeAssignments ??= new List<VisemeAssignment>();

    foreach (VisemeId visemeId in RequiredVisemes)
    {
        string poseName = visemeId.ToString();

        bool poseExists = profile.poses.Any(p => p != null && p.poseName == poseName);
        if (!poseExists)
        {
            profile.poses.Add(new VisemePose
            {
                poseName = poseName
            });
        }

        bool assignmentExists = profile.visemeAssignments.Any(a => a != null && a.visemeId == visemeId);
        if (!assignmentExists)
        {
            profile.visemeAssignments.Add(new VisemeAssignment
            {
                active = true,
                visemeId = visemeId,
                poseName = poseName
            });
        }
    }

    EditorUtility.SetDirty(profile);
    AssetDatabase.SaveAssets();
    CachePoseNames();
}
    private void RecordPoseFromRig(VisemePose pose)
    {
        if (sceneCloneRig == null) return;

        // Hard guard — should never be reached because the button is disabled,
        // but protects against programmatic calls without a baseline.
        if (baselineCache.Count == 0)
        {
            PolySyncDebug.LogError("VisemeProfileEditor: Cannot record pose — no baseline set. Click 'SET BASELINE FIRST'.");
            return;
        }

        Undo.RecordObject(profile, "Record Pose From Rig");
        pose.shapes.Clear();
        pose.transforms.Clear();

        // 1. Scan de tous les Blendshapes de tous les meshes de l'AvatarRig
        foreach (var smr in sceneCloneRig.meshes)
        {
            if (smr == null || smr.sharedMesh == null) continue;
            Mesh m = smr.sharedMesh;

            for (int i = 0; i < m.blendShapeCount; i++)
            {
                float weight100 = smr.GetBlendShapeWeight(i);
                if (weight100 > RecordThreshold * 100f)
                {
                    pose.shapes.Add(new BlendShapeWeight
                    {
                        targetMeshName = smr.gameObject.name,
                        shapeName = m.GetBlendShapeName(i),
                        weight = weight100 / 100f
                    });
                }
            }
        }

        // 2. Scan de tous les Bones/Joints modifiés par rapport à leur baseline
        foreach (var t in sceneCloneRig.drivenTransforms)
        {
            if (t == null) continue;

            Vector3 basePos = t.localPosition;
            Quaternion baseRot = t.localRotation;

            // Si on a enregistré une pose de repos, on calcule l'écart relatif
            if (baselineCache.TryGetValue(t, out var baseline))
            {
                basePos = baseline.pos;
                baseRot = baseline.rot;
            }

            Vector3 posOffset = t.localPosition - basePos;
            Quaternion rotOffsetDelta = t.localRotation * Quaternion.Inverse(baseRot);
            Vector3 rotOffset = rotOffsetDelta.eulerAngles;
            
            // Normalisation des angles d'Euler (-180 à 180) pour éviter les sauts de 360°
            rotOffset.x = Mathf.DeltaAngle(0, rotOffset.x);
            rotOffset.y = Mathf.DeltaAngle(0, rotOffset.y);
            rotOffset.z = Mathf.DeltaAngle(0, rotOffset.z);

            if (posOffset.sqrMagnitude > 0.00001f || rotOffset.sqrMagnitude > 0.01f)
            {
                pose.transforms.Add(new TransformWeight
                {
                    transformName = t.gameObject.name,
                    positionOffset = posOffset,
                    rotationOffset = rotOffset,
                    weight = 1f
                });
            }
        }

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        PolySyncDebug.Log($"Pose '{pose.poseName}' recorded successfully ({pose.shapes.Count} shapes, {pose.transforms.Count} bones).");
    }

    private void ApplyPoseToRig(VisemePose pose)
    {
        if (sceneCloneRig == null) return;

        // Reset global en se basant sur le cache ou en mettant à zéro
        foreach (var smr in sceneCloneRig.meshes)
        {
            if (smr == null || smr.sharedMesh == null) continue;
            for (int i = 0; i < smr.sharedMesh.blendShapeCount; i++) smr.SetBlendShapeWeight(i, 0f);
        }

        foreach (var t in sceneCloneRig.drivenTransforms)
        {
            if (t == null) continue;
            if (baselineCache.TryGetValue(t, out var baseline))
            {
                t.localPosition = baseline.pos;
                t.localRotation = baseline.rot;
            }
        }

        // Application des valeurs stockées dans la pose
        foreach (var shape in pose.shapes)
        {
            if (shape == null)
                continue;

            if (string.IsNullOrWhiteSpace(shape.shapeName))
            {
                PolySyncDebug.LogWarning(
                    $"Preview warning in pose '{pose.poseName}': " +
                    $"A blendshape entry has no shape name."
                );
                continue;
            }

            SkinnedMeshRenderer smr = sceneCloneRig.GetMesh(shape.targetMeshName);

            if (smr == null)
            {
                PolySyncDebug.LogWarning(
                    $"Preview warning in pose '{pose.poseName}': " +
                    $"Mesh '{shape.targetMeshName}' was not found on CloneRig. " +
                    $"Shape '{shape.shapeName}' could not be applied."
                );
                continue;
            }

            if (smr.sharedMesh == null)
            {
                PolySyncDebug.LogWarning(
                    $"Preview warning in pose '{pose.poseName}': " +
                    $"Mesh '{shape.targetMeshName}' has no sharedMesh. " +
                    $"Shape '{shape.shapeName}' could not be applied."
                );
                continue;
            }

            int idx = smr.sharedMesh.GetBlendShapeIndex(shape.shapeName);

            if (idx == -1)
            {
                PolySyncDebug.LogWarning(
                    $"Preview warning in pose '{pose.poseName}': " +
                    $"Blendshape '{shape.shapeName}' was not found on mesh '{shape.targetMeshName}'."
                );
                continue;
            }

            smr.SetBlendShapeWeight(idx, shape.weight * 100f);
        }

        foreach (var tw in pose.transforms)
        {
            Transform t = sceneCloneRig.GetTransform(tw.transformName);
            if (t == null) continue;

            Vector3 basePos = t.localPosition;
            Quaternion baseRot = t.localRotation;
            if (baselineCache.TryGetValue(t, out var baseline))
            {
                basePos = baseline.pos;
                baseRot = baseline.rot;
            }

            t.localPosition = basePos + (tw.positionOffset * tw.weight);
            t.localRotation = Quaternion.Euler(tw.rotationOffset * tw.weight) * baseRot;
        }
    }

    private void DrawAssignmentsPanel()
{
    EditorGUILayout.LabelField("2. Assign Poses to Universal Visemes", EditorStyles.boldLabel);

    EditorGUILayout.HelpBox(
        "This profile maps universal visual visemes to model-specific recorded poses. " +
        "ARPABET, IPA, French and Japanese phone codes are converted to these visemes at runtime.",
        MessageType.Info
    );

    profile.visemeAssignments ??= new List<VisemeAssignment>();

    assignmentsScrollPos = EditorGUILayout.BeginScrollView(
        assignmentsScrollPos,
        GUILayout.MinHeight(200),
        GUILayout.MaxHeight(400)
    );

    EditorGUILayout.BeginVertical("box");

    foreach (VisemeId visemeId in RequiredVisemes)
    {
        EditorGUILayout.BeginHorizontal();

        VisemeAssignment assignment = profile.visemeAssignments
            .FirstOrDefault(a => a != null && a.visemeId == visemeId);

        bool isAssigned = assignment != null;
        bool isActive = assignment != null && assignment.active;

        using (new EditorGUI.DisabledScope(!isAssigned))
        {
            EditorGUI.BeginChangeCheck();

            bool newActive = EditorGUILayout.Toggle(isActive, GUILayout.Width(20));

            if (EditorGUI.EndChangeCheck() && assignment != null)
            {
                Undo.RecordObject(profile, "Toggle Universal Viseme Assignment");
                assignment.active = newActive;
                EditorUtility.SetDirty(profile);
            }
        }

        GUI.color = isAssigned ? (isActive ? Color.green : Color.gray) : Color.red;
        EditorGUILayout.LabelField(visemeId.ToString(), GUILayout.Width(140));
        GUI.color = Color.white;

        string currentPoseName = isAssigned ? assignment.poseName : "-- none --";

        int currentPoseIndex = Array.IndexOf(poseNamesCache, currentPoseName);
        if (currentPoseIndex < 0)
            currentPoseIndex = 0;

        EditorGUI.BeginChangeCheck();

        int newPoseIndex = EditorGUILayout.Popup(currentPoseIndex, poseNamesCache);

        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(profile, "Update Universal Viseme Assignment");

            profile.visemeAssignments.RemoveAll(a => a != null && a.visemeId == visemeId);

            if (poseNamesCache[newPoseIndex] != "-- none --")
            {
                profile.visemeAssignments.Add(new VisemeAssignment
                {
                    active = true,
                    visemeId = visemeId,
                    poseName = poseNamesCache[newPoseIndex]
                });
            }

            EditorUtility.SetDirty(profile);
        }

        EditorGUILayout.EndHorizontal();
    }

    EditorGUILayout.EndVertical();
    EditorGUILayout.EndScrollView();
}

    private void CachePoseNames()
    {
        var names = profile.poses.Select(p => p.poseName).ToList();
        names.Insert(0, "-- none --");
        poseNamesCache = names.ToArray();
    }
}