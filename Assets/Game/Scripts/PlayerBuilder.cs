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

    private List<RadiusCircle> _activeRadii = new List<RadiusCircle>();
    private RadiusCircle _ghostRadius;
    private float _currentGhostRadius = 0f;
    private System.Type _selectedBuildingType;
    private bool _selectedUsesEnergy;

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

        GameObject radiusObj = new GameObject("GhostRadius");
        radiusObj.transform.SetParent(_ghost.transform);
        _ghostRadius = radiusObj.AddComponent<RadiusCircle>();
        _ghostRadius.Hide();
    }

    void Update()
    {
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
        _ghostRadius.Hide();
        HideAllRadii();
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

        Building prefabBuilding = entry.Prefab.GetComponent<Building>();
        _selectedBuildingType = prefabBuilding != null ? prefabBuilding.GetType() : null;
        _selectedUsesEnergy = prefabBuilding != null && prefabBuilding.MaxEnergy > 0;

        IHasRadius hasRadius = entry.Prefab.GetComponent<IHasRadius>();
        if (hasRadius != null)
        {
            _currentGhostRadius = hasRadius.Radius;
            _ghostRadius.Show(_currentGhostRadius);
        }
        else
        {
            _currentGhostRadius = 0f;
            _ghostRadius.Hide();
        }

        RefreshActiveRadii();
    }

    private void RefreshActiveRadii()
    {
        HideAllRadii();
        if (_selectedBuildingType == null) return;

        var allMono = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        foreach (var mono in allMono)
        {
            if (mono.GetType() == _selectedBuildingType && mono is IHasRadius hasRadius)
            {
                RadiusCircle circle = mono.GetComponent<RadiusCircle>();
                if (circle != null)
                {
                    circle.Show(hasRadius.Radius);
                    _activeRadii.Add(circle);
                }
            }
            else if ((_selectedUsesEnergy || _selectedBuildingType == typeof(Generator)) && mono is Generator gen)
            {
                RadiusCircle circle = mono.GetComponent<RadiusCircle>();
                if (circle != null && !_activeRadii.Contains(circle))
                {
                    circle.Show(gen.Radius);
                    _activeRadii.Add(circle);
                }
            }
        }

        if (_activeRadii.Count > 3)
        {
            float alpha = Mathf.Max(0.05f, 0.3f / Mathf.Sqrt(_activeRadii.Count));
            foreach (var circle in _activeRadii)
                circle.SetAlpha(alpha);
        }
    }

    private void HideAllRadii()
    {
        foreach (var circle in _activeRadii)
        {
            if (circle != null) circle.Hide();
        }
        _activeRadii.Clear();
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

        if (_currentGhostRadius > 0f) _ghostRadius.Show(_currentGhostRadius);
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

            RefreshActiveRadii();

            if (!_resources.CanAfford(CurrentSelection.Costs))
                ClearSelection();
        }
    }
}