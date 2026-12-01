using UnityEngine;

public enum AttackType { HitScan, Projectile }

public class Cannon : Building, IHasRadius
{
    [Header("Combat")]
    [SerializeField] protected float range = 5f;
    [SerializeField] protected float fireRate = 1f;
    [SerializeField] protected int damage = 1;
    [SerializeField] protected float energyCostPerShot = 10f;
    [SerializeField] protected float extraEnergyCostIfBuffed = 5f;

    [Header("Attack Settings")]
    [SerializeField] protected AttackType attackType = AttackType.HitScan;
    [SerializeField] protected Projectile projectilePrefab;

    [Header("Turret Visuals")]
    [Tooltip("Transform of the rotating turret (barrel). If empty - the cannon will not rotate.")]
    [SerializeField] protected Transform turretTransform;
    [SerializeField] protected float rotationSpeed = 10f;
    [Tooltip("Angle offset if the barrel sprite does not initially face right.")]
    [SerializeField] protected float rotationOffset = -90f;

    protected float _fireTimer;
    protected Transform _currentTarget;
    protected BuildingUpgrade _upgrade;

    public float Radius => EffectiveRange;

    /// Actual firing range: base x mutators + upgrades.
    /// The radius circle in PlayerBuilder is drawn from Radius, so the circle matches real combat.
    public float EffectiveRange => range * MutatorSystem.Mods.CannonRangeMult + (_upgrade != null ? _upgrade.GetTotalRangeBonus() : 0f);

    protected virtual void Start()
    {
        _upgrade = GetComponent<BuildingUpgrade>();
    }

    protected override void Update()
    {
        base.Update();
        if (!IsAlive) return;

        _fireTimer -= Time.deltaTime;

        // Scan for a target every frame for turret rotation
        _currentTarget = FindTarget();

        if (_currentTarget != null)
        {
            RotateTurret();

            if (_fireTimer <= 0f)
            {
                // Damage aura: multiplier (2.0 for the base tower, higher with upgrades) or 0 if no aura
                float buffMult = AuraDamageTower.GetBuffMultiplierAt(transform.position);
                float buff = buffMult > 1f ? buffMult : 1f; // no aura - no buff

                // Damage: base + upgrades, then aura, then mutators
                int finalDamage = damage + (_upgrade != null ? Mathf.RoundToInt(_upgrade.GetTotalDamageBonus()) : 0);
                finalDamage = Mathf.Max(1, Mathf.RoundToInt(finalDamage * buff * MutatorSystem.Mods.CannonDamageMult));

                // Energy: base cost + aura surcharge, all x the "Polarity Shift" mutator
                float currentEnergyCost = (energyCostPerShot + (buffMult > 1f ? extraEnergyCostIfBuffed : 0f)) * MutatorSystem.Mods.CannonEnergyCostMult;

                if (HasEnergy(currentEnergyCost))
                {
                    // Reload time with upgrade (attack speed)
                    float cooldown = fireRate * (_upgrade != null ? _upgrade.GetTotalFireRateMult() : 1f);
                    _fireTimer = cooldown;
                    TrySpendEnergy(currentEnergyCost);
                    PerformAttack(_currentTarget, finalDamage);
                }
            }
        }
    }

    protected virtual void RotateTurret()
    {
        if (turretTransform == null || _currentTarget == null) return;

        Vector3 dir = _currentTarget.position - transform.position;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + rotationOffset;
        Quaternion targetRot = Quaternion.Euler(0, 0, angle);

        turretTransform.rotation = Quaternion.Slerp(turretTransform.rotation, targetRot, rotationSpeed * Time.deltaTime);
    }

    protected virtual Transform FindTarget()
    {
        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        Transform best = null;
        float minDist = EffectiveRange;

        foreach (var e in enemies)
        {
            if (!e.IsAlive) continue;
            float d = Vector2.Distance(transform.position, e.transform.position);
            if (d <= minDist) { minDist = d; best = e.transform; }
        }
        return best;
    }

    protected virtual void PerformAttack(Transform target, int finalDamage)
    {
        if (target == null) return;
        if (Vector2.Distance(transform.position, target.position) > EffectiveRange + 0.5f) return;

        if (AudioManager.Instance != null) AudioManager.Instance.PlayShoot();

        if (attackType == AttackType.HitScan)
        {
            var damageable = target.GetComponent<IDamageable>();
            if (damageable != null) damageable.TakeDamage(finalDamage);
        }
        else if (attackType == AttackType.Projectile && projectilePrefab != null)
        {
            GameObject go = PoolManager.Instance.Spawn(projectilePrefab.gameObject, transform.position, Quaternion.identity);
            Projectile proj = go.GetComponent<Projectile>();
            proj.Setup(target, finalDamage);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, EffectiveRange);
    }
}
