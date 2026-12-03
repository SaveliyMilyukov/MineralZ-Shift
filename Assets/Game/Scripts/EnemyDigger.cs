using UnityEngine;

/// Special enemy that digs through walls.
/// Prefers digging over attacking buildings: when a gate/building blocks the path,
/// it switches to direct movement and looks for a diggable wall to tunnel through.
public class EnemyDigger : Enemy
{
    [Header("Digger Behavior")]
    [Tooltip("If true, the digger prefers digging through walls over attacking buildings.")]
    [SerializeField] private bool _preferDigOverAttack = true;

    protected override void FollowPath()
    {
        if (_preferDigOverAttack) FollowPathSmart();
        else FollowPathOriginal();
    }

    // ===================== SMART (default) =====================

    private void FollowPathSmart()
    {
        // If path leads to a blocking building - ignore path and go direct.
        if (currentPath != null && currentPath.Count > 0 && pathIndex < currentPath.Count)
        {
            Vector2Int nextCellPath = currentPath[pathIndex];

            Building nextBuilding = BuildingManager.Instance?.GetBuilding(nextCellPath);
            if (nextBuilding != null && nextBuilding.IsBlockingPath)
            {
                MoveDirectAndDig();
                return;
            }

            if (MapManager.Instance.IsSolid(nextCellPath))
            {
                if (IsDiggable(nextCellPath))
                {
                    DigCell(nextCellPath);
                    return;
                }
                // Indestructible wall on path - repath instead of waiting forever.
                moveInput = Vector2.zero;
                Repath();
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
            return;
        }

        MoveDirectAndDig();
    }

    private void MoveDirectAndDig()
    {
        if (target == null) { moveInput = Vector2.zero; return; }

        Vector2 dir = (target.position - transform.position).normalized;
        Vector2Int step = new Vector2Int(Mathf.RoundToInt(dir.x), Mathf.RoundToInt(dir.y));
        Vector2Int nextCell = GridPosition + step;

        // Priority 1: wall in the way - dig it.
        if (MapManager.Instance.IsSolid(nextCell) && IsDiggable(nextCell))
        {
            DigCell(nextCell);
            return;
        }

        // Priority 2: building in the way - look for an adjacent wall to dig around it.
        if (BuildingManager.Instance.IsOccupied(nextCell))
        {
            Vector2Int wallCell = FindAdjacentDiggableWall(dir);
            if (wallCell.x != int.MinValue)
            {
                DigCell(wallCell);
                return;
            }
            // No wall to dig - must attack the building after all.
            moveInput = Vector2.zero;
            AttackBuilding(nextCell);
            return;
        }

        // Priority 3: move freely.
        moveInput = dir;
    }

    // ===================== ORIGINAL (fallback) =====================

    private void FollowPathOriginal()
    {
        if (currentPath == null || currentPath.Count == 0)
        {
            if (target != null)
            {
                Vector2 dir = (target.position - transform.position).normalized;
                Vector2Int nextCell = GridPosition + new Vector2Int(Mathf.RoundToInt(dir.x), Mathf.RoundToInt(dir.y));

                if (MapManager.Instance.IsSolid(nextCell))
                {
                    DigCell(nextCell);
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
            DigCell(nextCellPath);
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

    // ===================== HELPERS =====================

    private void DigCell(Vector2Int cell)
    {
        moveInput = Vector2.zero;
        if (attackTimer <= 0)
        {
            attackTimer = attackCooldown;
            if (animator != null) animator.SetTrigger("Dig");
            MapManager.Instance.DamageTile(cell, attackDamage);
        }
    }

    private bool IsDiggable(Vector2Int cell)
    {
        if (MapManager.Instance == null) return false;
        TileData td = MapManager.Instance.GetTile(cell);
        return td.IsDestructible && td.MaxHealth != int.MaxValue && td.Health > 0;
    }

    private Vector2Int FindAdjacentDiggableWall(Vector2 dir)
    {
        Vector2Int baseCell = GridPosition;
        Vector2Int[] candidates =
        {
            baseCell + Vector2Int.up,
            baseCell + Vector2Int.down,
            baseCell + Vector2Int.left,
            baseCell + Vector2Int.right,
        };

        Vector2Int best = new Vector2Int(int.MinValue, int.MinValue);
        float bestScore = float.MinValue;

        foreach (var cell in candidates)
        {
            if (!MapManager.Instance.IsSolid(cell)) continue;
            if (!IsDiggable(cell)) continue;

            Vector2 towardTarget = (Vector2)cell - (Vector2)baseCell;
            float score = Vector2.Dot(towardTarget, dir);
            if (score > bestScore)
            {
                bestScore = score;
                best = cell;
            }
        }
        return best;
    }
}