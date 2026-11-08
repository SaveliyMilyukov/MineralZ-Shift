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

    protected float _fireTimer;
    public float Radius => range;

    protected override void Update()
    {
        base.Update();
        if (!IsAlive) return;
        
        _fireTimer -= Time.deltaTime;

        if (_fireTimer <= 0f)
        {
            Transform target = FindTarget();
            if (target != null)
            {
                bool isBuffed = AuraDamageTower.GetAuraAt(transform.position) != null;
                float currentEnergyCost = energyCostPerShot + (isBuffed ? extraEnergyCostIfBuffed : 0f);

                if (HasEnergy(currentEnergyCost))
                {
                    _fireTimer = fireRate;
                    TrySpendEnergy(currentEnergyCost);
                    PerformAttack(target, isBuffed ? damage * 2 : damage);
                }
            }
        }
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