using UnityEngine;

[RequireComponent(typeof(PlayerCharacter))]
public class PlayerController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private int digMouseButton = 0;
    [SerializeField] private float digCooldown = 0.25f;
    [SerializeField] private float digRadius = 2.5f;
    [SerializeField] private KeyCode sprintKey = KeyCode.LeftShift;

    [Header("Line Renderer Visuals")]
    [SerializeField] private LineRenderer rayLine; 
    [SerializeField] private Material normalLineMaterial; 
    [SerializeField] private Material demolishLineMaterial; 

    [Header("Dig Highlight")]
    [SerializeField] private SpriteRenderer digHighlight;
    [SerializeField] private Color validColor = new Color(0.3f, 1f, 0.3f, 0.5f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.35f);
    [SerializeField] private Color demolishColor = new Color(1f, 0.2f, 0.2f, 0.6f);

    public bool IsDemolishMode { get; private set; } = false;

    private PlayerCharacter _character;
    private PlayerBuilder _builder;
    private Camera _camera;
    private float _digTimer = 0f;

    void Awake()
    {
        _character = GetComponent<PlayerCharacter>();
        _builder = GetComponent<PlayerBuilder>();
        _camera = Camera.main;
    }

    void Update()
    {
        if (MineUI.Instance != null && MineUI.Instance.IsOpen)
        {
            _character.SetMoveInput(Vector2.zero);
            _character.SetSprint(false);
            if (digHighlight != null) digHighlight.enabled = false;
            if (rayLine != null) rayLine.enabled = false;
            return;
        }

        // Отмена сноса только по ПКМ
        if (Input.GetMouseButtonDown(1) && IsDemolishMode)
        {
            SetDemolishMode(false);
        }

        HandleMovementInput();
        HandleActionInput();
    }

    // --- НОВЫЕ МЕТОДЫ ДЛЯ СНОСА ---
    public void ToggleDemolishMode()
    {
        SetDemolishMode(!IsDemolishMode);
    }

    public void SetDemolishMode(bool state)
    {
        IsDemolishMode = state;
        if (rayLine != null)
            rayLine.material = IsDemolishMode ? demolishLineMaterial : normalLineMaterial;

        if (IsDemolishMode && _builder != null && _builder.CurrentSelection != null)
            _builder.ClearSelection();
    }
    // -----------------------------

    private void HandleMovementInput()
    {
        float x = 0f, y = 0f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))    y += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))  y -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))  x -= 1f;
        
        _character.SetMoveInput(new Vector2(x, y));
        _character.SetSprint(Input.GetKey(sprintKey));
    }

    private void HandleActionInput()
    {
        if (_camera == null || MapManager.Instance == null) return;

        Vector3 mouseWorld = _camera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorld.z = 0f;

        bool isBuilding = _builder != null && _builder.CurrentSelection != null;
        
        if (isBuilding)
        {
            if (digHighlight != null) digHighlight.enabled = false;
            if (rayLine != null) rayLine.enabled = false;
            return;
        }

        Vector2Int hitCell = UpdateRayAndGetHitCell(mouseWorld);

        if (IsDemolishMode)
        {
            UpdateDemolishHighlight(hitCell);
            
            if (Input.GetMouseButtonDown(0) && hitCell.x != -999)
            {
                if (_builder != null) _builder.TryDemolish(hitCell);
                // Режим сноса БОЛЬШЕ НЕ СБРАСЫВАЕТСЯ ЗДЕСЬ
            }
            return; 
        }

        UpdateDigHighlight(hitCell);

        // ... (остальной код открытия шахты, ворот и копания без изменений) ...
        if (Input.GetMouseButtonDown(0) && hitCell.x != -999)
        {
            Building b = BuildingManager.Instance.GetBuilding(hitCell);
            if (b is Mine mine)
            {
                if (MineUI.Instance != null) MineUI.Instance.OpenPanel(mine);
                return; 
            }
        }

        if (Input.GetMouseButtonDown(1) && hitCell.x != -999)
        {
            Building b = BuildingManager.Instance != null ? BuildingManager.Instance.GetBuilding(hitCell) : null;
            if (b is Gate gate) { gate.Toggle(); return; }
        }

        bool digHeld = Input.GetMouseButton(digMouseButton);
        if (Input.GetMouseButtonDown(digMouseButton)) _digTimer = 0f;

        if (digHeld && hitCell.x != -999)
        {
            _digTimer -= Time.deltaTime;
            if (_digTimer <= 0f)
            {
                _digTimer = digCooldown;
                _character.TryDigAt(hitCell);
            }
        }
        else { _digTimer = 0f; }
    }

    private Vector2Int UpdateRayAndGetHitCell(Vector3 mouseWorld)
    {
        Vector2 playerPos = transform.position;
        Vector2 dir = ((Vector2)mouseWorld - playerPos).normalized;
        Vector2Int hitCell = new Vector2Int(-999, -999);
        Vector3 lineEndPoint = mouseWorld;

        for (float d = 0.2f; d <= digRadius; d += 0.1f)
        {
            Vector2 p = playerPos + dir * d;
            Vector2Int cell = MapManager.Instance.WorldToGrid(p);
            
            if (IsDemolishMode)
            {
                if (BuildingManager.Instance != null && BuildingManager.Instance.IsOccupied(cell))
                {
                    hitCell = cell; lineEndPoint = MapManager.Instance.GridToWorld(cell); break;
                }
            }
            else
            {
                if (MapManager.Instance.IsSolid(cell) || (BuildingManager.Instance != null && BuildingManager.Instance.IsOccupied(cell)))
                {
                    hitCell = cell; lineEndPoint = MapManager.Instance.GridToWorld(cell); break;
                }
            }
        }

        if (rayLine != null)
        {
            rayLine.enabled = true;
            rayLine.SetPosition(0, playerPos);
            rayLine.SetPosition(1, lineEndPoint);
        }
        return hitCell;
    }

    private void UpdateDigHighlight(Vector2Int cell)
    {
        if (digHighlight == null) return;
        if (cell.x == -999) { digHighlight.enabled = false; return; }
        digHighlight.enabled = true;
        digHighlight.transform.position = MapManager.Instance.GridToWorld(cell);

        TileData tile = MapManager.Instance.GetTile(cell);
        Building b = BuildingManager.Instance != null ? BuildingManager.Instance.GetBuilding(cell) : null;

        if (b != null) digHighlight.color = demolishColor;
        else if (tile.IsDestructible || tile.IsVein) digHighlight.color = validColor;
        else digHighlight.color = invalidColor;
    }

    private void UpdateDemolishHighlight(Vector2Int cell)
    {
        if (digHighlight == null) return;
        if (cell.x == -999) { digHighlight.enabled = false; return; }
        digHighlight.enabled = true;
        digHighlight.transform.position = MapManager.Instance.GridToWorld(cell);
        digHighlight.color = demolishColor; 
    }
}