using System.Collections.Generic;
using UnityEngine;

// Shares one discovery flag per wreck while each living enemy uses its own sight.
[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyPolarityHealth))]
public class EnemyWreckObserver : MonoBehaviour
{
    [SerializeField, Min(0.05f)] private float checkInterval = 0.2f;

    private static readonly HashSet<EnemyWreckObserver> members = new();
    private readonly RobotVisibility visibility = new();
    private EnemyPolarityHealth health;
    private RobotCoverBehaviour robot;
    private DroneChase drone;
    private EnemyTurretShooting turret;
    private float nextCheckTime;
    private bool discovered;

    // Clears the scene's references between Play sessions, including without the domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry()
    {
        members.Clear();
    }

    private void Awake()
    {
        health = GetComponent<EnemyPolarityHealth>();
        TryGetComponent(out robot);
        TryGetComponent(out drone);
        TryGetComponent(out turret);
    }

    private void OnEnable()
    {
        members.Add(this);
        health.Defeated += HandleDefeat;
        nextCheckTime = 0f;
    }

    // Uses the actual visual core, which follows the drone's fall and the robot's animation.
    private Vector3 WreckPosition => health.CoreRenderer != null
        ? health.CoreRenderer.bounds.center
        : transform.position + Vector3.up * 0.3f;

    // Reads the existing perception settings instead of introducing a second sight setup.
    private bool TryGetView(out Vector3 origin, out Vector3 forward,
        out float range, out float angle, out LayerMask mask)
    {
        origin = transform.position;
        forward = transform.forward;
        range = 0f;
        angle = 0f;
        mask = 0;
        if (!isActiveAndEnabled || health.IsDefeated) return false;

        if (robot != null && robot.isActiveAndEnabled)
        {
            origin += Vector3.up * robot.CoverCheckHeight;
            range = robot.DetectionRange;
            angle = robot.DetectionAngle;
            mask = robot.CoverObstacleMask;
            return true;
        }
        if (drone != null && drone.isActiveAndEnabled)
        {
            origin += Vector3.up * drone.WreckSightHeight;
            range = drone.WreckSightRange;
            angle = drone.WreckSightAngle;
            mask = drone.WreckSightMask;
            return true;
        }
        if (turret != null && turret.isActiveAndEnabled)
            return turret.TryGetWreckView(out origin, out forward,
                out range, out angle, out mask);
        return false;
    }

    // Wrecks always require a viewing cone, even while the observer is in combat.
    private bool CanSee(EnemyWreckObserver wreck)
    {
        if (wreck == null || wreck == this || !wreck.isActiveAndEnabled ||
            !wreck.health.IsDefeated ||
            !TryGetView(out Vector3 origin, out Vector3 forward,
                out float range, out float angle, out LayerMask mask))
            return false;

        Vector3 target = wreck.WreckPosition;
        Vector3 offset = target - origin;
        offset.y = 0f;
        return offset.sqrMagnitude <= range * range &&
            EnemyFieldOfView.Contains(forward, offset, angle) &&
            visibility.IsClear(origin, target, mask, health.CurrentPolarity);
    }

    // An enemy already watching the death discovers it immediately, only once.
    private void HandleDefeat(EnemyPolarityHealth defeatedHealth)
    {
        if (Time.timeScale <= 0f || discovered) return;
        foreach (EnemyWreckObserver observer in members)
        {
            if (observer != null && observer.CanSee(this))
            {
                Discover();
                return;
            }
        }
    }

    // Polls undiscovered wrecks without relying on their disabled defeat colliders.
    private void LateUpdate()
    {
        if (Time.timeScale <= 0f || health.IsDefeated ||
            Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + checkInterval;

        foreach (EnemyWreckObserver wreck in members)
        {
            if (wreck != null && !wreck.discovered && CanSee(wreck))
                wreck.Discover();
        }
    }

    // Global ownership belongs to the wreck, not its observer or alarm cycle.
    private void Discover()
    {
        if (discovered) return;
        discovered = true;
        GeneralAlarm.ReportWreckDiscovery();
    }

    private void OnDisable()
    {
        members.Remove(this);
        if (health != null) health.Defeated -= HandleDefeat;
        // Deliberately retains discovery if this component is enabled again.
    }
}
