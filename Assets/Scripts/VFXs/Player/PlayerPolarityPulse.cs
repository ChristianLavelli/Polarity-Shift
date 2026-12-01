using UnityEngine;
using UnityEngine.Rendering;

// Shows a brief expanding ring when the player changes polarity.
[RequireComponent(typeof(PlayerPolarity))]
public class PlayerPolarityPulse : MonoBehaviour
{
    [SerializeField] private Material pulseMaterial;
    [SerializeField] private Color positiveColor = new(1f, 0.65f, 0.18f, 1f);
    [SerializeField] private Color negativeColor = new(0.12f, 0.85f, 1f, 1f);
    [SerializeField, Min(0.01f)] private float duration = 0.35f;
    [SerializeField, Min(0f)] private float startRadius = 0.25f;
    [SerializeField, Min(0.01f)] private float endRadius = 0.9f;
    [SerializeField, Min(0.001f)] private float lineWidth = 0.06f;
    [SerializeField] private float heightOffset = 0.06f;
    [SerializeField, Range(0f, 1f)] private float opacity = 0.85f;

    private const int Segments = 64;
    private readonly Vector3[] points = new Vector3[Segments];
    private PlayerPolarity polarity;
    private PlayerHealth health;
    private GameObject pulseObject;
    private LineRenderer ring;
    private Material runtimeMaterial;
    private Color pulseColor;
    private float elapsed;
    private float activeDuration;
    private bool playing;

    // Creates one reusable ring without modifying the shared material asset.
    private void Awake()
    {
        polarity = GetComponent<PlayerPolarity>();
        TryGetComponent(out health);

        if (pulseMaterial == null)
        {
            Debug.LogError("Assign the polarity pulse material.", this);
            enabled = false;
            return;
        }

        runtimeMaterial = new(pulseMaterial)
        {
            mainTexture = Texture2D.whiteTexture
        };

        pulseObject = new GameObject("Polarity Switch Pulse");
        pulseObject.transform.SetParent(transform, false);
        ring = pulseObject.AddComponent<LineRenderer>();
        ring.sharedMaterial = runtimeMaterial;
        ring.useWorldSpace = true;
        ring.loop = true;
        ring.positionCount = Segments;
        ring.alignment = LineAlignment.View;
        ring.shadowCastingMode = ShadowCastingMode.Off;
        ring.receiveShadows = false;
        ring.enabled = false;
    }

    // Subscribes without playing an effect for the starting polarity.
    private void OnEnable()
    {
        polarity.PolarityChanged += HandlePolarityChanged;
        if (health != null) health.Defeated += HandleDefeated;
    }

    // Reuses the same ring for rapid switches, always showing the newest colour.
    private void HandlePolarityChanged(Polarity newPolarity)
    {
        if (ring == null || Time.timeScale == 0f ||
            (health != null && health.IsDefeated))
        {
            return;
        }

        pulseColor = newPolarity == Polarity.Positive ? positiveColor : negativeColor;
        elapsed = 0f;
        activeDuration = Mathf.Max(0.01f, duration);
        playing = true;
        ring.enabled = true;
        DrawRing(0f);
    }

    // Fades existing feedback during pause.
    private void LateUpdate()
    {
        if (!playing) return;
        elapsed += Time.unscaledDeltaTime;
        if (elapsed >= activeDuration)
        {
            Hide();
            return;
        }

        DrawRing(elapsed / activeDuration);
    }

    // Follows the player in a horizontal world space plane above the floor.
    private void DrawRing(float progress)
    {
        float expansion = 1f - (1f - progress) * (1f - progress);
        float radius = Mathf.Lerp(startRadius, endRadius, expansion);
        Vector3 centre = transform.position + Vector3.up * heightOffset;

        for (int i = 0; i < Segments; i++)
        {
            float angle = 2f * Mathf.PI * i / Segments;
            points[i] = centre + new Vector3(
                Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }

        ring.SetPositions(points);
        ring.widthMultiplier = lineWidth * Mathf.Lerp(1f, 0.4f, progress);
        Color faded = pulseColor;
        faded.a = opacity * (1f - progress);
        ring.startColor = faded;
        ring.endColor = faded;
    }

    // Defeat cancels the pulse instead of leaving it beneath the result panel.
    private void HandleDefeated()
    {
        Hide();
    }

    private void Hide()
    {
        playing = false;
        if (ring != null) ring.enabled = false;
    }

    // Prevents duplicate listeners and stale visuals after reactivation.
    private void OnDisable()
    {
        if (polarity != null) polarity.PolarityChanged -= HandlePolarityChanged;
        if (health != null) health.Defeated -= HandleDefeated;
        Hide();
    }

    // Releases the runtime objects when the scene or this component is removed.
    private void OnDestroy()
    {
        if (pulseObject != null) Destroy(pulseObject);
        if (runtimeMaterial != null) Destroy(runtimeMaterial);
    }
}
