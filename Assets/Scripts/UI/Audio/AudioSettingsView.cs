using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Binds two independent radio style track columns and two live volume sliders.
public class AudioSettingsView : MonoBehaviour
{
    [SerializeField] private Toggle[] menuTrackToggles = new Toggle[5];
    [SerializeField] private Toggle[] gameplayTrackToggles = new Toggle[5];
    [SerializeField] private ToggleGroup menuGroup;
    [SerializeField] private ToggleGroup gameplayGroup;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    private UnityAction<bool>[] menuListeners;
    private UnityAction<bool>[] gameListeners;
    private GameAudioManager audioManager;

    private void OnEnable()
    {
        audioManager = GameAudioManager.Instance;
        if (audioManager == null) return;
        if (menuGroup != null) menuGroup.allowSwitchOff = false;
        if (gameplayGroup != null) gameplayGroup.allowSwitchOff = false;
        menuListeners = Bind(menuTrackToggles, menuGroup, true);
        gameListeners = Bind(gameplayTrackToggles, gameplayGroup, false);
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(audioManager.SetMusicVolume);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(audioManager.SetSfxVolume);
        audioManager.SettingsChanged += Refresh;
        Refresh();
    }

    private UnityAction<bool>[] Bind(Toggle[] toggles, ToggleGroup group, bool menu)
    {
        if (toggles == null) return null;
        UnityAction<bool>[] listeners = new UnityAction<bool>[toggles.Length];
        for (int i = 0; i < toggles.Length; i++)
        {
            if (toggles[i] == null) continue;
            int index = i;
            toggles[i].group = group;
            toggles[i].interactable = audioManager.HasTrack(index);
            TMP_Text label = toggles[i].GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = audioManager.TrackName(index);
            listeners[i] = selected =>
            {
                if (!selected) return;
                if (menu) audioManager.SetMenuTrack(index);
                else audioManager.SetGameplayTrack(index);
            };
            toggles[i].onValueChanged.AddListener(listeners[i]);
        }
        return listeners;
    }

    // A silent refresh avoids firing the selection callbacks when restoring the preferences.
    private void Refresh()
    {
        RefreshColumn(menuTrackToggles, audioManager.MenuTrack);
        RefreshColumn(gameplayTrackToggles, audioManager.GameplayTrack);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(audioManager.MusicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(audioManager.SfxVolume);
    }

    private static void RefreshColumn(Toggle[] toggles, int selected)
    {
        if (toggles == null) return;
        for (int i = 0; i < toggles.Length; i++)
            if (toggles[i] != null) toggles[i].SetIsOnWithoutNotify(i == selected);
    }

    private static void Unbind(Toggle[] toggles, UnityAction<bool>[] listeners)
    {
        if (toggles == null || listeners == null) return;
        for (int i = 0; i < toggles.Length; i++)
            if (toggles[i] != null && listeners[i] != null)
                toggles[i].onValueChanged.RemoveListener(listeners[i]);
    }

    private void OnDisable()
    {
        Unbind(menuTrackToggles, menuListeners);
        Unbind(gameplayTrackToggles, gameListeners);
        if (audioManager == null) return;
        if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(audioManager.SetMusicVolume);
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(audioManager.SetSfxVolume);
        audioManager.SettingsChanged -= Refresh;
        audioManager.SavePreferences();
    }
}
