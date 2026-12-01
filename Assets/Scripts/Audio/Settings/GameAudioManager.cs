using System;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

// Keeps the saved music settings intact while fading both music channels out in Intro.
[DefaultExecutionOrder(-1000)]
[DisallowMultipleComponent]
public class GameAudioManager : MonoBehaviour
{
    public static GameAudioManager Instance { get; private set; }
    [SerializeField] private AudioClip[] tracks = new AudioClip[5];
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string introSceneName = "Intro";
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField, Min(0.05f)] private float crossfadeDuration = 0.6f;
    [SerializeField, Range(0f, 1f)] private float defaultMusicVolume = 0.35f;
    private const string MenuKey = "PolarityShift.MenuTrack";
    private const string GameKey = "PolarityShift.GameplayTrack";
    private const string MusicKey = "PolarityShift.MusicVolume";
    private const string SfxKey = "PolarityShift.SfxVolume";
    private readonly AudioSource[] sources = new AudioSource[2];
    private readonly float[] gains = new float[2];
    private readonly float[] fromGains = new float[2];
    private int targetChannel = -1;
    private float fadeElapsed;
    private bool fading;
    private bool inMainMenu;
    private bool inIntro;
    private bool started;
    public int MenuTrack { get; private set; }
    public int GameplayTrack { get; private set; }
    public float MusicVolume { get; private set; }
    public float SfxVolume { get; private set; }
    public int TrackCount => tracks != null ? tracks.Length : 0;
    public event Action SettingsChanged;

    // Clears the singleton reference when entering Play Mode with domain reload disabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    // Rejects duplicate managers, restores saved audio settings and creates the two persistent music channels.
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        MenuTrack = ValidSavedIndex(PlayerPrefs.GetInt(MenuKey, 4));
        GameplayTrack = ValidSavedIndex(PlayerPrefs.GetInt(GameKey, 2));
        MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, defaultMusicVolume));
        SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1f));
        for (int i = 0; i < sources.Length; i++)
        {
            sources[i] = gameObject.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
            sources[i].loop = true;
            sources[i].spatialBlend = 0f;
            sources[i].ignoreListenerPause = true;
            sources[i].outputAudioMixerGroup = musicGroup;
            sources[i].volume = 0f;
        }
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Applies the mixer volumes after the initialization and selects the audio for the active scene.
    private void Start()
    {
        if (Instance != this) return;
        started = true;
        ApplyVolumes();
        ApplyScene(SceneManager.GetActiveScene());
    }

    // Checks whether the requested track index points to an assigned audio clip.
    public bool HasTrack(int index) => tracks != null && index >= 0 && index < tracks.Length && tracks[index] != null;

    // Provides a track label for the Audio panel, with a fallback for missing clips.
    public string TrackName(int index) => HasTrack(index) ? tracks[index].name : "Missing track";

    // Keeps a valid saved selection or falls back to the first assigned track.
    private int ValidSavedIndex(int index)
    {
        if (HasTrack(index)) return index;
        for (int i = 0; i < TrackCount; i++) if (HasTrack(i)) return i;
        return 0;
    }

    // Saves the menu track selection and changes the playback immediately when the menu is active.
    public void SetMenuTrack(int index)
    {
        if (!HasTrack(index) || MenuTrack == index) return;
        MenuTrack = index;
        PlayerPrefs.SetInt(MenuKey, index);
        if (inMainMenu && !inIntro) RequestTrack(index);
        SettingsChanged?.Invoke();
    }

    // Saves the gameplay track selection and changes the playback only in the gameplay scenes.
    public void SetGameplayTrack(int index)
    {
        if (!HasTrack(index) || GameplayTrack == index) return;
        GameplayTrack = index;
        PlayerPrefs.SetInt(GameKey, index);
        if (!inMainMenu && !inIntro) RequestTrack(index);
        SettingsChanged?.Invoke();
    }

    // Stores the music slider value, applies it when initialized and refreshes the settings views.
    public void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicKey, MusicVolume);
        if (started) ApplyVolumes();
        SettingsChanged?.Invoke();
    }

    // Stores the Sound Effects slider value, applies it when initialized and refreshes the settings views.
    public void SetSfxVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxKey, SfxVolume);
        if (started) ApplyVolumes();
        SettingsChanged?.Invoke();
    }

    // Converts a linear slider value to mixer decibels, using the silence floor for zero.
    private static float ToDecibels(float value) => value <= 0f ? -80f : Mathf.Log10(Mathf.Max(0.0001f, value)) * 20f;

    // Applies the saved Music and Sound Effects mixer levels and mutes music at zero volume.
    private void ApplyVolumes()
    {
        if (mixer != null)
        {
            mixer.SetFloat("MusicVolume", ToDecibels(MusicVolume));
            mixer.SetFloat("SfxVolume", ToDecibels(SfxVolume));
        }
        for (int i = 0; i < sources.Length; i++) sources[i].mute = MusicVolume <= 0f;
    }

    // Updates music only after a single scene load and after this manager has started.
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && started) ApplyScene(scene);
    }

    // Fades music out for the introduction or selects the saved track for the menu or gameplay.
    private void ApplyScene(Scene scene)
    {
        inMainMenu = scene.name == mainMenuSceneName;
        inIntro = scene.name == introSceneName;
        if (inIntro)
        {
            targetChannel = -1;
            BeginFade();
        }
        else RequestTrack(inMainMenu ? MenuTrack : GameplayTrack);
    }

    // Reuses a playing track when possible and prepares the quieter channel for a different clip.
    private void RequestTrack(int index)
    {
        if (!HasTrack(index)) return;
        AudioClip clip = tracks[index];
        if (targetChannel >= 0 && sources[targetChannel].clip == clip) return;
        int channel = -1;
        for (int i = 0; i < sources.Length; i++)
            if (sources[i].clip == clip && sources[i].isPlaying) channel = i;
        if (channel < 0)
        {
            channel = gains[0] <= gains[1] ? 0 : 1;
            sources[channel].Stop();
            sources[channel].clip = clip;
            gains[channel] = 0f;
            sources[channel].volume = 0f;
            sources[channel].Play();
        }
        targetChannel = channel;
        BeginFade();
    }

    // Captures the current channel gains so a new crossfade starts from the audible mix.
    private void BeginFade()
    {
        for (int i = 0; i < gains.Length; i++) fromGains[i] = gains[i];
        fadeElapsed = 0f;
        fading = true;
    }

    // Advances music crossfades with unscaled time and stops channels once they have faded out.
    private void Update()
    {
        if (Instance != this || !fading) return;
        fadeElapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(fadeElapsed / Mathf.Max(0.05f, crossfadeDuration));
        for (int i = 0; i < sources.Length; i++)
        {
            gains[i] = Mathf.Lerp(fromGains[i], i == targetChannel ? 1f : 0f, t);
            sources[i].volume = gains[i];
        }
        if (t < 1f) return;
        fading = false;
        for (int i = 0; i < sources.Length; i++) if (i != targetChannel) sources[i].Stop();
    }

    // Writes the current audio preferences to persistent storage.
    public void SavePreferences() => PlayerPrefs.Save();

    // Saves the audio settings when the application is suspended.
    private void OnApplicationPause(bool paused)
    {
        if (paused && Instance == this) SavePreferences();
    }

    // Saves the audio settings before the owning manager exits.
    private void OnApplicationQuit()
    {
        if (Instance == this) SavePreferences();
    }

    // Removes the scene load subscription and singleton reference when the owning manager is destroyed.
    private void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }
}