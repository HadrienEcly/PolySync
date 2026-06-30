using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Defines a single blendshape and its normalized weight (0-1).
/// This is the atomic unit of a facial pose.
/// </summary>
[Serializable]
public class BlendShapeWeight
{
    [Tooltip("Name of the SkinnedMeshRenderer GameObject on the avatar.")]
    public string targetMeshName;

    [Tooltip("Blendshape name exactly as it appears on the mesh.")]
    public string shapeName;

    [Tooltip("Normalized weight for this blendshape, from 0 to 1.")]
    [Range(0f, 1f)]
    public float weight = 1f;
}

[Serializable]
public class TransformWeight
{
    [Tooltip("Name of the Transform/bone GameObject on the avatar.")]
    public string transformName;

    [Tooltip("Local position offset applied at weight 1.0.")]
    public Vector3 positionOffset;

    [Tooltip("Local euler rotation offset applied at weight 1.0.")]
    public Vector3 rotationOffset;

    [Tooltip("Normalized weight from 0 to 1.")]
    [Range(0f, 1f)]
    public float weight = 1f;
}

/// <summary>
/// Defines a named facial pose as a collection of blendshape weights.
/// This separates the "what" (the pose) from the "when" (the phoneme).
/// </summary>
[Serializable]
public class VisemePose
{
    [Tooltip("User-facing name for this pose (e.g., 'OpenWide', 'Smile', 'LipsClosed').")]
    public string poseName;

    [Tooltip("The blendshapes that constitute this pose.")]
    public List<BlendShapeWeight> shapes = new List<BlendShapeWeight>();

    [Tooltip("The transform offsets that constitute this pose (jaw, tongue, etc.).")]
    public List<TransformWeight> transforms = new List<TransformWeight>();
}