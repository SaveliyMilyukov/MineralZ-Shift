using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(PlayerCharacter))]
public class PlayerController : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("Mouse button for digging and demolishing (hold to dig, click to demolish).")]
    [SerializeField] private int _digMouseButton = 0;
    [Tooltip("Key that interacts with buildings: opens Mine panel, opens Upgrade panel.")]
    [SerializeField] private KeyCode _interactKey = KeyCode.E;
    [Tooltip("Mouse button that exits demolish mode.")]
    [SerializeField] private int _cancelMouseButton = 1;
    [Tooltip("Mouse button that toggles Gates (open/close). Works in normal mode only.")]
    [SerializeField] private int _gateMouseButton = 1;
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
    [Tooltip("Highlight color for buildings in non-demolish mode.")]
    [SerializeField] private Color buildingColor = new Color(0.4f, 0.7f, 1f, 0.5f);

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
            _character.SetDigging(false);
            if (digHighlight != null) digHighlight.enabled = false;
            if (rayLine != null) rayLine.enabled = false;
            return;
        }

        // Movement stays responsive even if the pointer is over UI (only pointer-actions get filtered).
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

        bool placingBuilding = _builder != null && _builder.CurrentSelection != null;
        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        if (placingBuilding)
        {
            _character.SetDigging(false);
            if (digHighlight != null) digHighlight.enabled = false;
            if (rayLine != null) rayLine.enabled = false;
            return;
        }

        // ==================== DEMOLISH MODE ====================
        if (IsDemolishMode)
        {
            if (Input.GetMouseButtonDown(_cancelMouseButton))
            {
                SetDemolishMode(false);
                return;
            }

            _character.SetDigging(false);

            if (pointerOverUI)
            {
                if (digHighlight != null) digHighlight.enabled = false;
                if (rayLine != null) rayLine.enabled = false;
                return;
            }

            bool inRange = Vector2.Distance(transform.position, MapManager.Instance.GridToWorld(mouseCell)) <= digRadius + 0.5f;
            bool hasBuilding = BuildingManager.Instance.IsOccupied(mouseCell);

            UpdateHighlight(mouseCell, inRange && hasBuilding ? demolishColor : invalidColor);

            if (rayLine != null)
            {
                rayLine.enabled = true;
                rayLine.SetPosition(0, transform.position);
                rayLine.SetPosition(1, MapManager.Instance.GridToWorld(mouseCell));
            }

            if (Input.GetMouseButtonDown(_digMouseButton) && inRange && hasBuilding)
                _builder.TryDemolish(mouseCell);
            return;
        }

        // ==================== TARGET SELECTION ====================
        // If cursor is on a building cell - that building wins. Otherwise raycast (for digging).
        Building mouseBuilding = BuildingManager.Instance.GetBuilding(mouseCell);
        Vector2Int hitCell;
        Building hitBuilding;
        Vector3 lineEndPoint;

        if (mouseBuilding != null)
        {
            hitCell = mouseCell;
            hitBuilding = mouseBuilding;
            lineEndPoint = MapManager.Instance.GridToWorld(mouseCell);
        }
        else
        {
            hitCell = RaycastHitCell(mouseWorld, out lineEndPoint);
            hitBuilding = hitCell.x != -999 ? BuildingManager.Instance.GetBuilding(hitCell) : null;
        }

        // ==================== VISUALS ====================
        if (pointerOverUI)
        {
            if (digHighlight != null) digHighlight.enabled = false;
            if (rayLine != null) rayLine.enabled = false;
        }
        else
        {
            UpdateHighlight(hitCell, GetHighlightColor(hitCell, hitBuilding));
            if (rayLine != null)
            {
                rayLine.enabled = true;
                rayLine.SetPosition(0, transform.position);
                rayLine.SetPosition(1, lineEndPoint);
            }
        }

        // ==================== RMB: toggle Gates ====================
        if (!pointerOverUI && Input.GetMouseButtonDown(_gateMouseButton) && hitBuilding is Gate gate)
        {
            gate.Toggle();
            return;
        }

        // ==================== E: interact with building ====================
        if (!pointerOverUI && Input.GetKeyDown(_interactKey) && hitBuilding != null)
        {
            if (hitBuilding is Mine mine)
            {
                if (MineUI.Instance != null) MineUI.Instance.OpenPanel(mine);
                return;
            }
            if (hitBuilding is Gate gateByKey)
            {
                gateByKey.Toggle();
                return;
            }
            // Other buildings (with upgrades) handled by UpgradeInteractor.
        }

        // ==================== LMB: digging ====================
        // UpgradeInteractor already consumed this frame's LMB click on a building - never dig with it.
        if (UpgradeInteractor.BuildingClickConsumed)
        {
            _digTimer = 0f;
            _character.SetDigging(false);
            return;
        }

        bool canDig = !pointerOverUI && Input.GetMouseButton(_digMouseButton)
                      && hitCell.x != -999 && hitBuilding == null;

        if (canDig)
        {
            _character.SetDigging(true);
            _digTimer -= Time.deltaTime;
            if (_digTimer <= 0f)
            {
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

    private Vector2Int RaycastHitCell(Vector3 mouseWorld, out Vector3 lineEndPoint)
    {
        Vector2 playerPos = transform.position;
        Vector2 dir = ((Vector2)mouseWorld - playerPos).normalized;
        Vector2Int hitCell = new Vector2Int(-999, -999);
        lineEndPoint = mouseWorld;

        for (float d = 0.2f; d <= digRadius; d += 0.1f)
        {
            Vector2 p = playerPos + dir * d;
            Vector2Int cell = MapManager.Instance.WorldToGrid(p);

            bool solid = MapManager.Instance.IsSolid(cell);
            Building b = solid ? null : BuildingManager.Instance.GetBuilding(cell);
            bool buildingBlocks = b != null && b.IsBlockingPath;

            if (solid || buildingBlocks)
            {
                hitCell = cell;
                lineEndPoint = MapManager.Instance.GridToWorld(cell);
                break;
            }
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

    private Color GetHighlightColor(Vector2Int cell, Building building)
    {
        if (building != null) return buildingColor;
        TileData tile = MapManager.Instance.GetTile(cell);
        if (tile.IsDestructible || tile.IsVein) return validColor;
        return invalidColor;
    }
}
