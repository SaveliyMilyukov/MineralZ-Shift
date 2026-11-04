using System.Collections.Generic;
using UnityEngine;

public class PlayerBuilder : MonoBehaviour
{
    public static PlayerBuilder Instance { get; private set; }

    [System.Serializable]
    public class BuildingEntry
    {
        public string Name;
        public GameObject Prefab;
        public Sprite Icon;
        public List<ResourceCost> Costs = new List<ResourceCost>();
    }

    [Header("Buildings Config")]
    [SerializeField] private List<BuildingEntry> availableBuildings = new List<BuildingEntry>();
    [SerializeField] private float buildRadius = 5f;

    [Header("Ghost Visuals")]
    [SerializeField] private Color validColor = new Color(0f, 1f, 0f, 0.5f);
    [SerializeField] private Color invalidColor = new Color(1f, 0f, 0f, 0.5f);

    public BuildingEntry CurrentSelection { get; private set; }
    public IReadOnlyList<BuildingEntry> AvailableBuildings => availableBuildings;

    private PlayerResources _resources;
    private GameObject _ghost;
    private SpriteRenderer _ghostRenderer;
    private Camera _camera;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _resources = GetComponent<PlayerResources>();
        if (_resources == null) _resources = FindFirstObjectByType<PlayerResources>();
        _camera = Camera.main;

        _ghost = new GameObject("BuildGhost");
        _ghostRenderer = _ghost.AddComponent<SpriteRenderer>();
        _ghostRenderer.sortingOrder = 30;
        _ghost.SetActive(false);
    }

    void Update()
    {
        // Блокируем управление строительством при открытом UI шахты
        if (MineUI.Instance != null && MineUI.Instance.IsOpen)
        {
            if (CurrentSelection != null) ClearSelection();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            ClearSelection();

        if (CurrentSelection != null && _ghost.activeSelf)
        {
            UpdateGhostPosition();
            if (Input.GetMouseButtonDown(0))
                TryPlaceBuilding();
        }
    }

    public void ClearSelection()
    {
        CurrentSelection = null;
        _ghost.SetActive(false);
    }

    public void SelectBuildingByIndex(int index)
    {
        if (index < 0 || index >= availableBuildings.Count) return;
        SelectBuilding(availableBuildings[index]);
    }

    public void SelectBuilding(BuildingEntry entry)
    {
        if (_resources == null || !_resources.CanAfford(entry.Costs))
        {
            Debug.Log($"[PlayerBuilder] Not enough resources for {entry.Name}!");
            return;
        }

        CurrentSelection = entry;
        _ghost.SetActive(true);
        
        SpriteRenderer prefabSr = entry.Prefab.GetComponentInChildren<SpriteRenderer>();
        if (prefabSr != null) _ghostRenderer.sprite = prefabSr.sprite;
    }

    private Vector2Int GetTargetCell()
    {
        Vector3 mouse = Input.mousePosition;
        mouse.z = -_camera.transform.position.z;
        Vector3 world = _camera.ScreenToWorldPoint(mouse);
        return MapManager.Instance.WorldToGrid(world);
    }

    private void UpdateGhostPosition()
    {
        Vector2Int cell = GetTargetCell();
        _ghost.transform.position = MapManager.Instance.GridToWorld(cell);
        _ghostRenderer.color = CanPlaceAt(cell) ? validColor : invalidColor;
    }

    public bool CanPlaceAt(Vector2Int cell)
    {
        if (!MapManager.Instance.InBounds(cell)) return false;
        if (Vector2.Distance(transform.position, MapManager.Instance.GridToWorld(cell)) > buildRadius) return false;
        if (BuildingManager.Instance != null && BuildingManager.Instance.IsOccupied(cell)) return false;

        TileData tile = MapManager.Instance.GetTile(cell);
        if (tile.Type != TileType.Empty) return false;

        return true;
    }

    private void TryPlaceBuilding()
    {
        Vector2Int cell = GetTargetCell();
        if (!CanPlaceAt(cell)) return;

        if (_resources.Spend(CurrentSelection.Costs))
        {
            Vector3 world = MapManager.Instance.GridToWorld(cell);
            GameObject go = Instantiate(CurrentSelection.Prefab, world, Quaternion.identity);
            
            Building b = go.GetComponent<Building>();
            if (b != null)
            {
                b.GridPosition = cell;
                b.OnPlaced();
            }

            if (!_resources.CanAfford(CurrentSelection.Costs))
                ClearSelection();
        }
    }
}