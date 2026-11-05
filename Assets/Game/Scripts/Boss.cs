using UnityEngine;

public class Boss : Enemy
{
    // Можно добавить уникальные способности босса
    protected override void TryAttack()
    {
        if (attackTimer > 0f) return;
        attackTimer = attackCooldown;
        AttackPlayer(); // Для босса ближнего боя. Если нужен дальний — используй EnemyRanged и добавь сюда логику
    }
}