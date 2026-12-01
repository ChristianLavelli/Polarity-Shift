using UnityEngine;

// Owns a bounded pool of impact visuals independently of the pooled projectiles.
[DefaultExecutionOrder(-200)]
public class ProjectileImpactEffects : MonoBehaviour
{
    public static ProjectileImpactEffects Instance { get; private set; }

    [SerializeField] private Material impactMaterial;
    [SerializeField] private Camera viewCamera;
    [SerializeField, Range(4, 64)] private int poolSize = 24;
    [SerializeField, Min(0.1f)] private float effectScale = 1f;
    [SerializeField] private Color positiveColor = new(1f, 0.65f, 0.18f, 1f);
    [SerializeField] private Color negativeColor = new(0.12f, 0.85f, 1f, 1f);

    private ProjectileImpactVisual[] effects;
    private Material sparkMaterial;
    private Material ringMaterial;
    private Texture2D sparkTexture;
    private int nextIndex;

    // Resets the scene's ownership for a fresh Play session.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        Instance = null;
    }

    // Builds the pool once.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }

        if (impactMaterial == null)
        {
            Debug.LogError("Assign the impact particle material.", this);
            enabled = false;
            return;
        }

        Instance = this;
        if (viewCamera == null) viewCamera = Camera.main;
        sparkTexture = CreateSparkTexture();
        sparkMaterial = new(impactMaterial) { mainTexture = sparkTexture };
        ringMaterial = new(impactMaterial) { mainTexture = Texture2D.whiteTexture };
        effects = new ProjectileImpactVisual[Mathf.Clamp(poolSize, 4, 64)];

        for (int i = 0; i < effects.Length; i++)
        {
            effects[i] = new(transform, sparkMaterial, ringMaterial, i);
        }
    }

    // Advances the brief feedback even when the final hit freezes the encounter.
    private void Update()
    {
        if (effects == null) return;
        if (viewCamera == null) viewCamera = Camera.main;
        foreach (ProjectileImpactVisual effect in effects)
            effect.Tick(Time.unscaledDeltaTime, viewCamera);
    }

    // Reuses a free entry, or the next entry if a burst exhausts the fixed pool.
    public void Play(
        Vector3 position, Vector3 normal,
        Polarity polarity, ProjectileImpactKind kind)
    {
        if (!isActiveAndEnabled || effects == null) return;
        int selected = nextIndex;
        for (int offset = 0; offset < effects.Length; offset++)
        {
            int index = (nextIndex + offset) % effects.Length;
            if (effects[index].IsActive) continue;
            selected = index;
            break;
        }

        nextIndex = (selected + 1) % effects.Length;
        Color color = polarity == Polarity.Positive ? positiveColor : negativeColor;
        effects[selected].Play(position, normal, color, kind, effectScale, viewCamera);
    }

    // Generates a small soft disc.
    private static Texture2D CreateSparkTexture()
    {
        const int size = 32;
        Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
        {
            name = "Runtime Impact Spark",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = 2f * x / (size - 1) - 1f;
                float dy = 2f * y / (size - 1) - 1f;
                float alpha = Mathf.Clamp01(1f - dx * dx - dy * dy);
                alpha *= alpha;
                pixels[y * size + x] = new(
                    255, 255, 255, (byte)Mathf.RoundToInt(255f * alpha));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    // Clears the visuals if this scene's service is temporarily disabled.
    private void OnDisable()
    {
        if (effects == null) return;
        foreach (ProjectileImpactVisual effect in effects) effect.Hide();
    }

    // Pool children leave with the scene; releases the runtime only assets too.
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (sparkMaterial != null) Destroy(sparkMaterial);
        if (ringMaterial != null) Destroy(ringMaterial);
        if (sparkTexture != null) Destroy(sparkTexture);
    }
}
