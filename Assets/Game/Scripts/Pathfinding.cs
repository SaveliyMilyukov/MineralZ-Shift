using System.Collections.Generic;
using UnityEngine;

public class Pathfinding
{
    private readonly MapManager _map;
    private const int WalkCost = 1;

    private static readonly Vector2Int[] Directions =
    {
        new Vector2Int(0, 1),
        new Vector2Int(1, 0),
        new Vector2Int(0, -1),
        new Vector2Int(-1, 0),
    };

    public Pathfinding(MapManager map)
    {
        _map = map;
    }

    public List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal)
    {
        if (_map == null || !_map.InBounds(start) || !_map.InBounds(goal)) return null;
        if (start == goal) return new List<Vector2Int> { start };

        var gScore = new Dictionary<Vector2Int, int>();
        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        var open = new List<Vector2Int>();
        var closed = new HashSet<Vector2Int>();

        gScore[start] = 0;
        open.Add(start);

        while (open.Count > 0)
        {
            int bestIndex = 0;
            int bestF = int.MaxValue;
            for (int i = 0; i < open.Count; i++)
            {
                Vector2Int n = open[i];
                int f = gScore[n] + Heuristic(n, goal);
                if (f < bestF) { bestF = f; bestIndex = i; }
            }

            Vector2Int current = open[bestIndex];
            open.RemoveAt(bestIndex);

            if (current == goal) return ReconstructPath(cameFrom, current);
            closed.Add(current);

            for (int d = 0; d < Directions.Length; d++)
            {
                Vector2Int neighbor = current + Directions[d];
                if (!_map.InBounds(neighbor) || closed.Contains(neighbor)) continue;

                int step = StepCost(neighbor);
                if (step < 0) continue;

                int tentativeG = gScore[current] + step;
                if (!gScore.ContainsKey(neighbor) || tentativeG < gScore[neighbor])
                {
                    gScore[neighbor] = tentativeG;
                    cameFrom[neighbor] = current;
                    if (!open.Contains(neighbor)) open.Add(neighbor);
                }
            }
        }
        return null;
    }

    private int StepCost(Vector2Int pos)
    {
        // Неразрушимые стены карты блокируют путь (-1)
        if (MapManager.Instance != null && MapManager.Instance.IsSolid(pos)) return -1;
        
        // Здания (даже блокирующие) считаются проходимыми для A*,
        // чтобы враг знал маршрут. В Enemy.FollowPath он упрется в здание и начнет его ломать.
        return WalkCost;
    }

    private int Heuristic(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    private List<Vector2Int> ReconstructPath(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int current)
    {
        var path = new List<Vector2Int> { current };
        while (cameFrom.ContainsKey(current))
        {
            current = cameFrom[current];
            path.Add(current);
        }
        path.Reverse();
        return path;
    }
}