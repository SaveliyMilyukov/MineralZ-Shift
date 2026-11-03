using UnityEngine;

[RequireComponent(typeof(PlayerCharacter))]
public class PlayerController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private KeyCode digKey = KeyCode.Space;
    [SerializeField] private int digMouseButton = 0;

    [Header("Dig Highlight")]
    [SerializeField] private SpriteRenderer digHighlight;
    [SerializeField] private Color inRangeColor = new Color(0.3f, 1f, 0.3f, 0.5f);
    [SerializeField] private Color outOfRangeColor = new Color(1f, 0.3f, 0.3f, 0.35f);
    [SerializeField] private Color invalidColor = new Color(1f, 1f, 1f, 0.15f);

    private PlayerCharacter _character;
    private Camera _camera;

    void Awake()
    {
        _character = GetComponent<PlayerCharacter>();
        _camera = Camera.main;
    }

    void Update()
    {
        HandleMovementInput();
        HandleDigInput();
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

    private void HandleDigInput()
    {
        if (_camera == null || MapManager.Instance == null) return;

        Vector3 mouseWorld = _camera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorld.z = 0f;
        Vector2Int cursorCell = MapManager.Instance.WorldToGrid(mouseWorld);

        UpdateHighlight(cursorCell);

        bool digPressed = Input.GetKeyDown(digKey) || Input.GetMouseButtonDown(digMouseButton);
        if (!digPressed) return;

        Vector2Int target = ResolveDigTarget(cursorCell);
        _character.TryDigAt(target);
    }

    private Vector2Int ResolveDigTarget(Vector2Int cursorCell)
    {
        // 1. Курсор в радиусе и цель разрушаема — копаем прямо её
        TileData cursorTile = MapManager.Instance.GetTile(cursorCell);
        if (cursorTile.IsDestructible && _character.CanReach(cursorCell))
            return cursorCell;

        // 2. Идём от игрока к курсору, ищем первую разрушаемую клетку в радиусе
        Vector2Int playerCell = _character.GridPosition;
        Vector2Int delta = cursorCell - playerCell;
        int steps = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
        if (steps <= 0) return cursorCell;

        for (int i = 1; i <= steps; i++)
        {
            float t = (float)i / steps;
            Vector2Int cell = new Vector2Int(
                Mathf.RoundToInt(Mathf.Lerp(playerCell.x, cursorCell.x, t)),
                Mathf.RoundToInt(Mathf.Lerp(playerCell.y, cursorCell.y, t))
            );

            if (cell == playerCell) continue;
            if (!_character.CanReach(cell)) break;

            TileData tile = MapManager.Instance.GetTile(cell);
            if (tile.IsDestructible) return cell;
            if (!tile.IsWalkable) break;
        }

        return cursorCell; // не нашли — вернём курсор, TryDigAt молча провалится
    }

    private void UpdateHighlight(Vector2Int cell)
    {
        if (digHighlight == null) return;
        if (MapManager.Instance == null) return;

        digHighlight.transform.position = MapManager.Instance.GridToWorld(cell);

        TileData tile = MapManager.Instance.GetTile(cell);
        if (!tile.IsDestructible)
            digHighlight.color = invalidColor;
        else if (_character.CanReach(cell))
            digHighlight.color = inRangeColor;
        else
            digHighlight.color = outOfRangeColor;
    }
}