using UnityEngine;
using UnityEngine.Rendering;

// Plays a smoke puff on defeat and intermittent sparks from the remaining wreck.
[RequireComponent(typeof(EnemyPolarityHealth))]
public class EnemyDefeatParticles : MonoBehaviour
{
    [SerializeField] private Transform effectOrigin;
    [SerializeField] private Material smokeMaterial;
    [SerializeField] private Material sparkMaterial;
    [SerializeField, Min(0.1f)] private float effectScale = 1f;
    [SerializeField, Min(0.2f)] private float sparkInterval = 1.25f;

    private EnemyPolarityHealth health;
    private ParticleSystem smoke;
    private ParticleSystem sparks;
    private Material runtimeSmokeMaterial;
    private Material runtimeSparkMaterial;
    private Texture2D particleTexture;
    private bool defeated;
    private float nextSpark;

    // Creates private rendering resources without changing material assets.
    private void Awake()
    {
        health = GetComponent<EnemyPolarityHealth>();

        if (smokeMaterial == null || sparkMaterial == null)
        {
            Debug.LogError("Assign the defeat smoke and spark materials.", this);
            enabled = false;
            return;
        }

        particleTexture = CreateTexture();

        runtimeSmokeMaterial = new(smokeMaterial)
        {
            mainTexture = particleTexture
        };

        runtimeSparkMaterial = new(sparkMaterial)
        {
            mainTexture = particleTexture
        };

        smoke = CreateEmitter("Defeat Smoke", runtimeSmokeMaterial, true);
        sparks = CreateEmitter("Wreck Sparks", runtimeSparkMaterial, false);
    }

    private void OnEnable()
    {
        health.Defeated += HandleDefeated;
    }

    // Creates a bounded emitter controlled only by explicit bursts.
    private ParticleSystem CreateEmitter(
        string objectName, Material material, bool isSmoke)
    {
        GameObject child = new(objectName);
        child.SetActive(false);
        child.transform.SetParent(transform, false);

        ParticleSystem system = child.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 2f;
        main.startSpeed = 0f;
        main.maxParticles = 24;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.useUnscaledTime = true;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = system.shape;
        shape.enabled = false;

        ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
        fade.enabled = true;

        Gradient gradient = new();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });

        fade.color = gradient;

        ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            AnimationCurve.Linear(0f, 1f, 1f, isSmoke ? 1.8f : 0f));

        ParticleSystemRenderer renderer =
            system.GetComponent<ParticleSystemRenderer>();

        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        child.SetActive(true);
        return system;
    }

    // Starts smoke and the first electrical burst once.
    private void HandleDefeated(EnemyPolarityHealth enemy)
    {
        if (defeated)
        {
            return;
        }

        defeated = true;
        smoke.Play();

        for (int i = 0; i < 8; i++)
        {
            ParticleSystem.EmitParams particle = new()
            {
                position = Origin + Random.insideUnitSphere * (0.12f * effectScale),
                velocity = Vector3.up * (0.35f * effectScale) +
                    Random.insideUnitSphere * (0.12f * effectScale),
                startLifetime = Random.Range(0.8f, 1.2f),
                startSize = Random.Range(0.3f, 0.5f) * effectScale,
                startColor = new Color(0.35f, 0.38f, 0.42f, 0.5f)
            };

            smoke.Emit(particle, 1);
        }

        EmitSparks();
    }

    private Vector3 Origin =>
        effectOrigin != null
            ? effectOrigin.position
            : transform.position + Vector3.up * 0.4f;

    // Keeps occasional sparks visible behind pause and result panels too.
    private void Update()
    {
        if (!defeated)
        {
            return;
        }

        nextSpark -= Time.unscaledDeltaTime;

        if (nextSpark <= 0f)
        {
            EmitSparks();
        }
    }

    // Uses the current origin so sparks follow the drone while it falls.
    private void EmitSparks()
    {
        nextSpark = sparkInterval * Random.Range(0.75f, 1.25f);

        if (!sparks.isPlaying)
        {
            sparks.Play();
        }

        for (int i = 0; i < 5; i++)
        {
            Vector3 scatter = Random.onUnitSphere;
            scatter.y = Mathf.Abs(scatter.y);

            ParticleSystem.EmitParams particle = new()
            {
                position = Origin,
                velocity = scatter * (1.5f * effectScale),
                startLifetime = Random.Range(0.15f, 0.3f),
                startSize = Random.Range(0.05f, 0.09f) * effectScale,
                startColor = new Color(1f, 0.82f, 0.5f, 1f)
            };

            sparks.Emit(particle, 1);
        }
    }

    // Generates soft circular particles instead of opaque squares.
    private static Texture2D CreateTexture()
    {
        const int size = 32;

        Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
        {
            name = "Runtime Enemy Defeat Particle",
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
                    255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.Defeated -= HandleDefeated;
        }

        if (smoke != null)
        {
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (sparks != null)
        {
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    // Releases generated objects and assets when leaving the scene.
    private void OnDestroy()
    {
        if (smoke != null) Destroy(smoke.gameObject);
        if (sparks != null) Destroy(sparks.gameObject);
        if (runtimeSmokeMaterial != null) Destroy(runtimeSmokeMaterial);
        if (runtimeSparkMaterial != null) Destroy(runtimeSparkMaterial);
        if (particleTexture != null) Destroy(particleTexture);
    }
}