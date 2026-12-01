using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Adds audio alongside UIButtonFeedback without changing its scale or colour logic.
[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler
{
    private Button button;
    private bool hovered;
    private bool CanHover => button != null && button.isActiveAndEnabled && button.IsInteractable();

    private void Awake() => button = GetComponent<Button>();

    // One listener handles both pointer clicks, as well as keyboard and controller Submit.
    private void OnEnable()
    {
        hovered = false;
        button.onClick.AddListener(PlayClick);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hovered) return;
        hovered = true;
        if (CanHover && UISoundPlayer.Instance != null) UISoundPlayer.Instance.PlayHover();
    }

    public void OnPointerExit(PointerEventData eventData) => hovered = false;

    // AxisEventData identifies directional UI navigation; automatic selection stays silent.
    public void OnSelect(BaseEventData eventData)
    {
        if (eventData is AxisEventData && !hovered && CanHover && UISoundPlayer.Instance != null)
            UISoundPlayer.Instance.PlayHover();
    }

    private void PlayClick()
    {
        if (UISoundPlayer.Instance != null) UISoundPlayer.Instance.PlayClick();
    }

    private void OnDisable()
    {
        if (button != null) button.onClick.RemoveListener(PlayClick);
        hovered = false;
    }
}