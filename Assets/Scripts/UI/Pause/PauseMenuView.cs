using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Keeps the pause menu and its Guide frozen until Resume finishes fading.
public class PauseMenuView : MonoBehaviour
{
    [SerializeField] private EncounterController encounterController;
    [SerializeField] private SceneNavigation sceneNavigation;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Guide")]
    [SerializeField] private GameObject guidePanel;
    [SerializeField] private Button guideButton;
    [SerializeField] private Button guideBackButton;
    [SerializeField] private ScrollRect guideScrollView;

    [Header("Audio")]
    [SerializeField] private GameObject audioPanel;
    [SerializeField] private Button audioButton;
    [SerializeField] private Button audioBackButton;
    private UIPanelTransition audioTransition;
    private bool viewingAudio;

    public bool IsPaused { get; private set; }
    private bool EncounterHasEnded => encounterController != null && encounterController.HasEnded;
    private UIPanelTransition transition;
    private bool closing;
    private bool viewingGuide;
    private UIPanelTransition guideTransition;
    private UIPanelTransition activeTransition;
    private int transitionVersion;

    private void Awake()
    {
        audioTransition = UIPanelTransition.For(audioPanel);
        transition = UIPanelTransition.For(pausePanel);
        guideTransition = UIPanelTransition.For(guidePanel);
        if (transition != null) transition.HideImmediate();
        if (guideTransition != null) guideTransition.HideImmediate();
        if (audioTransition != null) audioTransition.HideImmediate();
        activeTransition = transition;
    }

    private void OnEnable()
    {
        if (encounterController != null)
        {
            encounterController.OutcomeDecided += HandleOutcomeDecided;
            encounterController.EncounterEnded += HandleEncounterEnded;
        }
        if (audioButton != null) audioButton.onClick.AddListener(ShowAudio);
        if (audioBackButton != null) audioBackButton.onClick.AddListener(BackToPause);
        if (guideButton != null) guideButton.onClick.AddListener(ShowGuide);
        if (guideBackButton != null) guideBackButton.onClick.AddListener(BackToPause);
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (restartButton != null) restartButton.onClick.AddListener(Restart);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(ReturnToMainMenu);
    }

    private void Update()
    {
        if (closing || GameSceneLoader.IsLoading || EncounterHasEnded) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.pKey.wasPressedThisFrame) return;
        if (IsPaused && (viewingGuide || viewingAudio)) BackToPause();
        else if (IsPaused) Resume();
        else Pause();
    }

    // Opens immediately into paused time; the fade itself uses unscaled time.
    public void Pause()
    {
        if (IsPaused || closing || EncounterHasEnded || GameSceneLoader.IsLoading || Time.timeScale == 0f) return;
        IsPaused = true;
        viewingGuide = false;
        viewingAudio = false;
        closing = true;
        int version = ++transitionVersion;
        activeTransition = transition;
        if (guideTransition != null) guideTransition.HideImmediate();
        if (audioTransition != null) audioTransition.HideImmediate();
        Time.timeScale = 0f;
        GameSceneLoader.ShowCursor();
        OpenCurrent(version);
    }

    public void Resume()
    {
        if (!IsPaused || closing || EncounterHasEnded || GameSceneLoader.IsLoading) return;
        if (viewingGuide || viewingAudio)
        {
            BackToPause();
            return;
        }
        closing = true;
        int version = ++transitionVersion;
        void Finished()
        {
            if (version != transitionVersion || EncounterHasEnded || GameSceneLoader.IsLoading) return;
            IsPaused = false;
            closing = false;
            if (!EncounterHasEnded && !GameSceneLoader.IsLoading) Time.timeScale = 1f;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
        if (transition != null) transition.Hide(Finished);
        else Finished();
    }

    private void SelectResume()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    // Guide navigation never resumes gameplay or changes the pause ownership.
    public void ShowAudio()
    {
        if (audioTransition == null || viewingAudio) return;
        SwitchPanel(audioTransition, false, true);
    }

    public void ShowGuide()
    {
        if (guideTransition == null || viewingGuide) return;
        SwitchPanel(guideTransition, true);
    }

    public void BackToPause()
    {
        if (!viewingGuide && !viewingAudio) return;
        SwitchPanel(transition, false);
    }

    private void SwitchPanel(UIPanelTransition target, bool showGuide, bool showAudio = false)
    {
        if (!IsPaused || closing || EncounterHasEnded || GameSceneLoader.IsLoading) return;
        closing = true;
        int version = ++transitionVersion;
        void OpenTarget()
        {
            if (version != transitionVersion || !IsPaused || EncounterHasEnded || GameSceneLoader.IsLoading) return;
            activeTransition = target;
            viewingGuide = showGuide;
            viewingAudio = showAudio;
            OpenCurrent(version);
        }
        if (activeTransition != null) activeTransition.Hide(OpenTarget);
        else OpenTarget();
    }

    // Restores the input after the fade and starts the Guide at the top on every opening.
    private void OpenCurrent(int version)
    {
        void Finished()
        {
            if (version != transitionVersion || !IsPaused || EncounterHasEnded || GameSceneLoader.IsLoading) return;
            if (viewingGuide && guideScrollView != null)
            {
                Canvas.ForceUpdateCanvases();
                guideScrollView.StopMovement();
                guideScrollView.verticalNormalizedPosition = 1f;
            }
            closing = false;
            SelectResume();
        }
        if (activeTransition != null) activeTransition.Show(Finished);
        else Finished();
    }

    private void Restart()
    {
        if (sceneNavigation != null) Leave(sceneNavigation.ReloadCurrentScene);
    }

    private void ReturnToMainMenu()
    {
        if (sceneNavigation != null) Leave(sceneNavigation.ReturnToMainMenu);
    }

    // The loader, rather than this view, resumes time in the destination scene.
    private void Leave(Action navigation)
    {
        if (!IsPaused || closing || EncounterHasEnded || GameSceneLoader.IsLoading) return;
        closing = true;
        int version = ++transitionVersion;
        void Finished()
        {
            if (version != transitionVersion || EncounterHasEnded) return;
            navigation();
            if (!GameSceneLoader.IsLoading)
            {
                OpenCurrent(version);
            }
        }
        if (transition != null) transition.Hide(Finished);
        else Finished();
    }

    // Victory and defeat cancel a pending resume without unfreezing the result screen.
    private void HandleEncounterEnded(bool playerWon) => HandleOutcomeDecided();

    private void HandleOutcomeDecided()
    {
        transitionVersion++;
        if (transition != null) transition.HideImmediate();
        if (guideTransition != null) guideTransition.HideImmediate();
        if (audioTransition != null) audioTransition.HideImmediate();
        viewingGuide = false;
        viewingAudio = false;
        IsPaused = false;
        closing = false;
    }

    private void OnDisable()
    {
        transitionVersion++;
        if (encounterController != null)
        {
            encounterController.OutcomeDecided -= HandleOutcomeDecided;
            encounterController.EncounterEnded -= HandleEncounterEnded;
        }
        if (audioButton != null) audioButton.onClick.RemoveListener(ShowAudio);
        if (audioBackButton != null) audioBackButton.onClick.RemoveListener(BackToPause);
        if (guideButton != null) guideButton.onClick.RemoveListener(ShowGuide);
        if (guideBackButton != null) guideBackButton.onClick.RemoveListener(BackToPause);
        if (resumeButton != null) resumeButton.onClick.RemoveListener(Resume);
        if (restartButton != null) restartButton.onClick.RemoveListener(Restart);
        if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
        viewingGuide = false;
        viewingAudio = false;
        bool shouldResume = IsPaused && !EncounterHasEnded && !GameSceneLoader.IsLoading;
        if (transition != null) transition.HideImmediate();
        if (guideTransition != null) guideTransition.HideImmediate();
        if (audioTransition != null) audioTransition.HideImmediate();
        IsPaused = false;
        closing = false;
        if (shouldResume) Time.timeScale = 1f;
    }
}