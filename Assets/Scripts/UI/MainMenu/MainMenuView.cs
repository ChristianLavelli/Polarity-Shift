using System;
using UnityEngine;
using UnityEngine.UI;

// Coordinates the existing panels and offers the replay after the introduction was seen.
public class MainMenuView : MonoBehaviour
{
    [SerializeField] private SceneNavigation sceneNavigation;
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject controlsPanel;
    [SerializeField] private Button playButton;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button backButton;
    [Header("Audio")]
    [SerializeField] private GameObject audioPanel;
    [SerializeField] private Button audioButton;
    [SerializeField] private Button audioBackButton;
    private UIPanelTransition audioTransition;
    [Header("Credits")]
    [SerializeField] private GameObject creditsPanel;
    [SerializeField] private Button creditsButton;
    [SerializeField] private Button creditsBackButton;
    [SerializeField] private ScrollRect creditsScrollView;
    private UIPanelTransition creditsTransition;
    [Header("Introduction")]
    [SerializeField] private Button replayIntroButton;
    private UIPanelTransition mainTransition;
    private UIPanelTransition controlsTransition;
    private UIPanelTransition activeTransition;
    private bool busy;
    private bool started;

    // Finds the panel transitions and hides their contents before the menu first appears.
    private void Awake()
    {
        creditsTransition = UIPanelTransition.For(creditsPanel);
        audioTransition = UIPanelTransition.For(audioPanel);
        mainTransition = UIPanelTransition.For(mainPanel);
        controlsTransition = UIPanelTransition.For(controlsPanel);
        if (creditsTransition != null) creditsTransition.HideImmediate();
        if (audioTransition != null) audioTransition.HideImmediate();
        if (mainTransition != null) mainTransition.HideImmediate();
        if (controlsTransition != null) controlsTransition.HideImmediate();
    }

    // Connects the menu buttons and restores the main panel when this view is re-enabled.
    private void OnEnable()
    {
        if (replayIntroButton != null) replayIntroButton.onClick.AddListener(ReplayIntro);
        if (creditsButton != null) creditsButton.onClick.AddListener(ShowCredits);
        if (creditsBackButton != null) creditsBackButton.onClick.AddListener(ShowMain);
        if (audioButton != null) audioButton.onClick.AddListener(ShowAudio);
        if (audioBackButton != null) audioBackButton.onClick.AddListener(ShowMain);
        if (playButton != null) playButton.onClick.AddListener(Play);
        if (controlsButton != null) controlsButton.onClick.AddListener(ShowControls);
        if (quitButton != null) quitButton.onClick.AddListener(Quit);
        if (backButton != null) backButton.onClick.AddListener(ShowMain);
#if UNITY_WEBGL && !UNITY_EDITOR
        if (quitButton != null) quitButton.gameObject.SetActive(false);
#endif
        if (started) OpenMain();
    }

    // Makes the cursor visible and opens the main panel after the scene's initialization.
    private void Start()
    {
        started = true;
        GameSceneLoader.ShowCursor();
        OpenMain();
    }

    // Updates the intro replay availability, hides the secondary panels and opens the main menu.
    private void OpenMain()
    {
        if (replayIntroButton != null) replayIntroButton.gameObject.SetActive(IntroPlayback.HasSeen);
        if (controlsTransition != null) controlsTransition.HideImmediate();
        if (audioTransition != null) audioTransition.HideImmediate();
        if (creditsTransition != null) creditsTransition.HideImmediate();
        activeTransition = mainTransition;
        busy = true;
        Open(mainTransition);
    }

    // Shows the requested panel and releases the input guard when its transition completes.
    private void Open(UIPanelTransition target)
    {
        // Finalizes the panel's appearance and releases the menu input guard.
        void Finished()
        {
            if (target == creditsTransition && creditsScrollView != null)
            {
                Canvas.ForceUpdateCanvases();
                creditsScrollView.StopMovement();
                creditsScrollView.verticalNormalizedPosition = 1f;
            }
            busy = false;
            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        }
        if (target != null) target.Show(Finished);
        else Finished();
    }

    // Opens the Credits panel when its transition is available.
    private void ShowCredits() { if (creditsTransition != null) SwitchTo(creditsTransition); }

    // Opens the Audio panel when its transition is available.
    private void ShowAudio() { if (audioTransition != null) SwitchTo(audioTransition); }

    // Switches from the active panel to the Guide panel.
    private void ShowControls() => SwitchTo(controlsTransition);

    // Switches from the active secondary panel back to the main menu.
    private void ShowMain() => SwitchTo(mainTransition);

    // Closes the current panel before opening another while preventing overlapping requests.
    private void SwitchTo(UIPanelTransition target)
    {
        if (busy || GameSceneLoader.IsLoading || target == activeTransition) return;
        busy = true;
        // Opens the destination panel after the previous panel has finished hiding.
        void OpenTarget() { activeTransition = target; Open(target); }
        if (activeTransition != null) activeTransition.Hide(OpenTarget);
        else OpenTarget();
    }

    // Fades the menu away before starting a new run through SceneNavigation.
    private void Play()
    {
        if (sceneNavigation != null) Leave(sceneNavigation.PlayFromBeginning);
    }

    // Fades the menu away before replaying an introduction that has already been viewed.
    private void ReplayIntro()
    {
        if (sceneNavigation != null && IntroPlayback.HasSeen) Leave(sceneNavigation.ReplayIntro);
    }

    // Runs a navigation action after the panel fades and reopens it if loading does not start.
    private void Leave(Action navigation)
    {
        if (busy || GameSceneLoader.IsLoading) return;
        busy = true;
        // Performs the navigation and reopens the menu if the scene load does not start.
        void Finished()
        {
            navigation();
            if (!GameSceneLoader.IsLoading) Open(activeTransition);
        }
        if (activeTransition != null) activeTransition.Hide(Finished);
        else Finished();
    }

    // Requests the application exit when the menu is not busy and the navigation is available.
    private void Quit()
    {
        if (!busy && sceneNavigation != null) sceneNavigation.QuitGame();
    }

    // Removes all of the button listeners and immediately hides the panels when the view is disabled.
    private void OnDisable()
    {
        if (replayIntroButton != null) replayIntroButton.onClick.RemoveListener(ReplayIntro);
        if (creditsButton != null) creditsButton.onClick.RemoveListener(ShowCredits);
        if (creditsBackButton != null) creditsBackButton.onClick.RemoveListener(ShowMain);
        if (audioButton != null) audioButton.onClick.RemoveListener(ShowAudio);
        if (audioBackButton != null) audioBackButton.onClick.RemoveListener(ShowMain);
        if (playButton != null) playButton.onClick.RemoveListener(Play);
        if (controlsButton != null) controlsButton.onClick.RemoveListener(ShowControls);
        if (quitButton != null) quitButton.onClick.RemoveListener(Quit);
        if (backButton != null) backButton.onClick.RemoveListener(ShowMain);
        if (creditsTransition != null) creditsTransition.HideImmediate();
        if (audioTransition != null) audioTransition.HideImmediate();
        if (mainTransition != null) mainTransition.HideImmediate();
        if (controlsTransition != null) controlsTransition.HideImmediate();
        busy = false;
    }
}