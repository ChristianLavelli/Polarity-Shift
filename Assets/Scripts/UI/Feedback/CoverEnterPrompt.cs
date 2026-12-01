using TMPro;
using UnityEngine;

// Shows only an enter cover hint; stealth takes priority and cover exit has no hint.
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class CoverEnterPrompt : MonoBehaviour
{
    [SerializeField] private PlayerCover player;
    [SerializeField] private EncounterController encounter;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private TMP_Text label;
    [SerializeField] private string promptText = "[E] Enter cover";
    [SerializeField] private Vector3 worldOffset = new(0f, 1.4f, 0f);
    [SerializeField] private string climbUpText = "[E] Climb up";
    [SerializeField] private string climbDownText = "[E] Climb down";
    [SerializeField] private string terminalText = "[E] Use terminal";

    private PlayerMovement movement;
    private PlayerStealthKill stealth;
    private PlayerStealthAnimation strike;
    private RectTransform rect;
    private Canvas canvas;
    private CanvasGroup group;
    private PlayerLadder ladder;
    private PlayerTerminalInteraction terminal;

    // Caches the player and UI references without changing the Inspector's assignments.
    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        group = GetComponent<CanvasGroup>();
        canvas = GetComponentInParent<Canvas>();
        if (gameplayCamera == null) gameplayCamera = Camera.main;
        if (label == null) label = GetComponentInChildren<TMP_Text>(true);
        if (player != null)
        {
            player.TryGetComponent(out movement);
            player.TryGetComponent(out stealth);
            player.TryGetComponent(out strike);
            player.TryGetComponent(out ladder);
            player.TryGetComponent(out terminal);
        }
        if (label != null) label.raycastTarget = false;
        group.interactable = false;
        group.blocksRaycasts = false;
        group.alpha = 0f;
    }

    // Gives the stealth priority, then offers a ladder interaction before entering cover.
    private bool ShouldShow()
    {
        if (player == null || movement == null || !movement.isActiveAndEnabled ||
            Time.timeScale <= 0f || (encounter != null && encounter.HasEnded) ||
            (strike != null && strike.IsPlaying) ||
            (stealth != null && stealth.CurrentTarget != null))
        {
            return false;
        }

        if (ladder != null && ladder.CurrentRoute != null)
            return true;

        if (terminal != null && terminal.CanUse)
            return true;

        return player.CanEnterCover;
    }

    // Resolves the hint after the movement, keeping it above the player's current position.
    private void LateUpdate()
    {
        group.alpha = 0f;
        if (!ShouldShow() || gameplayCamera == null || canvas == null || label == null)
            return;

        Vector3 screen = gameplayCamera.WorldToScreenPoint(player.transform.position + worldOffset);
        if (screen.z <= 0f || screen.x < 0f || screen.y < 0f ||
            screen.x > Screen.width || screen.y > Screen.height) return;
        if (rect.parent is not RectTransform parent) return;

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent, screen, uiCamera, out Vector2 local)) return;

        rect.localPosition = new Vector3(local.x, local.y, rect.localPosition.z);
        bool showLadder = ladder != null && ladder.CurrentRoute != null;

        bool showTerminal = terminal != null && terminal.CanUse;

        label.text = showLadder
            ? (ladder.CanClimbUp ? climbUpText : climbDownText)
            : showTerminal ? terminalText : promptText;
        group.alpha = 1f;
    }

    // Hides the interaction hint immediately when its object is disabled.
    private void OnDisable()
    {
        if (group != null) group.alpha = 0f;
    }
}