using System.Collections.Generic;
using UnityEngine;

// Enables a local navigation outline in manually placed fog zones on this camera only.
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class FogOutlineController : MonoBehaviour
{
    // A private rendering bit selects meshes without changing the GameObject's physics layers.
    public const uint SelectionBit = 1u << 31;
    [SerializeField] private Transform player;
    [SerializeField] private Transform[] outlinedRoots;
    [SerializeField] private BoxCollider[] fogZones;
    [SerializeField, Min(0.1f)] private float radius = 3f;
    [SerializeField, Min(0.05f)] private float radiusFeather = 1f;
    [SerializeField, Min(0.05f)] private float fadeDuration = 0.35f;
    [SerializeField, Range(1f, 3f)] private float lineWidth = 1.5f;
    [SerializeField] private Color outlineColour = new(0.65f, 0.95f, 1f, 0.8f);
    [SerializeField] private bool previewEverywhere;
    private readonly List<Renderer> selected = new();
    private readonly List<uint> previousMasks = new();
    public float Visibility { get; private set; }
    public Transform Player => player;
    public float Radius => radius;
    public float Feather => Mathf.Min(radius, radiusFeather);
    public float LineWidth => lineWidth;
    public Color OutlineColour => outlineColour;

    // Adds an outline only rendering bit to explicitly the selected mesh's hierarchies.
    private void OnEnable()
    {
        selected.Clear();
        previousMasks.Clear();
        Visibility = 0f;
        if (outlinedRoots == null) return;
        HashSet<Renderer> unique = new();
        foreach (Transform root in outlinedRoots)
        {
            if (root == null) continue;
            foreach (Renderer mesh in root.GetComponentsInChildren<Renderer>(true))
            {
                if (mesh is not MeshRenderer && mesh is not SkinnedMeshRenderer) continue;
                if (!unique.Add(mesh)) continue;
                selected.Add(mesh);
                previousMasks.Add(mesh.renderingLayerMask);
                mesh.renderingLayerMask |= SelectionBit;
            }
        }
    }

    // Smoothly fades the overlay when the Player enters or leaves a configured fog area.
    private void Update()
    {
        bool inside = player != null && (previewEverywhere || IsInsideFog());
        Visibility = Mathf.MoveTowards(Visibility, inside ? 1f : 0f,
            Time.deltaTime / Mathf.Max(0.05f, fadeDuration));
    }

    // Tests the authored volumes directly, so triggers need no Rigidbody or collision callbacks.
    private bool IsInsideFog()
    {
        if (fogZones == null) return false;
        foreach (BoxCollider zone in fogZones)
        {
            if (zone == null || !zone.enabled || !zone.gameObject.activeInHierarchy) continue;
            if ((zone.ClosestPoint(player.position) - player.position).sqrMagnitude < 0.000001f)
                return true;
        }
        return false;
    }

    // Restores the original renderer masks when the camera or the scene is disabled.
    private void OnDisable()
    {
        for (int i = 0; i < selected.Count; i++)
            if (selected[i] != null) selected[i].renderingLayerMask = previousMasks[i];
        selected.Clear();
        previousMasks.Clear();
        Visibility = 0f;
    }
}