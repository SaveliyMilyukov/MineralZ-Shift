using UnityEngine;
using UnityEngine.Tilemaps;

public class FogOfWar : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private Tilemap fogTilemap;
    [SerializeField] private TileBase fogTile;

    [Header("Colors")]
    [SerializeField] private Color unseenColor = new Color(0.05f, 0.05f, 0.08f, 1f); // Черный туман

    private MapManager _map;

    void Start()
    {
        _map = MapManager.Instance;
        if (_map == null || fogTilemap == null) return;

        // 1. Изначально заливаем всю карту туманом
        for (int x = 0; x < _map.Width; x++)
        {
            for (int y = 0; y < _map.Height; y++)
            {
                fogTilemap.SetTile(new Vector3Int(x, y, 0), fogTile);
                fogTilemap.SetColor(new Vector3Int(x, y, 0), unseenColor);
            }
        }

        // 2. Подписываемся на изменение карты
        _map.OnTileChanged += OnTileChanged;

        // 3. Делаем первичный расчет (чтобы открыть стартовую базу)
        for (int x = 0; x < _map.Width; x++)
        {
            for (int y = 0; y < _map.Height; y++)
            {
                UpdateTileFog(new Vector2Int(x, y));
            }
        }
    }

    void OnDestroy()
    {
        if (_map != null)
            _map.OnTileChanged -= OnTileChanged;
    }

    private void OnTileChanged(Vector2Int pos, TileData tile)
    {
        // При изменении клетки пересчитываем туман для неё и всех 8 соседей
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                Vector2Int neighbor = pos + new Vector2Int(dx, dy);
                if (_map.InBounds(neighbor))
                {
                    UpdateTileFog(neighbor);
                }
            }
        }
    }

    private void UpdateTileFog(Vector2Int pos)
    {
        bool isVisible = IsTileVisible(pos);
        Vector3Int cellPos = new Vector3Int(pos.x, pos.y, 0);

        if (isVisible)
        {
            // Если клетка видима — полностью убираем туман
            fogTilemap.SetTile(cellPos, null); 
        }
        else
        {
            // Если невидима — ставим туман
            fogTilemap.SetTile(cellPos, fogTile);
            fogTilemap.SetColor(cellPos, unseenColor);
        }
    }

    private bool IsTileVisible(Vector2Int pos)
    {
        // 1. Если сама клетка пустая (пол/туннель) — она всегда видима
        if (!_map.IsSolid(pos)) return true;

        // 2. Если это стена, проверяем её 8 соседей
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                
                Vector2Int neighbor = pos + new Vector2Int(dx, dy);
                
                // Если сосед за границей карты — пропускаем (считаем как стену)
                if (!_map.InBounds(neighbor)) continue; 
                
                // Если хотя бы один сосед пустой — эта стена видима
                if (!_map.IsSolid(neighbor)) return true; 
            }
        }
        
        // Если все 8 соседей — стены, клетка скрыта туманом
        return false;
    }
}