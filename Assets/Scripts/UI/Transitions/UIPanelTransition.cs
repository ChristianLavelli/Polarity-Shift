using System;
using System.Collections;
using UnityEngine;

// Fades an entire panel while scaling only its card, independently of gameplay time.
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasGroup))]
public class UIPanelTransition : MonoBehaviour
{
    [SerializeField] private RectTransform visualRoot;
    [SerializeField, Min(0.01f)] private float showDuration = 0.18f;
    [SerializeField, Min(0.01f)] private float hideDuration = 0.12f;
    [SerializeField, Range(0.9f, 1f)] private float hiddenScale = 0.98f;

    private CanvasGroup group;
    private Vector3 originalScale;
    private Coroutine animationRoutine;
    private bool initialized;

    // Controllers can resolve this on inactive panels without adding Inspector references.
    public static UIPanelTransition For(GameObject panel)
    {
        if (panel == null) return null;
        UIPanelTransition transition = panel.GetComponent<UIPanelTransition>();
        return transition != null ? transition : panel.AddComponent<UIPanelTransition>();
    }

    private void Awake() => Initialize();

    private void Initialize()
    {
        if (initialized) return;
        group = GetComponent<CanvasGroup>();
        if (visualRoot == null)
        {
            Transform card = transform.Find("Card");
            if (card == null) card = transform.Find("ControlsCard");
            visualRoot = (card != null ? card : transform) as RectTransform;
        }
        if (visualRoot != null) originalScale = visualRoot.localScale;
        initialized = true;
    }

    // Supports reversing a fade without jumping back to zero opacity.
    public void Show(Action completed = null)
    {
        Initialize();
        StopAnimation();
        if (!gameObject.activeSelf)
        {
            group.alpha = 0f;
            if (visualRoot != null) visualRoot.localScale = originalScale * hiddenScale;
        }
        gameObject.SetActive(true);
        group.interactable = false;
        group.blocksRaycasts = true;
        animationRoutine = StartCoroutine(Animate(true, completed));
    }

    // Leaves raycast blocking in place until the fading panel has disappeared.
    public void Hide(Action completed = null)
    {
        Initialize();
        StopAnimation();
        if (!gameObject.activeInHierarchy)
        {
            HideImmediate();
            completed?.Invoke();
            return;
        }
        group.interactable = false;
        group.blocksRaycasts = true;
        animationRoutine = StartCoroutine(Animate(false, completed));
    }

    // Initializes the hidden panels without playing an unwanted startup animation.
    public void HideImmediate()
    {
        Initialize();
        StopAnimation();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        if (visualRoot != null) visualRoot.localScale = originalScale * hiddenScale;
        gameObject.SetActive(false);
    }

    private IEnumerator Animate(bool showing, Action completed)
    {
        float fromAlpha = group.alpha;
        float toAlpha = showing ? 1f : 0f;
        Vector3 fromScale = visualRoot != null ? visualRoot.localScale : Vector3.one;
        Vector3 toScale = originalScale * (showing ? 1f : hiddenScale);
        float duration = Mathf.Max(0.01f, showing ? showDuration : hideDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            group.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
            if (visualRoot != null) visualRoot.localScale = Vector3.LerpUnclamped(fromScale, toScale, t);
            yield return null;
        }

        group.alpha = toAlpha;
        if (visualRoot != null) visualRoot.localScale = toScale;
        group.interactable = showing;
        group.blocksRaycasts = showing;
        animationRoutine = null;
        if (!showing) gameObject.SetActive(false);
        completed?.Invoke();
    }

    private void StopAnimation()
    {
        if (animationRoutine == null) return;
        StopCoroutine(animationRoutine);
        animationRoutine = null;
    }

    // Cancels stale completion callbacks if the panel is disabled externally.
    private void OnDisable()
    {
        StopAnimation();
        if (group == null) return;
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }
}