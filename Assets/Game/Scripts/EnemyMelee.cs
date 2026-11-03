using UnityEngine;

public class EnemyMelee : Enemy
{
    protected override void TryAttack()
    {
        if (attackTimer > 0f) return;
        attackTimer = attackCooldown;

        if (targetDamageable != null && targetDamageable.IsAlive)
            targetDamageable.TakeDamage(attackDamage);
    }
}