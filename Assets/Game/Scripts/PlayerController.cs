using UnityEngine;

[RequireComponent(typeof(PlayerCharacter))]
public class PlayerController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private int digMouseButton = 0;
    [SerializeField] private float digCooldown = 0.25f;
    [SerializeField] private float digRadius = 2.5f;

    [Header("Line Renderer Visuals")]
    [SerializeField] private LineRenderer rayLine; 

    [Header("Dig Highlight")]
    [SerializeField] private SpriteRenderer digHighlight;
    [SerializeField] private Color validColor = new Color(0.3f, 1f, 0.3f, 0.5f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.35f);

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
        // Блокировка ввода, если открыт UI шахты
        if (MineUI.Instance != null && MineUI.Instance.IsOpen)
        {
            _character.SetMoveInput(Vector2.zero);
            if (digHighlight != null) digHighlight.enabled = false;
            if (rayLine != null) rayLine.enabled = false;
            return;
        }

        HandleMovementInput();
        HandleActionInput();
    }

    private void HandleMovementInput()
    {
        float x = 0f, y = 0f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))    y += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))  y -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))  x -= 1f;
        _character.SetMoveInput(new Vector2(x, y));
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

        // Проверка прямого наведения мыши на здание (для открытия UI шахты)
        if (Input.GetMouseButtonDown(0))
        {
            Collider2D col = Physics2D.OverlapPoint(mouseWorld);
            if (col != null)
            {
                Mine mine = col.GetComponentInParent<Mine>();
                if (mine != null)
                {
                    if (MineUI.Instance != null) MineUI.Instance.OpenPanel(mine);
                    return; // Прерываем, чтобы не копать
                }
            }
        }

        Vector2Int hitCell = UpdateRayAndGetHitCell(mouseWorld);
        UpdateHighlight(hitCell);

        // Взаимодействие с воротами (ПКМ)
        if (Input.GetMouseButtonDown(1) && hitCell.x != -999)
        {
            Building b = BuildingManager.Instance != null ? BuildingManager.Instance.GetBuilding(hitCell) : null;
            if (b is Gate gate)
            {
                gate.Toggle();
                return;
            }
        }

        // Копание (ЛКМ)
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
        else
        {
            _digTimer = 0f;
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
            
            if (MapManager.Instance.IsSolid(cell) || (BuildingManager.Instance != null && BuildingManager.Instance.IsOccupied(cell)))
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

    private void UpdateHighlight(Vector2Int cell)
    {
        if (digHighlight == null) return;

        if (cell.x != -999)
        {
            digHighlight.enabled = true;
            digHighlight.transform.position = MapManager.Instance.GridToWorld(cell);

            TileData tile = MapManager.Instance.GetTile(cell);
            Building b = BuildingManager.Instance != null ? BuildingManager.Instance.GetBuilding(cell) : null;

            if (b != null)
            {
                if (b is Mine) digHighlight.color = validColor;
                else digHighlight.color = invalidColor;
            }
            else if (tile.IsDestructible || tile.IsVein)
                digHighlight.color = validColor;
            else
                digHighlight.color = invalidColor;
        }
        else
        {
            digHighlight.enabled = false;
        }
    }
}