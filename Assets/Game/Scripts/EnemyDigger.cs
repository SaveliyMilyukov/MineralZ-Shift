using UnityEngine;

public class EnemyDigger : Enemy
{
    protected override void FollowPath()
    {
        // Если путь не найден (из-за стен), идем напрямую к цели
        if (currentPath == null || currentPath.Count == 0)
        {
            if (target != null)
            {
                Vector2 dir = (target.position - transform.position).normalized;
                
                // Проверяем, не врезались ли мы в стену/здание
                Vector2Int nextCell = GridPosition + new Vector2Int(Mathf.RoundToInt(dir.x), Mathf.RoundToInt(dir.y));
                
                if (MapManager.Instance.IsSolid(nextCell))
                {
                    moveInput = Vector2.zero;
                    if (attackTimer <= 0)
                    {
                        attackTimer = attackCooldown;
                        if (animator != null) animator.SetTrigger("Dig");
                        MapManager.Instance.DamageTile(nextCell, attackDamage);
                    }
                }
                else if (BuildingManager.Instance.IsOccupied(nextCell))
                {
                    moveInput = Vector2.zero;
                    AttackBuilding(nextCell);
                }
                else
                {
                    moveInput = dir;
                }
            }
            return;
        }

        if (pathIndex >= currentPath.Count) { moveInput = Vector2.zero; return; }

        Vector2Int nextCellPath = currentPath[pathIndex];

        if (MapManager.Instance.IsSolid(nextCellPath))
        {
            moveInput = Vector2.zero;
            if (attackTimer <= 0)
            {
                attackTimer = attackCooldown;
                if (animator != null) animator.SetTrigger("Dig");
                MapManager.Instance.DamageTile(nextCellPath, attackDamage);
            }
            return;
        }
        
        Building b = BuildingManager.Instance?.GetBuilding(nextCellPath);
        if (b != null && b.IsBlockingPath)
        {
            moveInput = Vector2.zero;
            AttackBuilding(nextCellPath);
            return;
        }

        Vector3 nextWorld = MapManager.Instance.GridToWorld(nextCellPath);
        Vector2 dirPath = nextWorld - transform.position;
        if (dirPath.magnitude <= waypointThreshold) 
        { 
            pathIndex++; 
            return; 
        }
        moveInput = dirPath.normalized;
    }
}