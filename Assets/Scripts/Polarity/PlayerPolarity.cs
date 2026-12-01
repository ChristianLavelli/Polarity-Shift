using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum Polarity
{
    Positive,
    Negative
}

// Stores the player's polarity and handles switching input.
public class PlayerPolarity : MonoBehaviour
{
    [SerializeField] private Polarity startingPolarity = Polarity.Positive;

    public Polarity CurrentPolarity { get; private set; }

    public event Action<Polarity> PolarityChanged;

    // Sets the initial polarity before other components display it.
    private void Awake()
    {
        CurrentPolarity = startingPolarity;
    }

    // Switches once per press, accepting either Shift key.
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null || Time.timeScale == 0f)
        {
            return;
        }

        if (keyboard.leftShiftKey.wasPressedThisFrame ||
            keyboard.rightShiftKey.wasPressedThisFrame)
        {
            SwitchPolarity();
        }
    }

    // Changes the state and notifies the components that react to polarity.
    public void SwitchPolarity()
    {
        CurrentPolarity = CurrentPolarity == Polarity.Positive
            ? Polarity.Negative
            : Polarity.Positive;

        PolarityChanged?.Invoke(CurrentPolarity);
    }
}