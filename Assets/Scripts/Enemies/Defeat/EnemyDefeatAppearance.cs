using UnityEngine;

// Replaces the core and optional body materials with a defeated appearance.
[RequireComponent(typeof(EnemyPolarityHealth))]
public class EnemyDefeatAppearance : MonoBehaviour
{
    [SerializeField] private Material destroyedMaterial;
    [SerializeField] private Transform bodyRoot;

    private EnemyPolarityHealth health;

    private void Awake()
    {
        health = GetComponent<EnemyPolarityHealth>();
    }

    private void OnEnable()
    {
        health.Defeated += HandleDefeated;
    }

    private void OnDisable()
    {
        health.Defeated -= HandleDefeated;
    }

    // Darkens the core and, when assigned, all renderers under the body's root.
    private void HandleDefeated(EnemyPolarityHealth enemy)
    {
        if (destroyedMaterial == null)
        {
            return;
        }

        ApplyMaterial(health.CoreRenderer);

        if (bodyRoot == null)
        {
            return;
        }

        foreach (Renderer renderer in bodyRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
            {
                ApplyMaterial(renderer);
            }
        }
    }

    // Replaces every material slot without modifying the shared material asset.
    private void ApplyMaterial(Renderer renderer)
    {
        if (renderer == null)
        {
            return;
        }

        Material[] materials = renderer.sharedMaterials;

        for (int i = 0; i < materials.Length; i++)
        {
            materials[i] = destroyedMaterial;
        }

        renderer.sharedMaterials = materials;
    }
}