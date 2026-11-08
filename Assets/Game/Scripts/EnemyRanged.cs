using UnityEngine;

public class EnemyRanged : Enemy
{
    [Header("Ranged Settings")]
    [SerializeField] private Projectile projectilePrefab;
    [SerializeField] private float shootingRange = 5f;

    protected override void Update()
    {
        if (!IsAlive || target == null) return;

        float dist = Vector2.Distance(transform.position, target.position);
        
        if (dist <= shootingRange)
        {
            moveInput = Vector2.zero;
            TryAttack();
        }
        else
        {
            base.Update(); 
        }
    }

    protected override void TryAttack()
    {
        if (attackTimer > 0f) return;
        attackTimer = attackCooldown;

        if (projectilePrefab != null && target != null)
        {
            if (Vector2.Distance(transform.position, target.position) > shootingRange + 0.5f) return;

            Vector3 spawnPos = transform.position;
            GameObject go = PoolManager.Instance.Spawn(projectilePrefab.gameObject, spawnPos, Quaternion.identity);
            Projectile proj = go.GetComponent<Projectile>();
            proj.Setup(target, attackDamage);
        }
        else
        {
            AttackPlayer(); 
        }
    }
}