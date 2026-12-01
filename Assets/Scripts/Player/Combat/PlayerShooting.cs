using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Animations.Rigging;

// Fires horizontal polarity shots from the hand when cover permits shooting.
[RequireComponent(typeof(PlayerPolarity))]
[RequireComponent(typeof(PlayerWeaponBattery))]
public class PlayerShooting : MonoBehaviour
{
    [SerializeField] private Transform firePoint;
    [SerializeField] private PolarityProjectilePool projectilePool;
    [SerializeField] private Material positiveMaterial;
    [SerializeField] private Material negativeMaterial;
    [SerializeField] private LayerMask collisionMask;

    [SerializeField, Min(0.1f)] private float shotsPerSecond = 4f;
    [SerializeField, Min(0.1f)] private float projectileSpeed = 12f;
    [SerializeField, Min(0.01f)] private float projectileRadius = 0.08f;
    [SerializeField, Min(0.1f)] private float projectileLifetime = 3f;
    [SerializeField] private Rig shootingRig;
    [SerializeField, Min(0.01f)] private float armRaiseDuration = 0.15f;
    [SerializeField, Min(0.01f)] private float armLowerDuration = 0.2f;

    private bool wantsToShoot;
    private PlayerPolarity playerPolarity;
    private PlayerCover playerCover;
    private float nextShotTime;
    private PlayerMovement playerMovement;
    private PlayerWeaponBattery weaponBattery;

    // Notifies the feedback components after a shot passes the checks and calls the pool.
    public event System.Action ShotFired;

    // Caches polarity and optional cover support on the same player root.
    private void Awake()
    {
        TryGetComponent(out playerMovement);
        playerPolarity = GetComponent<PlayerPolarity>();
        TryGetComponent(out playerCover);
        weaponBattery = GetComponent<PlayerWeaponBattery>();
    }

    // Starts each activation with the arm controlled by locomotion.
    private void OnEnable()
    {
        wantsToShoot = false;
        nextShotTime = Time.time;

        if (shootingRig != null)
        {
            shootingRig.weight = 0f;
        }
    }

    // Blends the shooting pose before the Animator evaluates the arm.
    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            wantsToShoot = false;
            return;
        }

        wantsToShoot =
            weaponBattery != null &&
            weaponBattery.HasCharge &&
            Mouse.current != null &&
            Mouse.current.leftButton.isPressed &&
            (playerCover == null || playerCover.AllowsShooting);

        if (shootingRig == null)
        {
            return;
        }

        float targetWeight = wantsToShoot ? 1f : 0f;

        float duration = wantsToShoot
            ? armRaiseDuration
            : armLowerDuration;

        shootingRig.weight = Mathf.MoveTowards(
            shootingRig.weight,
            targetWeight,
            Time.deltaTime / Mathf.Max(0.01f, duration));
    }

    // Rechecks cover after movement so pressing E cannot leak a shot this frame.
    private void LateUpdate()
    {
        if (Time.timeScale == 0f ||
            !wantsToShoot ||
            (playerCover != null && !playerCover.AllowsShooting) ||
            shootingRig == null ||
            (playerMovement != null && playerMovement.IsPeekTurnInProgress) ||
            shootingRig.weight < 0.999f ||
            weaponBattery == null ||
            !weaponBattery.HasCharge ||
            Time.time < nextShotTime)
        {
            return;
        }

        nextShotTime = Time.time + 1f / shotsPerSecond;
        TryShoot();
    }

    // Releases the arm so defeat animations can control it.
    private void OnDisable()
    {
        wantsToShoot = false;

        if (shootingRig != null)
        {
            shootingRig.weight = 0f;
        }
    }

    // Creates a shot only when its firing position is clear.
    private void TryShoot()
    {
        if (firePoint == null || projectilePool == null)
        {
            return;
        }

        if (IsMuzzleBlocked())
        {
            return;
        }

        Polarity polarity = playerPolarity.CurrentPolarity;

        Material material = polarity == Polarity.Positive
            ? positiveMaterial
            : negativeMaterial;

        Vector3 shotDirection = Vector3.ProjectOnPlane(
            transform.forward,
            Vector3.up);

        if (shotDirection.sqrMagnitude < 0.0001f)
        {
            return;
        }

        shotDirection.Normalize();

        Quaternion shotRotation = Quaternion.LookRotation(
            shotDirection,
            Vector3.up);

        // Spends energy only after all firing checks have passed.
        if (weaponBattery == null || !weaponBattery.TryConsumeCharge())
            return;

        projectilePool.Spawn(
            firePoint.position,
            shotRotation,
            polarity,
            shotDirection,
            projectileSpeed,
            projectileRadius,
            projectileLifetime,
            collisionMask,
            material);

        ShotFired?.Invoke();
    }

    // Checks both the muzzle and the path leading to it from the player.
    private bool IsMuzzleBlocked()
    {
        Vector3 origin = transform.position;
        origin.y = firePoint.position.y;

        Vector3 muzzleOffset = firePoint.position - origin;

        if (Physics.CheckSphere(
            origin,
            projectileRadius,
            collisionMask,
            QueryTriggerInteraction.Ignore))
        {
            return true;
        }

        if (Physics.CheckSphere(
            firePoint.position,
            projectileRadius,
            collisionMask,
            QueryTriggerInteraction.Ignore))
        {
            return true;
        }

        if (muzzleOffset.sqrMagnitude < 0.0001f)
        {
            return false;
        }

        return Physics.SphereCast(
            origin,
            projectileRadius,
            muzzleOffset.normalized,
            out _,
            muzzleOffset.magnitude,
            collisionMask,
            QueryTriggerInteraction.Ignore);
    }
}