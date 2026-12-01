using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Replaces the pointer with the UI crosshair (only during gameplay).
[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class GameplayCrosshair : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private EncounterController encounter;
    [SerializeField] private PauseMenuView pauseMenu;

    private RectTransform rect;
    private Canvas canvas;
    private CanvasGroup group;

    // Keeps all four ticks decorative so they cannot intercept the UI's interactions.
    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        group = GetComponent<CanvasGroup>();
        Canvas parentCanvas = GetComponentInParent<Canvas>();
        canvas = parentCanvas != null ? parentCanvas.rootCanvas : null;

        foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        group.interactable = false;
        group.blocksRaycasts = false;
        SetVisible(false);
    }

    // IsPaused remains true throughout the Resume fade in the existing pause view.
    private bool CanShowCrosshair()
    {
        return Application.isFocused && Mouse.current != null &&
            playerHealth != null && !playerHealth.IsDefeated &&
            encounter != null && !encounter.HasEnded &&
            pauseMenu != null && !pauseMenu.IsPaused &&
            !GameSceneLoader.IsLoading && Time.timeScale > 0f &&
            canvas != null && canvas.isActiveAndEnabled &&
            canvas.renderMode != RenderMode.WorldSpace;
    }

    // Converts the screen's coordinates into the parent rectangle, including Canvas scaling.
    private void LateUpdate()
    {
        if (!CanShowCrosshair() || rect.parent is not RectTransform parent)
        {
            SetVisible(false);
            return;
        }

        Vector2 screen = Mouse.current.position.ReadValue();
        if (screen.x < 0f || screen.y < 0f ||
            screen.x >= Screen.width || screen.y >= Screen.height)
        {
            SetVisible(false);
            return;
        }

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : canvas.worldCamera;

        if (canvas.renderMode == RenderMode.ScreenSpaceCamera && uiCamera == null)
        {
            SetVisible(false);
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parent, screen, uiCamera, out Vector2 local))
        {
            SetVisible(false);
            return;
        }

        // The centred pivot places the open aiming gap exactly under the mouse.
        rect.localPosition = new(local.x, local.y, 0f);
        SetVisible(true);
    }

    // Leaves the mouse unlocked; only its visible appearance changes.
    private void SetVisible(bool visible)
    {
        if (group != null) group.alpha = visible ? 1f : 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = !visible;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) SetVisible(false);
    }

    // Restores the pointer when leaving a level or disabling this UI object.
    private void OnDisable()
    {
        SetVisible(false);
    }
}
