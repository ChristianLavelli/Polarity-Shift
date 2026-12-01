using UnityEngine;
using UnityEngine.UI;

// Shows a fading red border when the assigned player accepts damage.
[RequireComponent(typeof(RawImage))]
public class PlayerDamageOverlay : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Color tint = new(1f, 0.08f, 0.08f, 1f);
    [SerializeField, Range(0f, 1f)] private float maximumOpacity = 0.35f;
    [SerializeField, Min(0.01f)] private float duration = 0.35f;

    private RawImage overlay;
    private Texture2D borderTexture;
    private Texture originalTexture;
    private Color originalColor;
    private bool originalRaycastTarget;
    private float remaining;

    // Creates a soft transparent centred border without an imported image.
    private void Awake()
    {
        overlay = GetComponent<RawImage>();
        originalTexture = overlay.texture;
        originalColor = overlay.color;
        originalRaycastTarget = overlay.raycastTarget;
        const int size = 128;
        borderTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Runtime Player Damage Border",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float horizontal = Mathf.Abs(2f * x / (size - 1) - 1f);
                float vertical = Mathf.Abs(2f * y / (size - 1) - 1f);
                float edge = Mathf.Max(horizontal, vertical);
                float alpha = Mathf.SmoothStep(
                    0f, 1f, Mathf.InverseLerp(0.6f, 1f, edge));
                pixels[y * size + x] = new Color32(
                    255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        borderTexture.SetPixels32(pixels);
        borderTexture.Apply(false, true);
        overlay.texture = borderTexture;
        overlay.raycastTarget = false;
        SetOpacity(0f);
    }

    private void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.Damaged += HandleDamaged;
    }

    // Only the accepted damage invokes this event; rejected hits add no flash.
    private void HandleDamaged()
    {
        remaining = Mathf.Max(0.01f, duration);
        SetOpacity(maximumOpacity);
    }

    // Continues fading during the pause and during the encounter's result freeze.
    private void Update()
    {
        if (remaining <= 0f) return;
        remaining = Mathf.Max(0f, remaining - Time.unscaledDeltaTime);
        SetOpacity(maximumOpacity * remaining / Mathf.Max(0.01f, duration));
    }

    private void SetOpacity(float opacity)
    {
        Color color = tint;
        color.a = opacity;
        overlay.color = color;
    }

    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.Damaged -= HandleDamaged;
        remaining = 0f;
        if (overlay != null) SetOpacity(0f);
    }

    // Releases the generated texture when the scene or component is removed.
    private void OnDestroy()
    {
        if (overlay != null)
        {
            overlay.texture = originalTexture;
            overlay.color = originalColor;
            overlay.raycastTarget = originalRaycastTarget;
        }
        if (borderTexture != null) Destroy(borderTexture);
    }
}
