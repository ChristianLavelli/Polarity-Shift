using UnityEngine;
using UnityEngine.SceneManagement;

// Keeps the retry and next level navigation independent from the first play cinematic playback.
public class SceneNavigation : MonoBehaviour
{
    [SerializeField] private string mainMenuScene = "MainMenu";
    [SerializeField] private string firstLevelScene = "Level01";
    [SerializeField] private string nextLevelScene;
    [SerializeField] private string introScene = "Intro";
    public bool HasNextLevel => !string.IsNullOrWhiteSpace(nextLevelScene);
    public bool IsLoading => GameSceneLoader.IsLoading;

    // Shows the introduction on the first run and starts the Level01 scene directly on subsequent runs.
    public void PlayFromBeginning()
    {
        if (IntroPlayback.HasSeen) GameSceneLoader.Load(firstLevelScene);
        else IntroPlayback.Begin(introScene, firstLevelScene);
    }

    // Replays the introduction with the Main Menu as its return destination.
    public void ReplayIntro() => IntroPlayback.Begin(introScene, mainMenuScene);

    // Restarts the active scene without replaying the introduction.
    public void ReloadCurrentScene() => GameSceneLoader.Load(SceneManager.GetActiveScene().path);

    // Returns to the configured Main Menu through the shared scene loading guard.
    public void ReturnToMainMenu() => GameSceneLoader.Load(mainMenuScene);

    // Loads the configured next level when a destination has been assigned.
    public void LoadNextLevel()
    {
        if (HasNextLevel) GameSceneLoader.Load(nextLevelScene);
    }

    // Stops Play Mode in the Editor or closes the desktop game when no scene load is in progress.
    public void QuitGame()
    {
        if (IsLoading) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}