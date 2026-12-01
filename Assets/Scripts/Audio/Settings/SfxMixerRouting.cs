using UnityEngine;
using UnityEngine.Audio;

// Routes the existing sound channels without changing their individual volumes.
[DisallowMultipleComponent]
public class SfxMixerRouting : MonoBehaviour
{
    [SerializeField] private AudioMixerGroup sfxGroup;
    private bool started;

    // Existing sound players create their AudioSources during Awake.
    private void Start()
    {
        started = true;
        RouteSources();
    }

    private void OnEnable()
    {
        if (started) RouteSources();
    }

    private void RouteSources()
    {
        if (sfxGroup == null) return;
        foreach (AudioSource source in GetComponentsInChildren<AudioSource>(true))
            source.outputAudioMixerGroup = sfxGroup;
    }
}
