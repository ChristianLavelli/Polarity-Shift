using UnityEngine;
using UnityEngine.SceneManagement;

// Keeps combat sounds alive after their character is disabled or destroyed.
[DefaultExecutionOrder(-500)]
public class CombatSoundPlayer : MonoBehaviour
{
    public static CombatSoundPlayer Instance { get; private set; }

    [Header("Nonfatal hits")]
    [SerializeField] private AudioClip playerDamageClip;
    [SerializeField, Range(0f, 1f)] private float playerDamageVolume = 0.65f;
    [SerializeField] private AudioClip enemyDamageClip;
    [SerializeField, Range(0f, 1f)] private float enemyDamageVolume = 0.4f;
    [SerializeField] private AudioClip blockedHitClip;
    [SerializeField, Range(0f, 1f)] private float blockedHitVolume = 0.3f;

    [Header("Defeat and victory")]
    [SerializeField] private AudioClip playerDefeatClip;
    [SerializeField, Range(0f, 1f)] private float playerDefeatVolume = 0.75f;
    [SerializeField] private AudioClip enemyDefeatClip;
    [SerializeField, Range(0f, 1f)] private float enemyDefeatVolume = 0.5f;
    [SerializeField] private AudioClip victoryClip;
    [SerializeField, Range(0f, 1f)] private float victoryVolume = 0.7f;

    private AudioSource hitSource;
    private AudioSource resultSource;
    private bool hitsPaused;

    // Clears the static reference when entering a new play session.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        Instance = null;
    }

    // Creates independent channels and discards duplicate scene instances.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        hitSource = CreateSource(false);
        resultSource = CreateSource(true);
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    // Uses a two dimensional sound without requiring a world space emitter.
    private AudioSource CreateSource(bool ignorePause)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        source.ignoreListenerPause = ignorePause;
        return source;
    }

    // Pauses ordinary hit tails with gameplay, including the result freeze.
    private void Update()
    {
        if (Instance == this)
        {
            SynchronizeHitPause();
        }
    }

    // Also runs before playback to handle the input and audio update ordering.
    private void SynchronizeHitPause()
    {
        bool paused = Time.timeScale == 0f;
        if (paused == hitsPaused) return;
        hitsPaused = paused;
        if (paused) hitSource.Pause();
        else hitSource.UnPause();
    }

    // Ignores the hit requests while paused; permits overlapping active impacts.
    private void PlayHit(AudioClip clip, float volume)
    {
        SynchronizeHitPause();
        if (!hitsPaused && clip != null && volume > 0f)
        {
            hitSource.PlayOneShot(clip, volume);
        }
    }

    // Result sounds continue even when the encounter has frozen gameplay.
    private void PlayResult(AudioClip clip, float volume)
    {
        if (clip != null && volume > 0f)
        {
            resultSource.PlayOneShot(clip, volume);
        }
    }

    public void PlayPlayerDamage() => PlayHit(playerDamageClip, playerDamageVolume);
    public void PlayEnemyDamage() => PlayHit(enemyDamageClip, enemyDamageVolume);
    public void PlayBlockedHit() => PlayHit(blockedHitClip, blockedHitVolume);
    public void PlayPlayerDefeat() => PlayResult(playerDefeatClip, playerDefeatVolume);
    public void PlayEnemyDefeat() => PlayResult(enemyDefeatClip, enemyDefeatVolume);
    public void PlayVictory() => PlayResult(victoryClip, victoryVolume);

    // Prevents the sound tails from carrying into a newly loaded level or menu.
    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        hitSource.Stop();
        resultSource.Stop();
        hitsPaused = false;
    }

    // Only the surviving owner releases its scene subscription and singleton.
    private void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        Instance = null;
    }
}
