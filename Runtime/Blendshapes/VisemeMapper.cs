using System.Collections.Generic;
using UnityEngine;

public class VisemeMapper : MonoBehaviour
{
    private CloneRig cloneRig;

    private VisemeProfile visemeProfile;

    public class ResolvedPose
    {
        public List<(SkinnedMeshRenderer mesh, int index, float weight)> blendShapes = new List<(SkinnedMeshRenderer, int, float)>();
        public List<(Transform transform, Vector3 posOffset, Vector3 rotOffset, float weight)> transforms = new List<(Transform, Vector3, Vector3, float)>();
    }

    // Runtime resolved table:
    // universal visual viseme -> resolved model pose.
    private readonly Dictionary<VisemeId, ResolvedPose> resolvedVisemes = new Dictionary<VisemeId, ResolvedPose>();
    private readonly Dictionary<SkinnedMeshRenderer, HashSet<int>> trackedBlendshapes = new Dictionary<SkinnedMeshRenderer, HashSet<int>>();
    private readonly List<SkinnedMeshRenderer> rigMeshesCache = new List<SkinnedMeshRenderer>();
    private struct TransformBaseline
    {
        public Vector3 position;
        public Quaternion rotation;
    }
    private readonly Dictionary<Transform, TransformBaseline> baselineTransforms = new Dictionary<Transform, TransformBaseline>();
    private void Awake()
    {
        // On capture la structure pure de l'avatar au tout premier réveil du moteur
        BakeAbsoluteBaseline();
    }
    private void Start() => ResolveMappings();

    public void ResolveMappings()
{
    resolvedVisemes.Clear();
    trackedBlendshapes.Clear();
    baselineTransforms.Clear();

    if (cloneRig == null || visemeProfile == null)
        return;
    CacheRigMeshes();
    // Safe migration from old ARPABET assignments if this profile has not been converted yet.
    visemeProfile.MigrateLegacyAssignmentsIfNeeded();

    var poseLookup = new Dictionary<string, ResolvedPose>();

    foreach (var pose in visemeProfile.poses)
    {
        if (pose == null || string.IsNullOrWhiteSpace(pose.poseName))
            continue;

        var resolvedPose = new ResolvedPose();

        foreach (var shape in pose.shapes)
        {
            if (shape == null || string.IsNullOrWhiteSpace(shape.shapeName))
                continue;

            List<(SkinnedMeshRenderer mesh, int index)> resolvedTargets = ResolveBlendShapeTargets(shape);

            foreach (var target in resolvedTargets)
            {
                resolvedPose.blendShapes.Add((
                    target.mesh,
                    target.index,
                    Mathf.Clamp01(shape.weight)
                ));

                if (!trackedBlendshapes.ContainsKey(target.mesh))
                    trackedBlendshapes[target.mesh] = new HashSet<int>();

                trackedBlendshapes[target.mesh].Add(target.index);
            }
        }

        foreach (var tWeight in pose.transforms)
        {
            if (tWeight == null || string.IsNullOrWhiteSpace(tWeight.transformName))
                continue;

            Transform t = cloneRig.GetTransform(tWeight.transformName);
            if (t == null)
                continue;

            resolvedPose.transforms.Add((
                t,
                tWeight.positionOffset,
                tWeight.rotationOffset,
                Mathf.Clamp01(tWeight.weight)
            ));

            if (!baselineTransforms.ContainsKey(t))
            {
                baselineTransforms[t] = new TransformBaseline
                {
                    position = t.localPosition,
                    rotation = t.localRotation
                };
            }
        }

        poseLookup[pose.poseName] = resolvedPose;
    }

    if (visemeProfile.visemeAssignments == null)
        return;

    foreach (var assignment in visemeProfile.visemeAssignments)
    {
        if (assignment == null || string.IsNullOrWhiteSpace(assignment.poseName))
            continue;

        if (!assignment.active)
            continue;

        if (poseLookup.TryGetValue(assignment.poseName, out var resolvedPose))
        {
            resolvedVisemes[assignment.visemeId] = resolvedPose;
        }
    }
}
/// <summary>
/// Converts a runtime phone code to a universal viseme,
/// using profile-level overrides first, then the central normalizer.
/// </summary>
private bool TryResolveVisemeId(string phoneCode, out VisemeId visemeId)
{
    visemeId = VisemeId.SIL;

    if (string.IsNullOrWhiteSpace(phoneCode))
        return false;

    // Profile override is optional and disabled by default.
    if (visemeProfile != null && visemeProfile.TryGetPhoneOverride(phoneCode, out visemeId))
        return true;

    return PhoneToVisemeNormalizer.TryGetViseme(phoneCode, out visemeId);
}

    public void ResetAll()
    {
        foreach (var kvp in trackedBlendshapes) {
            if (kvp.Key == null) continue;
            foreach (int idx in kvp.Value) kvp.Key.SetBlendShapeWeight(idx, 0f);
        }
        ResetAllTransforms();
    }

    public void ResetAllTransforms()
    {
        foreach (var kvp in baselineTransforms) {
            if (kvp.Key == null) continue;
            kvp.Key.localPosition = kvp.Value.position;
            kvp.Key.localRotation = kvp.Value.rotation;
        }
    }

    private int ResolveBlendShapeIndex(Mesh mesh, string requestedName)
    {
        if (mesh == null || string.IsNullOrWhiteSpace(requestedName))
            return -1;

        // 1. Exact Unity lookup.
        int exact = mesh.GetBlendShapeIndex(requestedName);
        if (exact >= 0)
            return exact;

        // 2. Case-insensitive fallback.
        for (int i = 0; i < mesh.blendShapeCount; i++)
        {
            string candidate = mesh.GetBlendShapeName(i);

            if (string.Equals(candidate, requestedName, System.StringComparison.OrdinalIgnoreCase))
                return i;
        }

        return -1;
    }

    public ResolvedPose GetResolvedTargets(string phoneCode)
    {
        if (!TryResolveVisemeId(phoneCode, out var visemeId))
            return null;

        resolvedVisemes.TryGetValue(visemeId, out var targets);
        return targets;
    }
    public void SetWeight(int index, float weight01, SkinnedMeshRenderer mesh)
    {
        if (mesh == null) return;
        mesh.SetBlendShapeWeight(index, Mathf.Clamp01(weight01) * 100f);
    }

    public void SetTransformWeight(Transform t, Vector3 posOffset, Vector3 rotOffset, float weight)
    {
        if (t == null || weight <= 0.0001f) return;
        if (baselineTransforms.TryGetValue(t, out var baseline))
        {
            t.localPosition += posOffset * weight;
            t.localRotation *= Quaternion.Euler(rotOffset * weight);
        }
    }
   /// <summary>
    /// Calcule et applique l'état complet (Os + Blendshapes) pour le frame actuel.
    /// Évite l'accumulation de transformations.
    /// </summary>
    public void ApplyCurrentState(Dictionary<string, float> currentPhoneState)
    {
        // 1. Remise à zéro totale (Nettoyage du frame précédent)
        ResetAll();

        if (currentPhoneState == null || currentPhoneState.Count == 0)
            return;

        var posAcc = new Dictionary<Transform, Vector3>();
        var rotAcc = new Dictionary<Transform, Vector3>();
        var blendShapeAcc = new Dictionary<(SkinnedMeshRenderer mesh, int idx), float>();

        // 2. Accumulation des influences des phonèmes actifs
        foreach (var kvp in currentPhoneState)
        {
            string phoneCode = kvp.Key;
            float phoneWeight = kvp.Value;

            if (!TryResolveVisemeId(phoneCode, out var visemeId)) continue;
            if (!resolvedVisemes.TryGetValue(visemeId, out var resolvedPose)) continue;

            // Accumulation des Os
            foreach (var entry in resolvedPose.transforms)
            {
                float w = entry.weight * phoneWeight;
                if (!posAcc.ContainsKey(entry.transform))
                {
                    posAcc[entry.transform] = Vector3.zero;
                    rotAcc[entry.transform] = Vector3.zero;
                }
                posAcc[entry.transform] += entry.posOffset * w;
                rotAcc[entry.transform] += entry.rotOffset * w;
            }

            // Accumulation des Blendshapes
            foreach (var entry in resolvedPose.blendShapes)
            {
                var key = (entry.mesh, entry.index);
                if (!blendShapeAcc.ContainsKey(key))
                    blendShapeAcc[key] = 0f;

                blendShapeAcc[key] += entry.weight * phoneWeight;
            }
        }

        // 3. Application finale sur le Rig depuis les positions Baseline absolues
        foreach (var kvp in posAcc)
        {
            Transform t = kvp.Key;
            if (baselineTransforms.TryGetValue(t, out var baseline))
            {
                t.localPosition = baseline.position + kvp.Value;
                t.localRotation = Quaternion.Euler(rotAcc[t]) * baseline.rotation;
            }
        }

        foreach (var kvp in blendShapeAcc)
        {
            // Unity utilise une échelle de 0 à 100 pour l'application des Blendshapes
            kvp.Key.mesh.SetBlendShapeWeight(kvp.Key.idx, Mathf.Clamp01(kvp.Value) * 100f);
        }
    }
    /// <summary>
    /// Enregistre définitivement la pose structurelle "0" de l'avatar.
    /// </summary>
    public void BakeAbsoluteBaseline()
    {
        baselineTransforms.Clear();
        if (cloneRig == null) return;

        // On parcourt tous les os configurés pour stocker leur vraie position par défaut
        foreach (var tName in cloneRig.drivenTransforms)
        {
            if (tName == null) continue;
            if (!baselineTransforms.ContainsKey(tName))
            {
                baselineTransforms[tName] = new TransformBaseline
                {
                    position = tName.localPosition,
                    rotation = tName.localRotation
                };
            }
        }
    }

    public void SetUp(CloneRig rig, VisemeProfile profile)
    {
        cloneRig = rig;
        visemeProfile = profile;
        ResolveMappings();
    }

    /// <summary>
/// Caches all SkinnedMeshRenderer components under the CloneRig.
/// Used for fallback blendshape resolution when mesh names differ between models.
/// </summary>
private void CacheRigMeshes()
{
    rigMeshesCache.Clear();

    if (cloneRig == null)
        return;

    SkinnedMeshRenderer[] meshes = cloneRig.GetComponentsInChildren<SkinnedMeshRenderer>(true);

    foreach (var mesh in meshes)
    {
        if (mesh != null && mesh.sharedMesh != null)
            rigMeshesCache.Add(mesh);
    }
}

/// <summary>
/// Resolves a BlendShapeWeight to one or more concrete mesh/index targets.
/// Priority:
/// 1. Exact targetMeshName + shapeName.
/// 2. Optional fallback: find shapeName on any mesh in the CloneRig.
/// </summary>
private List<(SkinnedMeshRenderer mesh, int index)> ResolveBlendShapeTargets(BlendShapeWeight shape)
{
    var results = new List<(SkinnedMeshRenderer mesh, int index)>();

    if (shape == null || string.IsNullOrWhiteSpace(shape.shapeName))
        return results;

    string requestedMeshName = shape.targetMeshName;
    string requestedShapeName = shape.shapeName;

    // --------------------------------------------------------------------
    // 1. Exact resolution: target mesh name + blendshape name.
    // --------------------------------------------------------------------
    SkinnedMeshRenderer exactMesh = null;

    if (!string.IsNullOrWhiteSpace(requestedMeshName))
        exactMesh = cloneRig.GetMesh(requestedMeshName);

    if (exactMesh != null && exactMesh.sharedMesh != null)
    {
        int exactIndex = ResolveBlendShapeIndex(exactMesh.sharedMesh, requestedShapeName);

        if (exactIndex >= 0)
        {
            results.Add((exactMesh, exactIndex));
            return results;
        }
    }

    // --------------------------------------------------------------------
    // 2. Fallback resolution: same blendshape name on any mesh.
    // --------------------------------------------------------------------
    if (visemeProfile == null || !visemeProfile.fallbackToAnyMeshWithSameBlendShapeName)
        return results;

    foreach (var candidateMesh in rigMeshesCache)
    {
        if (candidateMesh == null || candidateMesh.sharedMesh == null)
            continue;

        int fallbackIndex = ResolveBlendShapeIndex(candidateMesh.sharedMesh, requestedShapeName);

        if (fallbackIndex < 0)
            continue;

        results.Add((candidateMesh, fallbackIndex));

        if (!visemeProfile.applyFallbackToAllMatchingMeshes)
            break;
    }

    if (results.Count > 0 && visemeProfile.logBlendShapeFallbacks)
    {
        string exactMeshInfo = string.IsNullOrWhiteSpace(requestedMeshName)
            ? "no target mesh"
            : $"target mesh '{requestedMeshName}'";

       PolySyncDebug.LogWarning(
            $" Blendshape fallback used for '{requestedShapeName}'. " +
            $"Could not resolve it on {exactMeshInfo}. " +
            $"Using '{results[0].mesh.name}' instead."
        );
    }

    return results;
}
}
