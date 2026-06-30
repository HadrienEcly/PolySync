using System;
using UnityEngine;

/// <summary>
/// LEGACY.
/// Old direct ARPABET -> pose mapping.
/// Kept only for migration from old VisemeProfile assets.
/// New code should use VisemeAssignment.
/// </summary>
[Serializable]
public class PhonemeAssignment
{
    [Tooltip("Legacy. Whether this phoneme assignment is active.")]
    public bool active = true;

    [Tooltip("Legacy ARPABET phone code, e.g. 'AA', 'M', 'SIL'.")]
    public string arpabet;

    [Tooltip("Legacy pose name.")]
    public string poseName;
}

/// <summary>
/// New model-specific assignment:
/// Universal visual viseme -> recorded model pose.
/// </summary>
[Serializable]
public class VisemeAssignment
{
    [Tooltip("Whether this universal viseme assignment is active.")]
    public bool active = true;

    [Tooltip("Universal language-agnostic visual viseme.")]
    public VisemeId visemeId;

    [Tooltip("The name of the VisemePose to trigger for this viseme.")]
    public string poseName;
}

/// <summary>
/// Optional advanced override.
/// Use only for exceptional model/language cases.
/// Default behavior should stay in PhoneToVisemeNormalizer.
/// </summary>
[Serializable]
public class PhoneVisemeOverride
{
    [Tooltip("Whether this override is active.")]
    public bool active = true;

    [Tooltip("Phone code to override. Can be ARPABET, IPA, or a custom code like N_JA.")]
    public string phoneCode;

    [Tooltip("Forced universal viseme for this phone code.")]
    public VisemeId overrideViseme;
}