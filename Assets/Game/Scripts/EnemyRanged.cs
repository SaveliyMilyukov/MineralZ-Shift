using UnityEngine;

public class EnemyRanged : Enemy
{
    [Header("Ranged Settings")]
    [Tooltip("Перетащи сюда префаб пули. У него должен быть компонент Projectile.")]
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
            // Если цель далеко, используем базовую логику движения из Enemy
            base.Update(); 
        }
    }

    protected override void TryAttack()
    {
        if (attackTimer > 0f) return;
        attackTimer = attackCooldown;

        if (projectilePrefab != null && target != null)
        {
            Vector3 spawnPos = transform.position;
            // Теперь Instantiate сразу возвращает компонент Projectile
            Projectile proj = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
            proj.Setup(target, attackDamage, gameObject); // Передаем себя, чтобы пуля не била своих
        }
        else
        {
            // Если пули нет, бьем как ближник (на всякий случай)
            AttackPlayer(); 
        }
    }
}