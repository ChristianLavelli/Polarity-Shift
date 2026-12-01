using UnityEngine;

// Reacts to the player's actions without owning shooting, input or polarity rules.
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerShooting), typeof(PlayerPolarity))]
public class PlayerSoundFeedback : MonoBehaviour
{
    [SerializeField] private AudioClip shotClip;
    [SerializeField] private AudioClip polarityChangeClip;
    [SerializeField, Range(0f, 1f)] private float shotVolume = 0.45f;
    [SerializeField, Range(0f, 1f)] private float polarityChangeVolume = 0.55f;

    private PlayerShooting shooting;
    private PlayerPolarity polarity;
    private AudioSource shotSource;
    private AudioSource polaritySource;
    private bool audioPaused;

    // Creates separate 2D channels, so switching polarity does not cut off a shot.
    private void Awake()
    {
        shooting = GetComponent<PlayerShooting>();
        polarity = GetComponent<PlayerPolarity>();
        shotSource = CreateSource();
        polaritySource = CreateSource();
    }

    private AudioSource CreateSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = 1f;
        source.pitch = 1f;
        source.dopplerLevel = 0f;
        source.ignoreListenerPause = false;
        return source;
    }

    // Subscribes only while this feedback component is enabled.
    private void OnEnable()
    {
        shooting.ShotFired += HandleShotFired;
        polarity.PolarityChanged += HandlePolarityChanged;
        SynchronizePause();
    }

    // Pauses the gameplay's audio independently of the persistent UI sound player.
    private void Update() => SynchronizePause();

    private void SynchronizePause()
    {
        bool shouldPause = Time.timeScale == 0f;
        if (shouldPause == audioPaused) return;
        audioPaused = shouldPause;

        if (audioPaused)
        {
            if (shotSource != null) shotSource.Pause();
            if (polaritySource != null) polaritySource.Pause();
        }
        else
        {
            // UnPause resumes existing one shots without starting fresh sounds.
            if (shotSource != null) shotSource.UnPause();
            if (polaritySource != null) polaritySource.UnPause();
        }
    }

    private void HandleShotFired() => Play(shotSource, shotClip, shotVolume);

    // Initial polarity assignment is silent; only the existing change event plays audio.
    private void HandlePolarityChanged(Polarity _) =>
        Play(polaritySource, polarityChangeClip, polarityChangeVolume);

    private void Play(AudioSource source, AudioClip clip, float volume)
    {
        // Handles a resume and action in the same frame, whichever component updates first.
        SynchronizePause();
        if (Time.timeScale == 0f || source == null || clip == null || volume <= 0f) return;
        source.PlayOneShot(clip, volume);
    }

    // Cleans up subscriptions and local audio on disable, defeat teardown or scene unload.
    private void OnDisable()
    {
        if (shooting != null) shooting.ShotFired -= HandleShotFired;
        if (polarity != null) polarity.PolarityChanged -= HandlePolarityChanged;
        if (shotSource != null) shotSource.Stop();
        if (polaritySource != null) polaritySource.Stop();
        audioPaused = false;
    }
}