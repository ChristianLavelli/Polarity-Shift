using System.Collections.Generic;
using UnityEngine;

// Tints the model briefly when PlayerHealth accepts damage.
[RequireComponent(typeof(PlayerHealth))]
public class PlayerDamageFlash : MonoBehaviour
{
    [SerializeField] private Transform modelRoot;
    [SerializeField] private SkinnedMeshRenderer[] excludedRenderers;
    [SerializeField] private Color flashColor = new(1f, 0.18f, 0.18f, 1f);
    [SerializeField, Range(0f, 1f)] private float flashStrength = 0.85f;
    [SerializeField, Min(0.01f)] private float duration = 0.18f;

    private static readonly int BaseColorHash = Shader.PropertyToID("_BaseColor");
    private readonly List<RendererMaterials> rendererMaterials = new();
    private readonly List<TintedMaterial> tintedMaterials = new();
    private PlayerHealth health;
    private float remaining;

    private sealed class RendererMaterials
    {
        public SkinnedMeshRenderer Renderer;
        public Material[] Originals;
    }

    private sealed class TintedMaterial
    {
        public Material Material;
        public Color OriginalColor;
    }

    // Collects all model pieces and creates private runtime material copies.
    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
        Transform root = modelRoot != null ? modelRoot : transform;
        SkinnedMeshRenderer[] renderers =
            root.GetComponentsInChildren<SkinnedMeshRenderer>(true);

        foreach (SkinnedMeshRenderer renderer in renderers)
        {
            if (IsExcluded(renderer)) continue;
            Material[] originals = renderer.sharedMaterials;
            Material[] runtime = (Material[])originals.Clone();
            bool changed = false;

            for (int i = 0; i < originals.Length; i++)
            {
                Material original = originals[i];
                if (original == null || !original.HasProperty(BaseColorHash))
                    continue;

                Material copy = new(original);
                runtime[i] = copy;
                tintedMaterials.Add(new TintedMaterial
                {
                    Material = copy,
                    OriginalColor = copy.GetColor(BaseColorHash)
                });
                changed = true;
            }

            if (!changed) continue;
            rendererMaterials.Add(new RendererMaterials
            {
                Renderer = renderer,
                Originals = originals
            });
            renderer.sharedMaterials = runtime;
        }
    }

    // Allows individual skinned parts to retain their normal appearance.
    private bool IsExcluded(SkinnedMeshRenderer renderer)
    {
        if (excludedRenderers == null) return false;
        foreach (SkinnedMeshRenderer excluded in excludedRenderers)
        {
            if (excluded == renderer) return true;
        }
        return false;
    }

    private void OnEnable()
    {
        health.Damaged += HandleDamaged;
    }

    // Applies the first flash immediately, including on a fatal hit.
    private void HandleDamaged()
    {
        remaining = Mathf.Max(0.01f, duration);
        ApplyTint(flashStrength);
    }

    // Unscaled time lets a fatal flash recover behind the frozen result screen.
    private void Update()
    {
        if (remaining <= 0f) return;
        remaining = Mathf.Max(0f, remaining - Time.unscaledDeltaTime);
        ApplyTint(flashStrength * remaining / Mathf.Max(0.01f, duration));
    }

    // Preserves the texture's settings and each material's original transparency.
    private void ApplyTint(float amount)
    {
        foreach (TintedMaterial entry in tintedMaterials)
        {
            if (entry.Material == null) continue;
            Color color = Color.Lerp(entry.OriginalColor, flashColor, amount);
            color.a = entry.OriginalColor.a;
            entry.Material.SetColor(BaseColorHash, color);
        }
    }

    // Cancels the feedback and restores the normal colours if the component is disabled.
    private void OnDisable()
    {
        if (health != null) health.Damaged -= HandleDamaged;
        remaining = 0f;
        ApplyTint(0f);
    }

    // Restores the original assignments and releases the private runtime copies.
    private void OnDestroy()
    {
        foreach (RendererMaterials entry in rendererMaterials)
        {
            if (entry.Renderer != null)
                entry.Renderer.sharedMaterials = entry.Originals;
        }
        foreach (TintedMaterial entry in tintedMaterials)
        {
            if (entry.Material != null) Destroy(entry.Material);
        }
    }
}
