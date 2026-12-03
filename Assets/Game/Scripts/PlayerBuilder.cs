using System.Collections.Generic;
using UnityEngine;

public class PlayerBuilder : MonoBehaviour
{
    public static PlayerBuilder Instance { get; private set; }

    [System.Serializable]
    public class BuildingEntry
    {
        public string Name;
        [Tooltip("Localization key for the building name. If empty, the key is built " +
                 "automatically from Name: \"Shield Aura Tower\" -> \"building_shield_aura_tower\".")]
        public string NameKey;
        public GameObject Prefab;
        public Sprite Icon;
        public List<ResourceCost> Costs = new List<ResourceCost>();
        public bool IsMine;
    }

    [Header("Buildings Config")]
    [SerializeField] private List<BuildingEntry> availableBuildings = new List<BuildingEntry>();
    [SerializeField] private float buildRadius = 5f;
    [SerializeField] private int maxMines = 20;

    [Header("Ghost Visuals")]
    [SerializeField] private Color validColor = new Color(0f, 1f, 0f, 0.5f);
    [SerializeField] private Color invalidColor = new Color(1f, 0f, 0f, 0.5f);

    public BuildingEntry CurrentSelection { get; private set; }
    public IReadOnlyList<BuildingEntry> AvailableBuildings => availableBuildings;
    public int MaxMines => maxMines;

    private PlayerResources _resources;
    private GameObject _ghost;
    private SpriteRenderer _ghostRenderer;
    private Camera _camera;

    private List<RadiusCircle> _activeRadii = new List<RadiusCircle>();
    private RadiusCircle _ghostRadius;
    private float _currentGhostRadius = 0f;
    private System.Type _selectedBuildingType;
    private bool _selectedUsesEnergy;

    // МУТАТОР «ЖАДНОСТЬ»: цена выбранного здания с учётом множителя.
    // Считается один раз при выборе, используется в проверке средств,
    // цвете призрака, списании и SetBuildCosts (для честного возврата при сносе).
    private List<ResourceCost> _currentScaledCosts;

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

    public int GetCurrentMineCount() => FindObjectsByType<Mine>(FindObjectsSortMode.None).Length;

    void Update()
    {
        if (MineUI.Instance != null && MineUI.Instance.IsOpen) { ClearSelection(); return; }
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) ClearSelection();

        if (CurrentSelection != null && _ghost.activeSelf)
        {
            UpdateGhostPosition();
            if (Input.GetMouseButtonDown(0)) TryPlaceBuilding();
        }
    }

    /// Localized display name of a building. NameKey wins; otherwise the key is
    /// derived from Name ("Wall" -> building_wall). Final fallback is raw Name.
    public string GetDisplayName(BuildingEntry entry)
    {
        if (entry == null) return string.Empty;
        if (!string.IsNullOrEmpty(entry.NameKey))
            return Loc.T(entry.NameKey, entry.Name);
        string autoKey = "building_" + entry.Name.Trim().ToLower().Replace(' ', '_');
        return Loc.T(autoKey, entry.Name);
    }

    /// Same logic for the optional description key (building_<name>_desc).
    public string GetDescriptionKey(BuildingEntry entry)
    {
        if (entry == null) return string.Empty;
        return (!string.IsNullOrEmpty(entry.NameKey) ? entry.NameKey
               : "building_" + entry.Name.Trim().ToLower().Replace(' ', '_')) + "_desc";
    }

    public void ClearSelection()
    {
        CurrentSelection = null;
        _currentScaledCosts = null;
        _ghost.SetActive(false);
        _ghostRadius.Hide();
        HideAllRadii();
    }

    public void SelectBuildingByIndex(int index)
    {
        if (index >= 0 && index < availableBuildings.Count) SelectBuilding(availableBuildings[index]);
    }

    public void SelectBuilding(BuildingEntry entry)
    {
        // Цена с учётом мутатора «Жадность» — проверяем средства именно по ней
        List<ResourceCost> scaled = MutatorSystem.ApplyCostMult(entry.Costs);
        if (!_resources.CanAfford(scaled)) return;
        if (entry.IsMine && GetCurrentMineCount() >= maxMines) return;

        CurrentSelection = entry;
        _currentScaledCosts = scaled;
        _ghost.SetActive(true);

        SpriteRenderer prefabSr = entry.Prefab.GetComponentInChildren<SpriteRenderer>();
        if (prefabSr != null) _ghostRenderer.sprite = prefabSr.sprite;

        Building prefabBuilding = entry.Prefab.GetComponent<Building>();
        _selectedBuildingType = prefabBuilding != null ? prefabBuilding.GetType() : null;
        _selectedUsesEnergy = prefabBuilding != null && prefabBuilding.MaxEnergy > 0;

        IHasRadius hasRadius = entry.Prefab.GetComponent<IHasRadius>();
        if (hasRadius != null) { _currentGhostRadius = hasRadius.Radius; _ghostRadius.Show(_currentGhostRadius); }
        else { _currentGhostRadius = 0f; _ghostRadius.Hide(); }

        RefreshActiveRadii();
    }

    private void RefreshActiveRadii()
    {
        HideAllRadii();
        if (_selectedBuildingType == null) return;

        var allMono = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        foreach (var mono in allMono)
        {
            // 1. Радиусы того же типа здания (например, пушки при постройке пушки).
            //    IHasRadius.Radius уже включает прокачку и мутаторы — круги честные.
            if (mono.GetType() == _selectedBuildingType && mono is IHasRadius hasRadius)
            {
                RadiusCircle circle = mono.GetComponent<RadiusCircle>();
                if (circle != null)
                {
                    circle.Show(hasRadius.Radius);
                    _activeRadii.Add(circle);
                }
            }
            // 2. Радиусы генераторов
            else if (mono is Generator gen)
            {
                bool showGenRadii = false;

                // Если строим генератор - показываем нормально
                if (_selectedBuildingType == typeof(Generator))
                    showGenRadii = true;
                // Если строим энергопотребитель (пушка, лекарь, аура) - показываем тускло
                else if (_selectedUsesEnergy)
                    showGenRadii = true;
                // Если строим что-то другое (стена, склад) - не показываем вообще (оставляем false)

                if (showGenRadii)
                {
                    RadiusCircle circle = mono.GetComponent<RadiusCircle>();
                    if (circle != null && !_activeRadii.Contains(circle))
                    {
                        circle.Show(gen.Radius);
                        _activeRadii.Add(circle);
                    }
                }
            }
        }

        // Применяем базовые альфы и затухание при большом количестве
        float fadeMultiplier = _activeRadii.Count > 3 ? 1f / Mathf.Sqrt(_activeRadii.Count) : 1f;

        foreach (var circle in _activeRadii)
        {
            float baseAlpha = 0.3f; // По умолчанию нормальный

            // Если это генератор, но строим НЕ генератор (а потребитель), делаем тусклым
            if (circle.GetComponent<Generator>() != null && _selectedBuildingType != typeof(Generator))
            {
                baseAlpha = 0.15f;
            }

            // Ограничиваем минимальную альфу, чтобы совсем не исчезло
            float finalAlpha = Mathf.Max(0.05f, baseAlpha * fadeMultiplier);
            circle.SetAlpha(finalAlpha);
        }
    }

    private void HideAllRadii()
    {
        foreach (var circle in _activeRadii) if (circle != null) circle.Hide();
        _activeRadii.Clear();
    }

    private Vector2Int GetTargetCell()
    {
        Vector3 mouse = Input.mousePosition;
        mouse.z = -_camera.transform.position.z;
        return MapManager.Instance.WorldToGrid(_camera.ScreenToWorldPoint(mouse));
    }

    private void UpdateGhostPosition()
    {
        Vector2Int cell = GetTargetCell();
        _ghost.transform.position = MapManager.Instance.GridToWorld(cell);

        bool canPlace = CanPlaceAt(cell);
        if (CurrentSelection.IsMine && GetCurrentMineCount() >= maxMines) canPlace = false;

        // МУТАТОР «ЖАДНОСТЬ»: если с мутатором ресурсов уже не хватает — призрак краснеет
        if (canPlace && _currentScaledCosts != null && !_resources.CanAfford(_currentScaledCosts)) canPlace = false;

        _ghostRenderer.color = canPlace ? validColor : invalidColor;
        if (_currentGhostRadius > 0f) _ghostRadius.Show(_currentGhostRadius);
    }

    public bool CanPlaceAt(Vector2Int cell)
    {
        if (!MapManager.Instance.InBounds(cell)) return false;
        if (Vector2.Distance(transform.position, MapManager.Instance.GridToWorld(cell)) > buildRadius) return false;
        if (BuildingManager.Instance != null && BuildingManager.Instance.IsOccupied(cell)) return false;
        return MapManager.Instance.GetTile(cell).Type == TileType.Empty;
    }

    private void TryPlaceBuilding()
    {
        Vector2Int cell = GetTargetCell();
        if (!CanPlaceAt(cell) || (CurrentSelection.IsMine && GetCurrentMineCount() >= maxMines)) return;
        if (_currentScaledCosts == null) return;

        // Списываем масштабированную цену (учитывает мутатор «Жадность»)
        if (_resources.Spend(_currentScaledCosts))
        {
            Vector3 world = MapManager.Instance.GridToWorld(cell);
            GameObject go = Instantiate(CurrentSelection.Prefab, world, Quaternion.identity);
            Building b = go.GetComponent<Building>();
            if (b != null)
            {
                b.GridPosition = cell;
                // Запоминаем именно масштабированную цену: возврат 50% при сносе
                // считается от реально потраченного, а не от базовой цены
                b.SetBuildCosts(_currentScaledCosts);
                b.OnPlaced(); // внутри Register — оттуда слушает туториал (OnBuildingRegistered)
            }

            RefreshActiveRadii();
            if (!_resources.CanAfford(_currentScaledCosts)) ClearSelection();
        }
    }

    public void TryDemolish(Vector2Int cell)
    {
        if (BuildingManager.Instance == null) return;
        Building b = BuildingManager.Instance.GetBuilding(cell);
        if (b != null) b.Demolish();
    }
}
