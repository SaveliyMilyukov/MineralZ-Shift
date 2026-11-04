using UnityEngine;

public class Cannon : Building
{
    [Header("Combat")]
    [SerializeField] private float range = 5f;
    [SerializeField] private float fireRate = 1f;
    [SerializeField] private int damage = 1;
    [SerializeField] private float energyCostPerShot = 10f;

    private float _fireTimer;

    protected override void Update()
    {
        base.Update();
        if (!IsAlive) return;
        _fireTimer -= Time.deltaTime;

        if (_fireTimer <= 0f)
        {
            Transform target = FindTarget();
            if (target != null && HasEnergy(energyCostPerShot))
            {
                _fireTimer = fireRate;
                TrySpendEnergy(energyCostPerShot);
                Shoot(target);
            }
        }
    }

    private Transform FindTarget()
    {
        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        Transform best = null;
        float minDist = range;

        foreach (var e in enemies)
        {
            if (!e.IsAlive) continue;
            float d = Vector2.Distance(transform.position, e.transform.position);
            if (d <= minDist)
            {
                minDist = d;
                best = e.transform;
            }
        }
        return best;
    }

    private void Shoot(Transform target)
    {
        var damageable = target.GetComponent<IDamageable>();
        if (damageable != null) damageable.TakeDamage(damage);
    }
}