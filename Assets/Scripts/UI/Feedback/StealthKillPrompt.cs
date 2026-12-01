using TMPro;
using UnityEngine;

// Positions a non interactive UI prompt above the currently eligible enemy.
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class StealthKillPrompt : MonoBehaviour
{
    [SerializeField] private PlayerStealthKill player;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private TMP_Text label;
    [SerializeField] private string promptText = "[E] Stealth kill";

    private RectTransform rect;
    private Canvas canvas;
    private CanvasGroup group;

    // Caches the UI references and prevents the prompt from blocking the pointer's input.
    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        group = GetComponent<CanvasGroup>();
        canvas = GetComponentInParent<Canvas>();
        if (gameplayCamera == null) gameplayCamera = Camera.main;
        if (label == null) label = GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.raycastTarget = false;
        group.interactable = false;
        group.blocksRaycasts = false;
        group.alpha = 0f;
    }

    // Uses the target's latest position after the movement and the hide and peek updates.
    private void LateUpdate()
    {
        group.alpha = 0f;
        if (player == null || gameplayCamera == null || canvas == null || label == null)
            return;
        EnemyStealthTarget target = player.CurrentTarget;
        if (target == null) return;

        Vector3 screen = gameplayCamera.WorldToScreenPoint(target.PromptPosition);
        if (screen.z <= 0f || screen.x < 0f || screen.y < 0f ||
            screen.x > Screen.width || screen.y > Screen.height) return;
        if (rect.parent is not RectTransform parent) return;

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent, screen, uiCamera, out Vector2 local)) return;

        rect.localPosition = new Vector3(local.x, local.y, rect.localPosition.z);
        label.text = promptText;
        group.alpha = 1f;
    }

    // Hides the prompt immediately when its component or object is disabled.
    private void OnDisable()
    {
        if (group != null) group.alpha = 0f;
    }
}