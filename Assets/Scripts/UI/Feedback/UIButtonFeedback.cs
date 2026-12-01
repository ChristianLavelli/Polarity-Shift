using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Adds a subtle scale feedback without changing the Button's colours or click action.
[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class UIButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
{
    [SerializeField] private RectTransform visualTarget;
    [SerializeField, Min(1f)] private float highlightedScale = 1.04f;
    [SerializeField, Range(0.8f, 1f)] private float pressedScale = 0.97f;
    [SerializeField, Min(0.01f)] private float hoverDuration = 0.1f;
    [SerializeField, Min(0.01f)] private float pressDuration = 0.06f;

    private Button button;
    private Vector3 originalScale;
    private Vector3 startScale;
    private float targetFactor = 1f;
    private float elapsed;
    private float duration;
    private float submitUntil;
    private bool hovered;
    private bool selected;
    private bool pressed;

    // Captures the authored scale, so a non unit button scale is also preserved.
    private void Awake()
    {
        button = GetComponent<Button>();
        if (visualTarget == null) visualTarget = transform as RectTransform;
        if (visualTarget != null) originalScale = visualTarget.localScale;
        startScale = originalScale;
        duration = hoverDuration;
    }

    private void OnEnable()
    {
        selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
    }

    // Uses real time so feedback also works on paused and completed encounters.
    private void Update()
    {
        if (visualTarget == null) return;
        bool available = button.isActiveAndEnabled && button.IsInteractable();
        float next = !available ? 1f :
            (pressed || Time.unscaledTime < submitUntil) ? pressedScale :
            (hovered || selected) ? highlightedScale : 1f;

        if (!Mathf.Approximately(next, targetFactor))
        {
            targetFactor = next;
            startScale = visualTarget.localScale;
            elapsed = 0f;
            duration = Mathf.Approximately(next, pressedScale) ? pressDuration : hoverDuration;
        }
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
        visualTarget.localScale = Vector3.LerpUnclamped(startScale, originalScale * targetFactor,
            Mathf.SmoothStep(0f, 1f, t));
    }

    public void OnPointerEnter(PointerEventData data) => hovered = true;
    public void OnPointerExit(PointerEventData data) { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left && button.IsInteractable()) pressed = true;
    }
    public void OnPointerUp(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left) pressed = false;
    }
    public void OnSelect(BaseEventData data) => selected = true;
    public void OnDeselect(BaseEventData data) { selected = false; pressed = false; submitUntil = 0f; }

    // Provides a short press pulse for keyboard and controller Submit, without invoking a click twice.
    public void OnSubmit(BaseEventData data)
    {
        if (button.IsInteractable()) submitUntil = Time.unscaledTime + pressDuration + 0.04f;
    }

    // Prevents a disabled or reopened panel from keeping a button enlarged or pressed.
    private void OnDisable()
    {
        hovered = selected = pressed = false;
        submitUntil = 0f;
        targetFactor = 1f;
        elapsed = 0f;
        duration = hoverDuration;
        startScale = originalScale;
        if (visualTarget != null) visualTarget.localScale = originalScale;
    }
}