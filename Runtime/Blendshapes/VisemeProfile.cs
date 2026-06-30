using System.Collections.Generic;
using UnityEngine;
using System.Linq;

[CreateAssetMenu(fileName = "NewVisemeProfile", menuName = "LipSync/Viseme Profile")]
public class VisemeProfile : ScriptableObject
{
    [Tooltip("A list of all reusable facial poses.")]
    public List<VisemePose> poses = new List<VisemePose>();

    [Header("Universal Viseme Assignments")]
    [Tooltip("Maps universal viseme slots to model-specific pose names.")]
    public List<VisemeAssignment> visemeAssignments = new List<VisemeAssignment>();
    [Header("BlendShape Resolution")]
    [Tooltip("If the target mesh name is missing or does not contain the requested blendshape, search all meshes in the CloneRig for the same blendshape name.")]
    public bool fallbackToAnyMeshWithSameBlendShapeName = true;

    [Tooltip("If several meshes contain the same fallback blendshape name, apply the pose to all of them. If disabled, only the first match is used.")]
    public bool applyFallbackToAllMatchingMeshes = false;

    [Tooltip("Print warnings when a blendshape is resolved through fallback instead of the exact target mesh.")]
    public bool logBlendShapeFallbacks = true;
    [Header("Advanced Phone Overrides")]
    [Tooltip("Disabled by default. Allows exceptional phoneCode -> VisemeId overrides for special rigs/languages.")]
    public bool usePhoneOverrides = false;

    [Tooltip("Optional advanced overrides. Most projects should leave this empty.")]
    public List<PhoneVisemeOverride> phoneOverrides = new List<PhoneVisemeOverride>();

    [Header("Legacy - ARPABET Assignments")]
    [HideInInspector]
    [Tooltip("Legacy ARPABET -> pose table. Kept only to migrate old profiles.")]
    public List<PhonemeAssignment> assignments = new List<PhonemeAssignment>();

    /// <summary>
    /// Checks whether this profile overrides the central phone -> viseme mapping.
    /// This is intentionally opt-in.
    /// </summary>
    public bool TryGetPhoneOverride(string phoneCode, out VisemeId visemeId)
    {
        visemeId = VisemeId.SIL;

        if (!usePhoneOverrides || phoneOverrides == null || string.IsNullOrWhiteSpace(phoneCode))
            return false;

        string raw = phoneCode.Trim();

        foreach (var entry in phoneOverrides)
        {
            if (entry == null || !entry.active || string.IsNullOrWhiteSpace(entry.phoneCode))
                continue;

            if (string.Equals(entry.phoneCode.Trim(), raw, System.StringComparison.Ordinal))
            {
                visemeId = entry.overrideViseme;
                return true;
            }

            if (string.Equals(entry.phoneCode.Trim(), raw, System.StringComparison.OrdinalIgnoreCase))
            {
                visemeId = entry.overrideViseme;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// One-time migration helper:
    /// legacy PhonemeAssignment ARPABET entries are converted to universal VisemeAssignments.
    /// 
    /// It does not delete the legacy list, so this is safe.
    /// </summary>
    public bool MigrateLegacyAssignmentsIfNeeded()
    {
        if (visemeAssignments == null)
            visemeAssignments = new List<VisemeAssignment>();

        if (assignments == null || assignments.Count == 0)
            return false;

        // Do not auto-migrate into an already configured universal profile.
        if (visemeAssignments.Count > 0)
            return false;

        bool changed = false;

        foreach (var legacy in assignments)
        {
            if (legacy == null || string.IsNullOrWhiteSpace(legacy.arpabet) || string.IsNullOrWhiteSpace(legacy.poseName))
                continue;

            if (!PhoneToVisemeNormalizer.TryGetViseme(legacy.arpabet, out var visemeId))
                continue;

            // Multiple phonemes may collapse to the same viseme.
            // Keep the first pose assignment encountered.
            if (visemeAssignments.Any(a => a.visemeId == visemeId))
                continue;

            visemeAssignments.Add(new VisemeAssignment
            {
                active = legacy.active,
                visemeId = visemeId,
                poseName = legacy.poseName
            });

            changed = true;
        }

        return changed;
    }
}