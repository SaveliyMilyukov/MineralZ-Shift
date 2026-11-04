using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public class PlayerCharacter : MonoBehaviour, IDamageable
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("Health")]
    [SerializeField] private int maxHealth = 10;

    [Header("Dig")]
    [SerializeField] private int digDamage = 1;
    [SerializeField] private int digRangeCells = 1;
    [SerializeField] private int mineAmountPerHit = 1;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsAlive => CurrentHealth > 0;
    public int DigDamage => digDamage;
    public int DigRangeCells => digRangeCells;

    public Vector2Int GridPosition
    {
        get
        {
            if (MapManager.Instance != null)
                return MapManager.Instance.WorldToGrid(transform.position);
            return new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.y));
        }
    }

    private Vector2 _moveInput;
    private Rigidbody2D _rb;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        CurrentHealth = maxHealth;
    }

    void Start()
    {
        Vector2Int spawn = new Vector2Int(0, 0);
        if (MapManager.Instance != null)
        {
            spawn = new Vector2Int(MapManager.Instance.Width / 2, MapManager.Instance.Height / 2);
            spawn = MapManager.Instance.FindNearestWalkable(spawn);
        }
        SetGridPosition(spawn);
    }

    public void SetGridPosition(Vector2Int pos)
    {
        Vector3 world = MapManager.Instance != null
            ? MapManager.Instance.GridToWorld(pos)
            : new Vector3(pos.x, pos.y, 0f);

        _rb.position = world;
        _rb.velocity = Vector2.zero;
        transform.position = world;
    }

    public void SetMoveInput(Vector2 input)
    {
        _moveInput = input;
        if (_moveInput.sqrMagnitude > 1f)
            _moveInput.Normalize();
    }

    void FixedUpdate()
    {
        if (!IsAlive)
        {
            _rb.velocity = Vector2.zero;
            return;
        }
        _rb.velocity = _moveInput * moveSpeed;
    }

    public bool CanReach(Vector2Int target)
    {
        if (!IsAlive) return false;
        if (MapManager.Instance == null) return false;
        if (!MapManager.Instance.InBounds(target)) return false;

        Vector2Int playerCell = GridPosition;
        Vector2Int delta = target - playerCell;
        int maxDist = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
        return maxDist > 0 && maxDist <= digRangeCells;
    }

    /// <summary>
    /// Если цель — жила, добывает руду. Иначе — разрушает стену.
    /// </summary>
    public bool TryDigAt(Vector2Int target)
    {
        if (!CanReach(target)) return false;
        if (MapManager.Instance == null) return false;

        TileData tile = MapManager.Instance.GetTile(target);

        if (tile.IsVein)
            return MapManager.Instance.MineVein(target, mineAmountPerHit);

        return MapManager.Instance.DamageTile(target, digDamage);
    }

    public void TakeDamage(int amount)
    {
        if (!IsAlive) return;
        CurrentHealth -= amount;
        if (CurrentHealth <= 0)
        {
            CurrentHealth = 0;
            Die();
        }
    }

    public void Heal(int amount)
    {
        if (!IsAlive) return;
        CurrentHealth = Mathf.Min(CurrentHealth + amount, maxHealth);
    }

    protected virtual void Die()
    {
        Debug.Log($"{name} died");
        gameObject.SetActive(false);
    }
}