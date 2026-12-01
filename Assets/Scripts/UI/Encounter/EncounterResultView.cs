using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Fades results in and finishes the exit fade before requesting a scene change.
public class EncounterResultView : MonoBehaviour
{
    [SerializeField] private EncounterController encounterController;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button retryButton;
    [SerializeField] private SceneNavigation sceneNavigation;
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text continueButtonText;
    [SerializeField] private Button mainMenuButton;

    private UIPanelTransition transition;
    private bool shown;
    private bool closing;

    private void Awake()
    {
        transition = UIPanelTransition.For(resultPanel);
        if (transition != null) transition.HideImmediate();
    }

    private void OnEnable()
    {
        if (encounterController != null) encounterController.EncounterEnded += ShowResult;
        if (retryButton != null) retryButton.onClick.AddListener(Retry);
        if (continueButton != null) continueButton.onClick.AddListener(Continue);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        RefreshResult();
    }

    // Restores an early result regardless of the encounter and view Start order.
    private void Start() => RefreshResult();

    private void RefreshResult()
    {
        if (encounterController != null && encounterController.ResultReady)
            ShowResult(encounterController.PlayerWon);
    }

    private void ShowResult(bool playerWon)
    {
        if (shown) return;
        shown = true;
        bool hasNextLevel = sceneNavigation != null && sceneNavigation.HasNextLevel;
        if (resultText != null)
            resultText.text = playerWon ? (hasNextLevel ? "Level Complete!" : "Mission Complete!") : "Defeat";
        if (continueButtonText != null) continueButtonText.text = hasNextLevel ? "Next Level" : "Play Again";
        if (continueButton != null) continueButton.gameObject.SetActive(playerWon);
        GameSceneLoader.ShowCursor();
        if (transition != null) transition.Show(SelectFirst);
        else SelectFirst();
    }

    private void SelectFirst()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void Retry()
    {
        if (sceneNavigation != null) Leave(sceneNavigation.ReloadCurrentScene);
    }

    private void Continue()
    {
        if (sceneNavigation == null || encounterController == null ||
            !encounterController.ResultReady || !encounterController.PlayerWon) return;
        if (sceneNavigation.HasNextLevel) Leave(sceneNavigation.LoadNextLevel);
        else Leave(sceneNavigation.PlayFromBeginning);
    }

    private void ReturnToMainMenu()
    {
        if (sceneNavigation != null) Leave(sceneNavigation.ReturnToMainMenu);
    }

    // Failed loads restore the visible result and its buttons while remaining frozen.
    private void Leave(Action navigation)
    {
        if (!shown || closing || GameSceneLoader.IsLoading) return;
        closing = true;
        void Finished()
        {
            navigation();
            if (!GameSceneLoader.IsLoading)
            {
                closing = false;
                if (transition != null) transition.Show(SelectFirst);
            }
        }
        if (transition != null) transition.Hide(Finished);
        else Finished();
    }

    private void OnDisable()
    {
        if (encounterController != null) encounterController.EncounterEnded -= ShowResult;
        if (retryButton != null) retryButton.onClick.RemoveListener(Retry);
        if (continueButton != null) continueButton.onClick.RemoveListener(Continue);
        if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
        if (transition != null) transition.HideImmediate();
        shown = false;
        closing = false;
    }
}