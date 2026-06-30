using System.Collections.Generic;
using UnityEngine;
using System;

/// <summary>
/// Sits on the avatar prefab root.
/// Provides named lookup for both SkinnedMeshRenderers and Transforms.
/// VisemeMapper calls into this to resolve names at Start().
/// </summary>
public class CloneRig : MonoBehaviour
{
    [Header("Auto Collect Settings")]
    [Tooltip("If enabled, auto-collect methods also search inactive children.")]
    [SerializeField] private bool includeInactiveChildren = true;

    [Tooltip("If enabled, only SkinnedMeshRenderers that actually contain blendshapes are added to the mesh list.")]
    [SerializeField] private bool onlyMeshesWithBlendShapes = true;

    [Tooltip("If enabled, the CloneRig root transform itself is added to drivenTransforms.")]
    [SerializeField] private bool includeRootTransform = false;

    [Header("Resolved Rig References")]
    [Tooltip("All SkinnedMeshRenderers on this avatar. VisemeMapper resolves mesh names from here.")]
    public List<SkinnedMeshRenderer> meshes = new List<SkinnedMeshRenderer>();

    [Tooltip("All bones or transforms that can be driven by poses, such as jaw, tongue, lips, or control bones.")]
    public List<Transform> drivenTransforms = new List<Transform>();

    public bool IncludeInactiveChildren => includeInactiveChildren;
    public bool OnlyMeshesWithBlendShapes => onlyMeshesWithBlendShapes;
    public bool IncludeRootTransform => includeRootTransform;

    /// <summary>
    /// Finds all child SkinnedMeshRenderers and stores them in meshes.
    /// If onlyMeshesWithBlendShapes is enabled, renderers without blendshapes are ignored.
    /// </summary>
    [ContextMenu("PolySync/Collect Child Meshes")]
    public void CollectChildMeshes()
    {
        meshes.Clear();

        SkinnedMeshRenderer[] foundMeshes = GetComponentsInChildren<SkinnedMeshRenderer>(includeInactiveChildren);

        foreach (var smr in foundMeshes)
        {
            if (smr == null || smr.sharedMesh == null)
                continue;

            if (onlyMeshesWithBlendShapes && smr.sharedMesh.blendShapeCount <= 0)
                continue;

            if (!meshes.Contains(smr))
                meshes.Add(smr);
        }
    }

    /// <summary>
    /// Finds all child transforms and stores them in drivenTransforms.
    /// This is useful for jaw, tongue, lip controls, bones, or rig controls.
    /// </summary>
    [ContextMenu("PolySync/Collect Child Transforms")]
    public void CollectChildTransforms()
    {
        drivenTransforms.Clear();

        Transform[] foundTransforms = GetComponentsInChildren<Transform>(includeInactiveChildren);

        foreach (var t in foundTransforms)
        {
            if (t == null)
                continue;

            if (!includeRootTransform && t == transform)
                continue;

            if (!drivenTransforms.Contains(t))
                drivenTransforms.Add(t);
        }
    }

    /// <summary>
    /// Collects both child meshes and child transforms.
    /// </summary>
    [ContextMenu("PolySync/Collect All Children")]
    public void CollectAllChildren()
    {
        CollectChildMeshes();
        CollectChildTransforms();
    }

    /// <summary>
    /// Case-insensitive search.
    /// Returns the SkinnedMeshRenderer whose GameObject name exactly matches the requested string.
    /// </summary>
    public SkinnedMeshRenderer GetMesh(string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;

        foreach (var mesh in meshes)
        {
            if (mesh != null &&
                string.Equals(mesh.gameObject.name, name, StringComparison.OrdinalIgnoreCase))
            {
                return mesh;
            }
        }

        return null;
    }

    /// <summary>
    /// Case-insensitive search.
    /// Returns the Transform whose GameObject name exactly matches the requested string.
    /// </summary>
    public Transform GetTransform(string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;

        foreach (var t in drivenTransforms)
        {
            if (t != null &&
                string.Equals(t.gameObject.name, name, StringComparison.OrdinalIgnoreCase))
            {
                return t;
            }
        }

        return null;
    }
}