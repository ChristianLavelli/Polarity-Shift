using UnityEngine;

// Owns a persistent 2D menu audio so button clicks can finish across scene changes.
[DefaultExecutionOrder(-500)]
[DisallowMultipleComponent]
public class UISoundPlayer : MonoBehaviour
{
    public static UISoundPlayer Instance { get; private set; }

    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip clickClip;
    [SerializeField, Range(0f, 1f)] private float hoverVolume = 0.25f;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 0.55f;
    [SerializeField, Min(0f)] private float minimumHoverInterval = 0.05f;

    private AudioSource hoverSource;
    private AudioSource clickSource;
    private float nextHoverTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => Instance = null;

    // Each scene may contain the same prefab; the first player survives and rejects duplicates.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        hoverSource = CreateSource();
        clickSource = CreateSource();
    }

    // Creates independent hover and click channels without adding another AudioListener.
    private AudioSource CreateSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = 1f;
        source.pitch = 1f;
        source.dopplerLevel = 0f;
        source.ignoreListenerPause = true;
        return source;
    }

    // Limits rapid hover chatter and avoids covering a confirmation with a new hover.
    public void PlayHover()
    {
        if (hoverClip == null || hoverVolume <= 0f || hoverSource == null ||
            Time.unscaledTime < nextHoverTime ||
            (clickSource != null && clickSource.isPlaying)) return;

        nextHoverTime = Time.unscaledTime + minimumHoverInterval;
        hoverSource.Stop();
        hoverSource.PlayOneShot(hoverClip, hoverVolume);
    }

    // Called by Button.onClick, which has already accepted the user's click or Submit.
    public void PlayClick()
    {
        if (clickClip == null || clickVolume <= 0f || clickSource == null) return;
        if (hoverSource != null) hoverSource.Stop();
        nextHoverTime = Time.unscaledTime + minimumHoverInterval;
        clickSource.PlayOneShot(clickClip, clickVolume);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}