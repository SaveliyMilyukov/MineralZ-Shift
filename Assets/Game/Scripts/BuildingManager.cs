using System;
using UnityEngine;

public class BuildingManager : MonoBehaviour
{
    public static BuildingManager Instance { get; private set; }

    // Срабатывает после успешной регистрации здания (в том числе для туториала)
    public event Action<Building, Vector2Int> OnBuildingRegistered;

    private Building[,] _buildings;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (MapManager.Instance != null)
            _buildings = new Building[MapManager.Instance.Width, MapManager.Instance.Height];
    }

    public bool InBounds(Vector2Int pos) => MapManager.Instance != null && MapManager.Instance.InBounds(pos);

    public bool IsOccupied(Vector2Int pos)
    {
        if (!InBounds(pos) || _buildings == null) return true;
        return _buildings[pos.x, pos.y] != null;
    }

    public bool IsBlockingPath(Vector2Int pos)
    {
        if (!InBounds(pos) || _buildings == null) return true;
        Building b = _buildings[pos.x, pos.y];
        return b != null && b.IsBlockingPath;
    }

    public Building GetBuilding(Vector2Int pos)
    {
        if (!InBounds(pos) || _buildings == null) return null;
        return _buildings[pos.x, pos.y];
    }

    public void Register(Building b, Vector2Int pos)
    {
        if (!InBounds(pos) || _buildings == null) return;
        _buildings[pos.x, pos.y] = b;
        b.GridPosition = pos;
        OnBuildingRegistered?.Invoke(b, pos);
    }

    public void Unregister(Building b, Vector2Int pos)
    {
        if (!InBounds(pos) || _buildings == null) return;
        if (_buildings[pos.x, pos.y] == b)
            _buildings[pos.x, pos.y] = null;
    }

    public static bool IsCellSolid(Vector2Int pos)
    {
        if (MapManager.Instance != null && MapManager.Instance.IsSolid(pos)) return true;
        if (Instance != null && Instance.IsBlockingPath(pos)) return true;
        return false;
    }
}
