using UnityEngine;

public class EnemyDigger : Enemy
{
    protected override void FollowPath()
    {
        if (currentPath == null || currentPath.Count == 0) { moveInput = Vector2.zero; return; }
        if (pathIndex >= currentPath.Count) { moveInput = Vector2.zero; return; }

        Vector2Int nextCell = currentPath[pathIndex];

        // Если на пути стена — ломаем её
        if (MapManager.Instance.IsSolid(nextCell))
        {
            moveInput = Vector2.zero;
            if (attackTimer <= 0)
            {
                attackTimer = attackCooldown;
                MapManager.Instance.DamageTile(nextCell, attackDamage);
            }
            return;
        }
        
        // Если здание — ломаем
        Building b = BuildingManager.Instance?.GetBuilding(nextCell);
        if (b != null && b.IsBlockingPath)
        {
            moveInput = Vector2.zero;
            AttackBuilding(nextCell);
            return;
        }

        Vector3 nextWorld = MapManager.Instance.GridToWorld(nextCell);
        Vector2 dir = nextWorld - transform.position;
        if (dir.magnitude <= waypointThreshold) 
        { 
            pathIndex++; 
            return; 
        }
        moveInput = dir.normalized;
    }

    protected override void TryAttack()
    {
        if (attackTimer > 0f) return;
        attackTimer = attackCooldown;
        AttackPlayer();
    }
}