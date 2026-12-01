using UnityEngine;
using UnityEngine.Audio;

// Observes the alarm state without changing the enemy awareness or its scaled countdown.
[DisallowMultipleComponent]
public class GeneralAlarmAudio : MonoBehaviour
{
    [SerializeField] private AudioClip alarmClip;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private EncounterController encounter;
    [SerializeField, Range(0f, 1f)] private float volume = 0.22f;
    private AudioSource source;

    // Creates a looping two dimensional alarm source routed through the Sound Effects mixer group.
    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.clip = alarmClip;
        source.outputAudioMixerGroup = sfxGroup;
        source.volume = volume;
    }

    // Follows the gameplay alarm state, pauses with the gameplay and stops during the loading or the encounter's results.
    private void Update()
    {
        bool ended = encounter != null && encounter.HasEnded;
        bool shouldPlay = GeneralAlarm.IsActive && !ended && !GameSceneLoader.IsLoading;
        if (!shouldPlay)
        {
            source.Stop();
            return;
        }
        // Preserves the playback position through a pause, without playing over menus.
        if (Time.timeScale <= 0f) source.Pause();
        else if (!source.isPlaying && alarmClip != null)
        {
            source.UnPause();
            if (!source.isPlaying) source.Play();
        }
    }

    // Stops the alarm immediately when this audio component is disabled.
    private void OnDisable()
    {
        if (source != null) source.Stop();
    }
}