using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Directs a visual only actor and one camera; the gameplay components stay disabled.
public class IntroCinematic : MonoBehaviour
{
    [Header("Actor and capsule")]
    [SerializeField] private Transform actor;
    [SerializeField] private Animator actorAnimator;
    [SerializeField] private GameObject capsuleIntact;
    [SerializeField] private GameObject capsuleBroken;
    [SerializeField] private Transform capsuleFocus;
    [SerializeField] private Transform capsuleExit;
    [SerializeField] private Transform lookAroundPoint;
    [SerializeField] private Transform terminalStandPoint;
    [Header("Camera markers")]
    [SerializeField] private Camera cinematicCamera;
    [SerializeField] private Transform capsuleCameraStart;
    [SerializeField] private Transform capsuleCameraEnd;
    [SerializeField] private Transform lookAroundCamera;
    [SerializeField] private Transform terminalCamera;
    [Header("UI")]
    [SerializeField] private CanvasGroup blackFade;
    [SerializeField] private TMP_Text skipLabel;
    [SerializeField] private Image skipProgress;
    [SerializeField, Min(0.1f)] private float skipHoldDuration = 1f;
    [SerializeField] private string fallbackDestination = "Level01";
    [Header("Sound and effects")]
    [SerializeField] private AudioClip alarmClip;
    [SerializeField] private AudioClip breakClip;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField, Range(0f, 1f)] private float alarmVolume = 0.22f;
    [SerializeField] private ParticleSystem capsuleMist;
    [SerializeField] private Light warningLight;
    [Header("Timing (seconds)")]
    [SerializeField, Min(0.1f)] private float orbitDuration = 5f;
    [SerializeField, Min(0.1f)] private float alarmLeadDuration = 2f;
    [SerializeField, Min(0.1f)] private float exitDuration = 1.2f;
    [SerializeField, Min(0.1f)] private float approachLookDuration = 1.2f;
    [SerializeField, Min(0.1f)] private float lookDuration = 4.47f;
    [SerializeField, Min(0.1f)] private float approachTerminalDuration = 2f;
    [SerializeField, Min(0.1f)] private float typingDuration = 3.5f;
    [SerializeField, Min(0.1f)] private float fadeDuration = 0.7f;
    private static readonly int IdleHash = Animator.StringToHash("Base Layer.Idle");
    private static readonly int RunHash = Animator.StringToHash("Base Layer.Run");
    private static readonly int LookAroundHash = Animator.StringToHash("Base Layer.LookAround");
    private static readonly int TypingHash = Animator.StringToHash("Typing.Typing");
    private AudioSource alarmSource;
    private AudioSource effectSource;
    private Coroutine sequence;
    private int typingLayer;
    private float holdTime;
    private float lightIntensity;
    private bool lightWasEnabled;
    private bool finishing;
    private bool ready;
    private bool focused;
    private float Step => focused ? Time.unscaledDeltaTime : 0f;

    // Creates the cinematic audio sources and remembers the optional warning light settings.
    private void Awake()
    {
        focused = Application.isFocused;
        alarmSource = NewSource(true, alarmVolume);
        alarmSource.clip = alarmClip;
        effectSource = NewSource(false, 0.45f);
        if (warningLight != null)
        {
            lightIntensity = warningLight.intensity;
            lightWasEnabled = warningLight.enabled;
            warningLight.enabled = false;
        }
    }

    // Creates a two dimensional sound source with the requested loop, volume and mixer routing.
    private AudioSource NewSource(bool loop, float volume)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        source.outputAudioMixerGroup = sfxGroup;
        source.volume = volume;
        return source;
    }

    // Validates the scene references and Animator states before initializing the actor, UI and sequence.
    private void Start()
    {
        if (actor == null || actorAnimator == null || cinematicCamera == null ||
            capsuleIntact == null || capsuleBroken == null || capsuleFocus == null ||
            capsuleExit == null || lookAroundPoint == null || terminalStandPoint == null ||
            capsuleCameraStart == null || capsuleCameraEnd == null ||
            lookAroundCamera == null || terminalCamera == null || blackFade == null ||
            skipLabel == null || skipProgress == null)
        {
            Debug.LogError("Assign all actor, capsule, marker, camera and UI references on IntroCinematic.", this);
            GameSceneLoader.ShowCursor();
            enabled = false;
            return;
        }
        typingLayer = actorAnimator.GetLayerIndex("Typing");
        if (typingLayer < 0 || !actorAnimator.HasState(0, IdleHash) ||
            !actorAnimator.HasState(0, RunHash) ||
            !actorAnimator.HasState(0, LookAroundHash) ||
            (typingLayer >= 0 && !actorAnimator.HasState(typingLayer, TypingHash)))
        {
            Debug.LogError("Intro Animator needs Base Layer Idle, Run, LookAround and a Typing layer.", this);
            enabled = false;
            return;
        }
        actorAnimator.applyRootMotion = false;
        actorAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
        actorAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        actorAnimator.SetLayerWeight(typingLayer, 0f);
        capsuleIntact.SetActive(true);
        capsuleBroken.SetActive(false);
        blackFade.alpha = 1f;
        blackFade.blocksRaycasts = false;
        blackFade.interactable = false;
        skipLabel.text = "Hold Space to skip";
        skipProgress.fillAmount = 0f;
        ready = true;
        Cursor.visible = false;
        sequence = StartCoroutine(PlaySequence());
    }

    // Updates the hold to skip indicator and pulses the warning light while the sequence is active.
    private void Update()
    {
        if (!ready || finishing || GameSceneLoader.IsLoading) return;
        bool held = focused && Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
        holdTime = held ? holdTime + Step : 0f;
        skipProgress.fillAmount = Mathf.Clamp01(holdTime / Mathf.Max(0.1f, skipHoldDuration));
        if (holdTime >= skipHoldDuration)
        {
            if (sequence != null) StopCoroutine(sequence);
            sequence = StartCoroutine(Finish());
        }
        if (warningLight != null && warningLight.enabled)
            warningLight.intensity = lightIntensity * (0.35f + 0.65f * Mathf.PingPong(Time.unscaledTime * 2f, 1f));
    }

    // Plays the capsule orbit, alarm, escape, look around and terminal interaction in order.
    private IEnumerator PlaySequence()
    {
        SetCamera(capsuleCameraStart);
        PlayBase(IdleHash);
        yield return Fade(0f);
        Vector3 startOffset = capsuleCameraStart.position - capsuleFocus.position;
        Vector3 endOffset = capsuleCameraEnd.position - capsuleFocus.position;
        float elapsed = 0f;
        // A partial arc keeps the camera directed at the capsule throughout the opening.
        while (elapsed < orbitDuration)
        {
            elapsed += Step;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.1f, orbitDuration)));
            cinematicCamera.transform.position = capsuleFocus.position + Vector3.Slerp(startOffset, endOffset, t);
            cinematicCamera.transform.LookAt(capsuleFocus.position);
            yield return null;
        }
        if (alarmClip != null) alarmSource.Play();
        if (warningLight != null) warningLight.enabled = true;
        yield return Wait(alarmLeadDuration);
        capsuleIntact.SetActive(false);
        capsuleBroken.SetActive(true);
        if (capsuleMist != null) capsuleMist.Play(true);
        if (breakClip != null) effectSource.PlayOneShot(breakClip);
        PlayBase(RunHash);
        yield return MoveActor(capsuleExit, exitDuration);
        SetCamera(lookAroundCamera);
        yield return MoveActor(lookAroundPoint, approachLookDuration);
        yield return TurnActor(lookAroundPoint.rotation, 0.25f);
        PlayBase(LookAroundHash);
        yield return Wait(lookDuration);
        PlayBase(RunHash);
        yield return MoveActor(terminalStandPoint, approachTerminalDuration);
        PlayBase(IdleHash);
        yield return TurnActor(terminalStandPoint.rotation, 0.3f);
        SetCamera(terminalCamera);
        actorAnimator.Play(TypingHash, typingLayer, 0f);
        float blend = 0f;
        while (blend < 0.3f)
        {
            blend += Step;
            actorAnimator.SetLayerWeight(typingLayer, Mathf.Clamp01(blend / 0.3f));
            yield return null;
        }
        yield return Wait(typingDuration);
        yield return Finish();
    }

    // Blends the base Animator layer into the requested state using its cached hash.
    private void PlayBase(int stateHash) => actorAnimator.CrossFadeInFixedTime(stateHash, 0.15f, 0, 0f);

    // Places and rotates the cinematic camera at one of the prepared shot markers.
    private void SetCamera(Transform marker) => cinematicCamera.transform.SetPositionAndRotation(marker.position, marker.rotation);

    // Moves the actor along a straight segment while turning it towards the direction of travel.
    private IEnumerator MoveActor(Transform destination, float duration)
    {
        Vector3 start = actor.position;
        Vector3 direction = Vector3.ProjectOnPlane(destination.position - start, Vector3.up);
        Quaternion rotation = direction.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(direction) : actor.rotation;
        Quaternion original = actor.rotation;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Step;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));
            actor.SetPositionAndRotation(
                Vector3.Lerp(start, destination.position, t),
                Quaternion.Slerp(original, rotation, Mathf.Clamp01(elapsed / 0.25f)));
            yield return null;
        }
        actor.position = destination.position;
    }

    // Turns the stationary actor smoothly towards the orientation stored by a scene marker.
    private IEnumerator TurnActor(Quaternion target, float duration)
    {
        Quaternion start = actor.rotation;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Step;
            actor.rotation = Quaternion.Slerp(start, target, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
    }

    // Waits for a cinematic interval using unscaled time while the application has focus.
    private IEnumerator Wait(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration) { elapsed += Step; yield return null; }
    }

    // Blends the full screen black overlay to the requested opacity.
    private IEnumerator Fade(float target)
    {
        float start = blackFade.alpha;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Step;
            blackFade.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / Mathf.Max(0.1f, fadeDuration)));
            yield return null;
        }
        blackFade.alpha = target;
    }

    // Fades the picture and alarm before navigating, or restores a retry prompt if loading fails.
    private IEnumerator Finish()
    {
        finishing = true;
        skipLabel.text = "";
        skipProgress.fillAmount = 0f;
        float initialVolume = alarmSource.volume;
        // Fades the alarm with the picture, without modifying the saved SFX volume.
        float elapsed = 0f;
        float initialAlpha = blackFade.alpha;
        while (elapsed < fadeDuration)
        {
            elapsed += Step;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, fadeDuration));
            blackFade.alpha = Mathf.Lerp(initialAlpha, 1f, t);
            alarmSource.volume = Mathf.Lerp(initialVolume, 0f, t);
            yield return null;
        }
        blackFade.alpha = 1f;
        alarmSource.Stop();
        effectSource.Stop();
        if (IntroPlayback.Finish(fallbackDestination)) yield break;

        yield return Fade(0f);
        skipLabel.text = "Scene could not load. Hold Space to retry";
        holdTime = 0f;
        finishing = false;
    }

    // Resets the skip input and pauses or resumes the alarm when the application focus changes.
    private void OnApplicationFocus(bool hasFocus)
    {
        focused = hasFocus;
        holdTime = 0f;
        if (ready) Cursor.visible = !hasFocus;
        if (alarmSource != null)
        {
            if (!hasFocus) alarmSource.Pause();
            else alarmSource.UnPause();
        }
    }

    // Stops the sequence and sounds, restores the warning light and makes the cursor visible.
    private void OnDisable()
    {
        StopAllCoroutines();
        if (alarmSource != null) alarmSource.Stop();
        if (effectSource != null) effectSource.Stop();
        if (warningLight != null)
        {
            warningLight.intensity = lightIntensity;
            warningLight.enabled = lightWasEnabled;
        }
        GameSceneLoader.ShowCursor();
    }
}