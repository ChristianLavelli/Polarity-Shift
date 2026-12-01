using TMPro;
using UnityEngine;

// Displays the alarm state without intercepting the UI's input or publishing the target's positions.
[DefaultExecutionOrder(1100)]
[RequireComponent(typeof(CanvasGroup))]
public class GeneralAlarmIndicator : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private string alarmText = "ALARM ACTIVE";
    private CanvasGroup group;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (label == null) label = GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.raycastTarget = false;
        group.interactable = false;
        group.blocksRaycasts = false;
        group.alpha = 0f;
    }

    private void LateUpdate()
    {
        group.alpha = GeneralAlarm.IsActive ? 1f : 0f;
        if (label != null) label.text = alarmText;
    }

    private void OnDisable()
    {
        if (group != null) group.alpha = 0f;
    }
}
