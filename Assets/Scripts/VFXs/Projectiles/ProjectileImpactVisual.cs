using UnityEngine;
using UnityEngine.Rendering;

public enum ProjectileImpactKind
{
    Surface,
    Damage,
    Blocked
}
internal sealed class ProjectileImpactVisual
{
    private const int RingSegments = 32;
    private readonly GameObject root;
    private readonly ParticleSystem sparks;
    private readonly LineRenderer ring;
    private readonly Vector3[] ringPoints = new Vector3[RingSegments];
    private Vector3 position;
    private Color color;
    private float age;
    private float duration;
    private float scale;
    private bool showRing;

    public bool IsActive { get; private set; }

    // Configures the reusable rendering objects while they are inactive.
    internal ProjectileImpactVisual(
        Transform parent, Material sparkMaterial, Material ringMaterial, int index)
    {
        root = new GameObject("Impact " + index);
        root.SetActive(false);
        root.transform.SetParent(parent, false);
        sparks = root.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = sparks.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.startLifetime = 0.25f;
        main.startSpeed = 0f;
        main.startSize = 0.1f;
        main.maxParticles = 16;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.useUnscaledTime = true;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

        ParticleSystem.EmissionModule emission = sparks.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = sparks.shape;
        shape.enabled = false;
        ParticleSystem.ColorOverLifetimeModule fade = sparks.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        ParticleSystemRenderer renderer = sparks.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = sparkMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        // A separate child avoids adding two Renderer components to one object.
        GameObject ringObject = new("Blocked Pulse");
        ringObject.transform.SetParent(root.transform, false);
        ring = ringObject.AddComponent<LineRenderer>();
        ring.sharedMaterial = ringMaterial;
        ring.useWorldSpace = true;
        ring.loop = true;
        ring.positionCount = RingSegments;
        ring.alignment = LineAlignment.View;
        ring.shadowCastingMode = ShadowCastingMode.Off;
        ring.receiveShadows = false;
        ring.enabled = false;
    }

    // Restarts this entry, clearing all particles left by its previous use.
    internal void Play(
        Vector3 hitPosition, Vector3 hitNormal, Color hitColor,
        ProjectileImpactKind kind, float effectScale, Camera camera)
    {
        Hide();
        Vector3 normal = hitNormal.sqrMagnitude > 0.001f
            ? hitNormal.normalized : Vector3.up;
        position = hitPosition + normal * 0.03f;
        root.transform.position = position;
        color = hitColor;
        scale = Mathf.Max(0.1f, effectScale);
        age = 0f;
        showRing = kind == ProjectileImpactKind.Blocked;
        duration = showRing ? 0.28f : 0.24f;
        IsActive = true;
        root.SetActive(true);
        sparks.Play();
        int count = kind == ProjectileImpactKind.Damage ? 10 : showRing ? 3 : 4;

        for (int i = 0; i < count; i++)
        {
            Vector3 scatter = Random.onUnitSphere;
            if (Vector3.Dot(scatter, normal) < 0f) scatter = -scatter;
            float velocity = kind == ProjectileImpactKind.Damage ? 2.2f : 0.9f;
            ParticleSystem.EmitParams particle = new()
            {
                position = position,
                velocity = (normal * 0.4f + scatter) * (velocity * scale),
                startLifetime = duration * Random.Range(0.65f, 1f),
                startSize = (kind == ProjectileImpactKind.Damage ? 0.13f : 0.08f) * scale,
                startColor = Color.Lerp(color, Color.white, 0.3f)
            };
            sparks.Emit(particle, 1);
        }

        UpdateRing(camera);
    }

    // Returns the finished entries to an inactive state without destroying them.
    internal void Tick(float deltaTime, Camera camera)
    {
        if (!IsActive) return;
        age += deltaTime;
        if (age >= duration)
        {
            Hide();
            return;
        }
        UpdateRing(camera);
    }

    // Faces the expanding pulse towards the gameplay's camera for readability.
    private void UpdateRing(Camera camera)
    {
        ring.enabled = showRing;
        if (!showRing) return;
        float progress = Mathf.Clamp01(age / duration);
        float radius = Mathf.Lerp(0.07f, 0.38f, progress) * scale;
        Vector3 right = camera != null ? camera.transform.right : Vector3.right;
        Vector3 up = camera != null ? camera.transform.up : Vector3.up;

        for (int i = 0; i < RingSegments; i++)
        {
            float angle = 2f * Mathf.PI * i / RingSegments;
            ringPoints[i] = position +
                (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius;
        }

        ring.SetPositions(ringPoints);
        ring.widthMultiplier = Mathf.Lerp(0.045f, 0.015f, progress) * scale;
        Color faded = color;
        faded.a = 1f - progress;
        ring.startColor = faded;
        ring.endColor = faded;
    }

    internal void Hide()
    {
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ring.enabled = false;
        root.SetActive(false);
        IsActive = false;
    }
}
