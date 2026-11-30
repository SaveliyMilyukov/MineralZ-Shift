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
    [Tooltip("Трансформ вращающейся части пушки (ствола). Если пусто - пушка вращаться не будет.")]
    [SerializeField] protected Transform turretTransform;
    [SerializeField] protected float rotationSpeed = 10f;
    [Tooltip("Смещение угла, если спрайт ствола изначально смотрит не вправо.")]
    [SerializeField] protected float rotationOffset = -90f; 

    protected float _fireTimer;
    protected Transform _currentTarget;

    public float Radius => range;

    protected override void Update()
    {
        base.Update();
        if (!IsAlive) return;
        
        _fireTimer -= Time.deltaTime;
        
        // Ищем цель каждый кадр для поворота
        _currentTarget = FindTarget();

        if (_currentTarget != null)
        {
            RotateTurret();
            
            if (_fireTimer <= 0f)
            {
                bool isBuffed = AuraDamageTower.GetAuraAt(transform.position) != null;
                float currentEnergyCost = energyCostPerShot + (isBuffed ? extraEnergyCostIfBuffed : 0f);

                if (HasEnergy(currentEnergyCost))
                {
                    _fireTimer = fireRate;
                    TrySpendEnergy(currentEnergyCost);
                    PerformAttack(_currentTarget, isBuffed ? damage * 2 : damage);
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
        float minDist = range;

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
        if (Vector2.Distance(transform.position, target.position) > range + 0.5f) return;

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
        Gizmos.DrawWireSphere(transform.position, range);
    }
}