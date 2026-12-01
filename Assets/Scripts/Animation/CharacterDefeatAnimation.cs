using UnityEngine;
using UnityEngine.Animations.Rigging;

// Plays a shared defeat only controller on either a player or a robot.
public class CharacterDefeatAnimation : MonoBehaviour
{
    [SerializeField] private Animator characterAnimator;
    [SerializeField] private RuntimeAnimatorController defeatController;
    [SerializeField] private string defeatState = "Base Layer.Defeat";
    [SerializeField, Min(1f)] private float maximumWait = 30f;

    public bool IsPlaying { get; private set; }

    private PlayerHealth playerHealth;
    private EnemyPolarityHealth enemyHealth;
    private RigBuilder[] rigBuilders;
    private bool requested;
    private bool started;
    private int stateHash;
    private float elapsed;

    // Finds the health and the rig support without altering the living character.
    private void Awake()
    {
        TryGetComponent(out playerHealth);
        TryGetComponent(out enemyHealth);
        if (characterAnimator == null)
            characterAnimator = GetComponentInChildren<Animator>(true);
        rigBuilders = GetComponentsInChildren<RigBuilder>(true);
        stateHash = Animator.StringToHash(defeatState);
    }

    private void OnEnable()
    {
        if (playerHealth != null) playerHealth.Defeated += HandlePlayerDefeated;
        if (enemyHealth != null) enemyHealth.Defeated += HandleEnemyDefeated;
    }

    private void HandlePlayerDefeated()
    {
        RequestDefeat();
    }

    private void HandleEnemyDefeated(EnemyPolarityHealth enemy)
    {
        RequestDefeat();
    }

    // Marks the presentation pending immediately so the encounter timing can wait.
    private void RequestDefeat()
    {
        if (requested || started) return;
        requested = true;
        IsPlaying = true;
    }

    // Starts after all health event listeners have finished shutting down controls.
    private void LateUpdate()
    {
        if (requested)
        {
            requested = false;
            StartAnimation();
        }

        if (!IsPlaying || !started) return;
        elapsed += Time.unscaledDeltaTime;

        AnimatorStateInfo state = characterAnimator.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash == stateHash && state.normalizedTime >= 1f)
        {
            // Stay just inside the clip end, including if looping was left on.
            characterAnimator.Play(stateHash, 0, 0.99999f);
            characterAnimator.Update(0f);
            characterAnimator.speed = 0f;
            IsPlaying = false;
        }
        else if (elapsed >= maximumWait)
        {
            Debug.LogError("Defeat animation did not finish. Check its controller and speed.", this);
            characterAnimator.speed = 0f;
            IsPlaying = false;
        }
    }

    // Uses a dedicated controller so the cover and the turn transitions cannot interrupt the defeat.
    private void StartAnimation()
    {
        started = true;

        if (characterAnimator == null || defeatController == null)
        {
            Debug.LogError("Assign the character Animator and defeat controller.", this);
            IsPlaying = false;
            return;
        }

        foreach (RigBuilder builder in rigBuilders)
        {
            if (builder != null) builder.enabled = false;
        }

        characterAnimator.enabled = true;
        characterAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
        characterAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        characterAnimator.applyRootMotion = false;
        characterAnimator.speed = 1f;
        characterAnimator.runtimeAnimatorController = defeatController;
        characterAnimator.Rebind();

        if (!characterAnimator.HasState(0, stateHash))
        {
            Debug.LogError("The defeat controller needs a Base Layer.Defeat state.", this);
            IsPlaying = false;
            return;
        }

        elapsed = 0f;
        characterAnimator.Play(stateHash, 0, 0f);
        characterAnimator.Update(0f);
    }

    // Keeps the disabled components from holding up the result presentation.
    private void OnDisable()
    {
        if (playerHealth != null) playerHealth.Defeated -= HandlePlayerDefeated;
        if (enemyHealth != null) enemyHealth.Defeated -= HandleEnemyDefeated;
        requested = false;
        IsPlaying = false;
    }
}