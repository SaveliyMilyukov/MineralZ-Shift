using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[Serializable]
public struct OreMultiplier
{
    public OreType Ore;
    public float DropMultiplier;
    public float VeinAmountMultiplier;
}

public class MapManager : MonoBehaviour
{
    public static MapManager Instance { get; private set; }

    [Header("Map Settings")]
    [SerializeField] private int width = 24;
    [SerializeField] private int height = 16;
    [SerializeField] private int borderThickness = 2;
    [SerializeField] private int destructibleHP = 3;

    [Header("Cracks Regen")]
    [SerializeField] private float crackRegenInterval = 3f;

    [Header("Ore Rocks")]
    [SerializeField] private int oreRockPatches = 6;
    [SerializeField] private int oreRockPatchRadius = 2;
    [SerializeField] private int oreRockHP = 4;
    [SerializeField] private int oreRockMinDrop = 3;
    [SerializeField] private int oreRockMaxDrop = 6;

    [Header("Ore Multipliers")]
    [SerializeField] private List<OreMultiplier> oreMultipliers = new List<OreMultiplier>();

    [Header("Ore Veins")]
    [SerializeField] private int veinCount = 2;
    [SerializeField] private int veinMinAmount = 50;
    [SerializeField] private int veinMaxAmount = 100;
    [SerializeField] private bool allVeinsInfinite = false;

    [Header("Vein Glow")]
    [SerializeField] private GameObject veinGlowPrefab;
    [SerializeField] private float glowAlpha = 0.5f;

    [Header("Loot")]
    [SerializeField] private GameObject orePickupPrefab;
    [SerializeField] private float wallDropChance = 0.05f;
    [SerializeField] private int wallDropMinAmount = 1;
    [SerializeField] private int wallDropMaxAmount = 1;

    [Header("Tilemap & Tiles")]
    [SerializeField] private Tilemap tilemap;
    [SerializeField] private Tilemap crackTilemap;
    [SerializeField] private TileBase tileEmpty;
    [SerializeField] private TileBase tileWall;
    [SerializeField] private TileBase tileBorderWall; 
    [SerializeField] private TileBase tileVein;

    [Header("Custom Ore Sprites (Size 6)")]
    [SerializeField] private TileBase[] oreRockTiles = new TileBase[6];
    [SerializeField] private TileBase[] oreVeinTiles = new TileBase[6];

    [Header("Crack Tiles")]
    [SerializeField] private TileBase[] crackTiles;

    public int Width => width;
    public int Height => height;

    public event Action<Vector2Int, TileData> OnTileChanged;
    public event Action<Vector2Int, OreType, int> OnOreDropped;

    private TileData[,] _tiles;
    private System.Random _rng;
    private Dictionary<Vector2Int, VeinGlow> _activeGlows = new Dictionary<Vector2Int, VeinGlow>();
    
    private HashSet<Vector2Int> _damagedTiles = new HashSet<Vector2Int>();
    private float _crackTimer;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _rng = new System.Random();
        _tiles = new TileData[width, height];

        if (tilemap == null) { Debug.LogError("MapManager: tilemap missing!"); return; }

        UnlockColor(tileWall);
        UnlockColor(tileVein);
        UnlockColor(tileBorderWall);

        if (crackTilemap != null) crackTilemap.ClearAllTiles();
        tilemap.ClearAllTiles();

        GenerateMap();
        RenderAll();
    }

    void Update()
    {
        _crackTimer -= Time.deltaTime;
        if (_crackTimer <= 0f)
        {
            _crackTimer = crackRegenInterval;
            HealDamagedTiles();
        }
    }

    private void HealDamagedTiles()
    {
        if (_damagedTiles.Count == 0) return;
        
        List<Vector2Int> toHeal = new List<Vector2Int>();
        List<Vector2Int> toRemove = new List<Vector2Int>();

        foreach (var pos in _damagedTiles)
        {
            TileData tile = _tiles[pos.x, pos.y];
            if (tile.Type != TileType.Wall || tile.Health >= tile.MaxHealth || tile.MaxHealth == int.MaxValue)
            {
                toRemove.Add(pos);
                continue;
            }

            tile.Health++;
            _tiles[pos.x, pos.y] = tile;
            toHeal.Add(pos);

            if (tile.Health >= tile.MaxHealth)
                toRemove.Add(pos);
        }

        foreach (var pos in toRemove) _damagedTiles.Remove(pos);
        foreach (var pos in toHeal) RenderTile(pos);
    }

    private void UnlockColor(TileBase tileBase)
    {
        if (tileBase is Tile standardTile) standardTile.flags &= ~TileFlags.LockColor;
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
                if (x < borderThickness || x >= width - borderThickness || y < borderThickness || y >= height - borderThickness)
                {
                    TileData t = _tiles[x, y];
                    t.Health = int.MaxValue; t.MaxHealth = int.MaxValue;
                    _tiles[x, y] = t;
                }
            }
        }

        int cx = width / 2;
        int cy = height / 2;
        int clearRadius = 3;
        for (int x = cx - clearRadius; x <= cx + clearRadius; x++)
            for (int y = cy - clearRadius; y <= cy + clearRadius; y++)
                if (InBounds(x, y)) _tiles[x, y] = TileData.CreateEmpty();

        OreType[] ores = { OreType.Lapis, OreType.Amethyst, OreType.Malachite, OreType.Ruby, OreType.Sulfur, OreType.Calcite };

        for (int i = 0; i < ores.Length; i++) TryPlaceOrePatch(ores[i], cx, cy, clearRadius);

        int placedRocks = ores.Length;
        int attempts = 0;
        while (placedRocks < oreRockPatches && attempts < oreRockPatches * 20)
        {
            attempts++;
            OreType ore = ores[_rng.Next(ores.Length)];
            if (TryPlaceOrePatch(ore, cx, cy, clearRadius)) placedRocks++;
        }

        int placedVeins = 0; attempts = 0;
        while (placedVeins < veinCount && attempts < veinCount * 50)
        {
            attempts++;
            int px = _rng.Next(borderThickness + 1, width - borderThickness - 1);
            int py = _rng.Next(borderThickness + 1, height - borderThickness - 1);

            if (!InBounds(px, py) || _tiles[px, py].Type != TileType.Wall || _tiles[px, py].MaxHealth == int.MaxValue) continue;
            if (Mathf.Abs(px - cx) <= clearRadius + 1 && Mathf.Abs(py - cy) <= clearRadius + 1) continue;

            OreType ore = ores[_rng.Next(ores.Length)];
            int baseAmount = _rng.Next(veinMinAmount, veinMaxAmount + 1);
            float mult = GetVeinMultiplier(ore);
            int amount = Mathf.RoundToInt(baseAmount * mult);
            
            Vector2Int veinPos = new Vector2Int(px, py);
            _tiles[px, py] = TileData.CreateVein(ore, amount, allVeinsInfinite);
            SpawnVeinGlow(veinPos, ore);
            placedVeins++;
        }
    }

    private float GetDropMultiplier(OreType ore)
    {
        foreach (var m in oreMultipliers) if (m.Ore == ore) return m.DropMultiplier;
        return 1f;
    }

    private float GetVeinMultiplier(OreType ore)
    {
        foreach (var m in oreMultipliers) if (m.Ore == ore) return m.VeinAmountMultiplier;
        return 1f;
    }

    private void SpawnVeinGlow(Vector2Int pos, OreType ore)
    {
        if (veinGlowPrefab == null) return;
        Vector3 worldPos = GridToWorld(pos);
        GameObject go = Instantiate(veinGlowPrefab, worldPos, Quaternion.identity, transform);
        VeinGlow glow = go.GetComponent<VeinGlow>();
        if (glow != null)
        {
            Color c = GetOreColor(ore);
            c.a = glowAlpha;
            glow.SetColor(c);
            _activeGlows[pos] = glow;
        }
    }

    private void RemoveVeinGlow(Vector2Int pos)
    {
        if (_activeGlows.TryGetValue(pos, out VeinGlow glow))
        {
            if (glow != null) Destroy(glow.gameObject);
            _activeGlows.Remove(pos);
        }
    }

    private bool TryPlaceOrePatch(OreType ore, int cx, int cy, int clearRadius)
    {
        int px = _rng.Next(borderThickness + 2, width - borderThickness - 2);
        int py = _rng.Next(borderThickness + 2, height - borderThickness - 2);

        if (Mathf.Abs(px - cx) <= clearRadius + 1 && Mathf.Abs(py - cy) <= clearRadius + 1) return false;

        int baseDrop = _rng.Next(oreRockMinDrop, oreRockMaxDrop + 1);
        float mult = GetDropMultiplier(ore);
        int dropAmount = Mathf.RoundToInt(baseDrop * mult);
        bool placedAny = false;

        for (int dx = -oreRockPatchRadius; dx <= oreRockPatchRadius; dx++)
        {
            for (int dy = -oreRockPatchRadius; dy <= oreRockPatchRadius; dy++)
            {
                int x = px + dx, y = py + dy;
                if (!InBounds(x, y) || dx * dx + dy * dy > oreRockPatchRadius * oreRockPatchRadius) continue;
                if (_tiles[x, y].Type != TileType.Wall || _tiles[x, y].MaxHealth == int.MaxValue) continue;
                
                _tiles[x, y] = TileData.CreateOreRock(ore, oreRockHP, dropAmount);
                placedAny = true;
            }
        }
        return placedAny;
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
        Vector3Int cellPos = new Vector3Int(pos.x, pos.y, 0);

        TileBase asset = GetTileAssetForTile(tile);
        tilemap.SetTile(cellPos, asset);

        int oreIndex = (int)tile.Ore - 1; 
        bool hasCustomVein = tile.IsVein && oreIndex >= 0 && oreIndex < oreVeinTiles.Length && oreVeinTiles[oreIndex] != null;
        bool hasCustomRock = tile.IsOreRock && oreIndex >= 0 && oreIndex < oreRockTiles.Length && oreRockTiles[oreIndex] != null;

        // Красим ТОЛЬКО если это руда и нет кастомного спрайта
        if (tile.IsVein && !hasCustomVein)
        {
            Color c = GetOreColor(tile.Ore);
            if (tile.OreAmount <= 0 && !tile.OreInfinite) c.a = 0.3f; 
            tilemap.SetColor(cellPos, c);
        }
        else if (tile.IsOreRock && !hasCustomRock)
        {
            Color c = GetOreColor(tile.Ore);
            tilemap.SetColor(cellPos, c);
        }
        else
        {
            // Оставляем цвет, указанный в тайле! 
            // НЕ используем Color.white. Берем цвет самого ассета, если это Tile.
            if (asset is Tile standardTile)
            {
                tilemap.SetColor(cellPos, standardTile.color);
            }
            else
            {
                // Если ассет не Tile, а кастомный (RuleTile и т.д.), 
                // просто не трогаем SetColor, чтобы сохранить оригинал.
            }
        }

        if (crackTilemap != null)
        {
            if (tile.Type == TileType.Wall && tile.MaxHealth != int.MaxValue && tile.Health < tile.MaxHealth && tile.Health > 0)
            {
                int damageTaken = tile.MaxHealth - tile.Health;
                int crackIndex = Mathf.Clamp(damageTaken - 1, 0, crackTiles.Length - 1);
                crackTilemap.SetTile(cellPos, (crackTiles.Length > 0 && crackTiles[crackIndex] != null) ? crackTiles[crackIndex] : null);
            }
            else crackTilemap.SetTile(cellPos, null);
        }
    }

    private TileBase GetTileAssetForTile(TileData tile)
    {
        if (tile.Type == TileType.Empty) return tileEmpty;
        
        int oreIndex = (int)tile.Ore - 1;

        if (tile.IsVein)
        {
            if (oreIndex >= 0 && oreIndex < oreVeinTiles.Length && oreVeinTiles[oreIndex] != null)
                return oreVeinTiles[oreIndex];
            return tileVein;
        }
        
        if (tile.IsOreRock)
        {
            if (oreIndex >= 0 && oreIndex < oreRockTiles.Length && oreRockTiles[oreIndex] != null)
                return oreRockTiles[oreIndex];
            return tileWall; 
        }

        if (tile.MaxHealth == int.MaxValue && tileBorderWall != null) return tileBorderWall;

        return tileWall;
    }

    private Color GetOreColor(OreType ore)
    {
        switch(ore)
        {
            case OreType.Lapis: return new Color(0.20f, 0.40f, 1.00f);
            case OreType.Amethyst: return new Color(0.90f, 0.40f, 0.90f);
            case OreType.Malachite: return new Color(0.20f, 1.00f, 0.30f);
            case OreType.Ruby: return new Color(1.00f, 0.20f, 0.20f);
            case OreType.Sulfur: return new Color(1.00f, 0.90f, 0.20f);
            case OreType.Calcite: return new Color(1.00f, 0.60f, 0.10f);
            default: return Color.white;
        }
    }

    public bool InBounds(int x, int y) => x >= 0 && x < width && y >= 0 && y < height;
    public bool InBounds(Vector2Int p) => InBounds(p.x, p.y);

    public TileData GetTile(Vector2Int pos)
    {
        if (!InBounds(pos)) return default;
        return _tiles[pos.x, pos.y];
    }

    public bool IsWalkable(Vector2Int pos) => InBounds(pos) && _tiles[pos.x, pos.y].IsWalkable;
    public bool IsSolid(Vector2Int pos) => !InBounds(pos) || _tiles[pos.x, pos.y].IsWall;

    public bool DamageTile(Vector2Int pos, int damage)
    {
        if (!InBounds(pos)) return false;
        TileData tile = _tiles[pos.x, pos.y];
        if (!tile.IsDestructible || tile.MaxHealth == int.MaxValue) return false;

        if (!tile.IsVein && AudioManager.Instance != null) AudioManager.Instance.PlayDig();

        tile.Health -= damage;
        if (tile.Health <= 0)
        {
            HandleTileDestroyed(pos, tile);
            _tiles[pos.x, pos.y] = TileData.CreateEmpty();
            RenderTile(pos);
            OnTileChanged?.Invoke(pos, TileData.CreateEmpty());
            
            if (AudioManager.Instance != null) AudioManager.Instance.PlayBlockBreak();
            if (GameManager.Instance != null) GameManager.Instance.AddDugBlock();
            
            return true;
        }

        _damagedTiles.Add(pos);
        _tiles[pos.x, pos.y] = tile;
        RenderTile(pos);
        OnTileChanged?.Invoke(pos, tile);
        return false;
    }

    public bool MineVein(Vector2Int pos, int amount)
    {
        if (!InBounds(pos)) return false;
        TileData tile = _tiles[pos.x, pos.y];
        if (!tile.IsVein) return false;

        int mined = tile.OreInfinite ? amount : Mathf.Min(amount, tile.OreAmount);
        if (mined <= 0) return false;

        if (AudioManager.Instance != null) AudioManager.Instance.PlayDig();

        if (!tile.OreInfinite)
        {
            tile.OreAmount -= mined;
            _tiles[pos.x, pos.y] = tile;
            if (tile.OreAmount <= 0) { RenderTile(pos); RemoveVeinGlow(pos); }
        }

        if (PlayerResources.Instance != null) PlayerResources.Instance.Add(tile.Ore, mined);
        if (FloatingTextSystem.Instance != null) FloatingTextSystem.ShowResourceGain(tile.Ore, mined, GridToWorld(pos), 0.6f);

        OnOreDropped?.Invoke(pos, tile.Ore, mined);
        OnTileChanged?.Invoke(pos, tile);
        return true;
    }

    public void ClearTile(Vector2Int pos)
    {
        if (!InBounds(pos)) return;
        RemoveVeinGlow(pos);
        _tiles[pos.x, pos.y] = TileData.CreateEmpty();
        RenderTile(pos);
        OnTileChanged?.Invoke(pos, TileData.CreateEmpty());
    }

    public void CarveTunnel(Vector2Int start, Vector2Int end, int width = 1)
    {
        int x0 = start.x; int y0 = start.y;
        int x1 = end.x; int y1 = end.y;
        int halfWidth = width / 2;

        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                CarveTileForTunnel(new Vector2Int(x0 + dx, y0 + dy));

        Vector2Int current = start;
        int maxSteps = Mathf.Abs(x0 - x1) + Mathf.Abs(y0 - y1) + 50;
        int steps = 0;

        while (current != end && steps < maxSteps)
        {
            steps++;
            if (UnityEngine.Random.value < 0.3f) 
            {
                Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
                Vector2Int randomDir = dirs[UnityEngine.Random.Range(0, dirs.Length)];
                Vector2Int newPos = current + randomDir;

                if (newPos.x >= borderThickness && newPos.x < width - borderThickness &&
                    newPos.y >= borderThickness && newPos.y < height - borderThickness)
                    current = newPos;
            }
            else
            {
                if (current.x != end.x && (current.y == end.y || UnityEngine.Random.value > 0.5f))
                    current.x += (end.x > current.x) ? 1 : -1;
                else if (current.y != end.y)
                    current.y += (end.y > current.y) ? 1 : -1;
            }

            for (int w = -halfWidth; w <= halfWidth; w++)
                for (int h = -halfWidth; h <= halfWidth; h++)
                    CarveTileForTunnel(new Vector2Int(current.x + w, current.y + h));
        }

        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                CarveTileForTunnel(new Vector2Int(x1 + dx, y1 + dy));
    }

    private void CarveTileForTunnel(Vector2Int pos)
    {
        if (!InBounds(pos)) return;
        if (pos.x < borderThickness || pos.x >= width - borderThickness || pos.y < borderThickness || pos.y >= height - borderThickness) return;
        if (_tiles[pos.x, pos.y].IsWalkable) return; 
        ClearTile(pos);
    }

    private void HandleTileDestroyed(Vector2Int pos, TileData destroyedTile)
    {
        _damagedTiles.Remove(pos);

        if (destroyedTile.IsOreRock)
        {
            for (int i = 0; i < destroyedTile.OreAmount; i++)
            {
                Vector3 offset = new Vector3((float)(_rng.NextDouble() * 0.8 - 0.4), (float)(_rng.NextDouble() * 0.8 - 0.4), 0f);
                SpawnOrePickup(pos, destroyedTile.Ore, 1, offset);
            }
            OnOreDropped?.Invoke(pos, destroyedTile.Ore, destroyedTile.OreAmount);
            return;
        }

        if (_rng.NextDouble() < wallDropChance)
        {
            OreType[] ores = { OreType.Lapis, OreType.Amethyst, OreType.Malachite, OreType.Ruby, OreType.Sulfur, OreType.Calcite };
            OreType randomOre = ores[_rng.Next(ores.Length)];
            int amount = _rng.Next(wallDropMinAmount, wallDropMaxAmount + 1);
            SpawnOrePickup(pos, randomOre, amount);
            OnOreDropped?.Invoke(pos, randomOre, amount);
        }
    }

    private void SpawnOrePickup(Vector2Int pos, OreType type, int amount, Vector3 offset = default)
    {
        if (orePickupPrefab == null || type == OreType.None || amount <= 0) return;
        GameObject go = PoolManager.Instance.Spawn(orePickupPrefab, GridToWorld(pos) + offset, Quaternion.identity);
        OrePickup pickup = go.GetComponent<OrePickup>();
        if (pickup != null) pickup.Setup(type, amount);
    }

    public Vector3 GridToWorld(Vector2Int pos) => new Vector3(pos.x + 0.5f, pos.y + 0.5f, 0f);
    public Vector2Int WorldToGrid(Vector3 world) => new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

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