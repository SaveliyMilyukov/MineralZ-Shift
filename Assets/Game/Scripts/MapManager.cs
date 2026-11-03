using System;
using UnityEngine;
using UnityEngine.Tilemaps;

public class MapManager : MonoBehaviour
{
    public static MapManager Instance { get; private set; }

    [Header("Map Settings")]
    [SerializeField] private int width = 24;
    [SerializeField] private int height = 16;
    [SerializeField] private int borderThickness = 2;
    [SerializeField] private int destructibleHP = 3;

    [Header("Ore Patches")]
    [SerializeField] private int orePatches = 6;
    [SerializeField] private int orePatchRadius = 2;

    [Header("Tilemap & Tiles")]
    [SerializeField] private Tilemap tilemap;
    [SerializeField] private TileBase tileEmpty;
    [SerializeField] private TileBase tileWall;
    [SerializeField] private TileBase tileOreBlue;
    [SerializeField] private TileBase tileOrePurple;
    [SerializeField] private TileBase tileOreGreen;
    [SerializeField] private TileBase tileOreRed;
    [SerializeField] private TileBase tileOreYellow;
    [SerializeField] private TileBase tileOreOrange;

    public int Width => width;
    public int Height => height;

    public event Action<Vector2Int, TileData> OnTileChanged;

    private TileData[,] _tiles;
    private System.Random _rng;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _rng = new System.Random();
        _tiles = new TileData[width, height];

        if (tilemap == null)
        {
            Debug.LogError("MapManager: tilemap is not assigned!");
            return;
        }

        tilemap.ClearAllTiles();
        GenerateMap();
        RenderAll();
    }

    private void GenerateMap()
    {
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                _tiles[x, y] = TileData.CreateWall(OreType.None, destructibleHP);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (x < borderThickness || x >= width - borderThickness ||
                    y < borderThickness || y >= height - borderThickness)
                {
                    TileData t = _tiles[x, y];
                    t.Health = int.MaxValue;
                    t.MaxHealth = int.MaxValue;
                    _tiles[x, y] = t;
                }
            }
        }

        int cx = width / 2;
        int cy = height / 2;
        int clearRadius = 3;
        for (int x = cx - clearRadius; x <= cx + clearRadius; x++)
            for (int y = cy - clearRadius; y <= cy + clearRadius; y++)
                if (InBounds(x, y))
                    _tiles[x, y] = TileData.CreateEmpty();

        int spawnHalfWidth = 2;
        for (int x = cx - spawnHalfWidth; x <= cx + spawnHalfWidth; x++)
        {
            for (int y = height - borderThickness - 1; y >= height - borderThickness - 3; y--)
            {
                if (InBounds(x, y))
                    _tiles[x, y] = TileData.CreateEmpty();
            }
        }

        for (int y = cy; y < height - borderThickness - 1; y++)
            if (InBounds(cx, y))
                _tiles[cx, y] = TileData.CreateEmpty();

        OreType[] ores = { OreType.Blue, OreType.Purple, OreType.Green, OreType.Red, OreType.Yellow, OreType.Orange };
        int placed = 0;
        int attempts = 0;
        while (placed < orePatches && attempts < orePatches * 20)
        {
            attempts++;
            int px = _rng.Next(borderThickness + 2, width - borderThickness - 2);
            int py = _rng.Next(borderThickness + 2, height - borderThickness - 2);

            if (Mathf.Abs(px - cx) <= clearRadius + 1 && Mathf.Abs(py - cy) <= clearRadius + 1)
                continue;

            OreType ore = ores[placed % ores.Length];
            for (int dx = -orePatchRadius; dx <= orePatchRadius; dx++)
            {
                for (int dy = -orePatchRadius; dy <= orePatchRadius; dy++)
                {
                    int x = px + dx;
                    int y = py + dy;
                    if (!InBounds(x, y)) continue;
                    if (dx * dx + dy * dy > orePatchRadius * orePatchRadius) continue;
                    if (_tiles[x, y].Type != TileType.Wall) continue;
                    if (_tiles[x, y].MaxHealth == int.MaxValue) continue;

                    TileData t = _tiles[x, y];
                    t.Ore = ore;
                    _tiles[x, y] = t;
                }
            }
            placed++;
        }
    }

    private void RenderAll()
    {
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                RenderTile(new Vector2Int(x, y));
    }

    private void RenderTile(Vector2Int pos)
    {
        TileData tile = _tiles[pos.x, pos.y];
        TileBase asset = GetTileAssetForTile(tile);
        tilemap.SetTile(new Vector3Int(pos.x, pos.y, 0), asset);
    }

    private TileBase GetTileAssetForTile(TileData tile)
    {
        if (tile.Type == TileType.Empty) return tileEmpty;
        switch (tile.Ore)
        {
            case OreType.Blue: return tileOreBlue;
            case OreType.Purple: return tileOrePurple;
            case OreType.Green: return tileOreGreen;
            case OreType.Red: return tileOreRed;
            case OreType.Yellow: return tileOreYellow;
            case OreType.Orange: return tileOreOrange;
            default: return tileWall;
        }
    }

    public bool InBounds(int x, int y) => x >= 0 && x < width && y >= 0 && y < height;
    public bool InBounds(Vector2Int p) => InBounds(p.x, p.y);

    public TileData GetTile(Vector2Int pos)
    {
        if (!InBounds(pos)) return default;
        return _tiles[pos.x, pos.y];
    }

    public bool IsWalkable(Vector2Int pos)
    {
        if (!InBounds(pos)) return false;
        return _tiles[pos.x, pos.y].IsWalkable;
    }

    public bool IsSolid(Vector2Int pos)
    {
        if (!InBounds(pos)) return true;
        return _tiles[pos.x, pos.y].IsWall;
    }

    public bool DamageTile(Vector2Int pos, int damage)
    {
        if (!InBounds(pos)) return false;
        TileData tile = _tiles[pos.x, pos.y];
        if (!tile.IsDestructible) return false;
        if (tile.MaxHealth == int.MaxValue) return false;

        tile.Health -= damage;
        if (tile.Health <= 0)
        {
            TileData empty = TileData.CreateEmpty();
            _tiles[pos.x, pos.y] = empty;
            RenderTile(pos);
            OnTileChanged?.Invoke(pos, empty);
            return true;
        }

        _tiles[pos.x, pos.y] = tile;
        OnTileChanged?.Invoke(pos, tile);
        return false;
    }

    public void ClearTile(Vector2Int pos)
    {
        if (!InBounds(pos)) return;
        TileData empty = TileData.CreateEmpty();
        _tiles[pos.x, pos.y] = empty;
        RenderTile(pos);
        OnTileChanged?.Invoke(pos, empty);
    }

    /// <summary>
    /// Возвращает центр клетки в мировых координатах.
    /// Клетка (5,3) занимает [5,6) x [3,4), центр — (5.5, 3.5).
    /// </summary>
    public Vector3 GridToWorld(Vector2Int pos) =>
        new Vector3(pos.x + 0.5f, pos.y + 0.5f, 0f);

    /// <summary>
    /// Определяет клетку по мировой позиции.
    /// Использует FloorToInt, чтобы точка (6.0, 3.5) попадала в клетку (6,3), а не (5,3) или (6,3) — строго.
    /// </summary>
    public Vector2Int WorldToGrid(Vector3 world) =>
        new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

    public Vector2Int FindNearestWalkable(Vector2Int from)
    {
        if (IsWalkable(from)) return from;
        for (int radius = 1; radius < Mathf.Max(width, height); radius++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (Mathf.Abs(dx) != radius && Mathf.Abs(dy) != radius) continue;
                    Vector2Int p = new Vector2Int(from.x + dx, from.y + dy);
                    if (IsWalkable(p)) return p;
                }
            }
        }
        return from;
    }
}