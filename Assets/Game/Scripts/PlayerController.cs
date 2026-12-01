using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(PlayerCharacter))]
public class PlayerController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private int digMouseButton = 0;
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
        // Блокировка ввода при открытом UI шахты
        if (MineUI.Instance != null && MineUI.Instance.IsOpen)
        {
            _character.SetMoveInput(Vector2.zero);
            _character.SetSprint(false);
            _character.SetDigging(false);
            if (digHighlight != null) digHighlight.enabled = false;
            if (rayLine != null) rayLine.enabled = false;
            return;
        }

        // Блокировка, если мышка над UI
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            // ФИКС: Останавливаем персонажа, чтобы он не "уезжал" по инерции
            _character.SetMoveInput(Vector2.zero);
            _character.SetSprint(false);
            _character.SetDigging(false);
            
            if (digHighlight != null) digHighlight.enabled = false;
            if (rayLine != null) rayLine.enabled = false;
            return; 
        }

        if (Input.GetMouseButtonDown(1) && IsDemolishMode) SetDemolishMode(false);

        HandleMovementInput();
        HandleActionInput();
    }

    public void ToggleDemolishMode() => SetDemolishMode(!IsDemolishMode);

    public void SetDemolishMode(bool state)
    {
        IsDemolishMode = state;
        if (rayLine != null)
            rayLine.material = IsDemolishMode ? demolishLineMaterial : normalLineMaterial;

        if (IsDemolishMode && _builder != null && _builder.CurrentSelection != null)
            _builder.ClearSelection();
    }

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
        Vector2Int mouseCell = MapManager.Instance.WorldToGrid(mouseWorld);
        
        bool isBuilding = _builder != null && _builder.CurrentSelection != null;
        if (isBuilding)
        {
            _character.SetDigging(false);
            if (digHighlight != null) digHighlight.enabled = false;
            if (rayLine != null) rayLine.enabled = false;
            return;
        }

        // --- РЕЖИМ СНОСА ---
        if (IsDemolishMode)
        {
            _character.SetDigging(false);

            bool inRange = Vector2.Distance(transform.position, MapManager.Instance.GridToWorld(mouseCell)) <= digRadius + 0.5f;
            bool hasBuilding = BuildingManager.Instance.IsOccupied(mouseCell);

            UpdateHighlight(mouseCell, inRange && hasBuilding ? demolishColor : invalidColor);

            if (rayLine != null)
            {
                rayLine.enabled = true;
                rayLine.SetPosition(0, transform.position);
                rayLine.SetPosition(1, MapManager.Instance.GridToWorld(mouseCell));
            }

            if (Input.GetMouseButtonDown(0) && inRange && hasBuilding)
            {
                _builder.TryDemolish(mouseCell);
            }
            return; 
        }
        // ------------------

        Vector2Int hitCell = UpdateRayAndGetHitCell(mouseWorld);

        UpdateHighlight(hitCell, GetHighlightColor(hitCell));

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
            Building b = BuildingManager.Instance.GetBuilding(hitCell);
            if (b is Gate gate) { gate.Toggle(); return; }
        }

        bool digHeld = Input.GetMouseButton(digMouseButton);
        if (Input.GetMouseButtonDown(digMouseButton)) _digTimer = 0f;

        if (digHeld && hitCell.x != -999)
        {
            _character.SetDigging(true);
            
            _digTimer -= Time.deltaTime;
            if (_digTimer <= 0f)
            {
                // Мутатор «Закалённая порода»: копание медленнее (множитель в EffectiveDigCooldown)
                _digTimer = _character.EffectiveDigCooldown;
                _character.TryDigAt(hitCell);
            }
        }
        else 
        { 
            _digTimer = 0f; 
            _character.SetDigging(false);
        }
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
            
            if (MapManager.Instance.IsSolid(cell) || BuildingManager.Instance.IsOccupied(cell))
            {
                hitCell = cell; 
                lineEndPoint = MapManager.Instance.GridToWorld(cell); 
                break;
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

    private void UpdateHighlight(Vector2Int cell, Color color)
    {
        if (digHighlight == null) return;
        if (cell.x == -999) { digHighlight.enabled = false; return; }
        digHighlight.enabled = true;
        digHighlight.transform.position = MapManager.Instance.GridToWorld(cell);
        digHighlight.color = color;
    }

    private Color GetHighlightColor(Vector2Int cell)
    {
        TileData tile = MapManager.Instance.GetTile(cell);
        Building b = BuildingManager.Instance.GetBuilding(cell);

        if (b != null) return demolishColor;
        if (tile.IsDestructible || tile.IsVein) return validColor;
        return invalidColor;
    }
}
