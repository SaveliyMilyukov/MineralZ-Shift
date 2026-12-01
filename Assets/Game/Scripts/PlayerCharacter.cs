using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public class PlayerCharacter : MonoBehaviour, IDamageable
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float sprintMultiplier = 1.5f;

    [Header("Stamina")]
    [SerializeField] private float maxStamina = 5f;
    [SerializeField] private float staminaDrainRate = 1.5f;
    [SerializeField] private float staminaRegenRate = 1f;
    [SerializeField] private float staminaRegenDelay = 0.5f;

    [Header("Health")]
    [SerializeField] private int maxHealth = 10;

    [Header("Dig")]
    [SerializeField] private int digDamage = 1;
    [SerializeField] private float digRadius = 2.5f;
    [SerializeField] private int mineAmountPerHit = 1;
    [Tooltip("Задержка между ударами копания (в секундах). Чем меньше, тем быстрее копает.")]
    [SerializeField] private float digCooldown = 0.25f;

    [Header("Visuals (Flip)")]
    [SerializeField] private SpriteRenderer visualRenderer;
    [SerializeField] private bool spriteFacesRight = true;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsAlive => CurrentHealth > 0;
    public float CurrentStamina { get; private set; }
    public float MaxStamina => maxStamina;
    public float DigCooldown => digCooldown;

    /// Фактический кулдаун копания: база × мутатор «Закалённая порода».
    /// PlayerController читает именно его — множитель живёт в одном месте.
    public float EffectiveDigCooldown => digCooldown * MutatorSystem.Mods.DigCooldownMult;

    public Vector2Int GridPosition
    {
        get
        {
            if (MapManager.Instance != null) return MapManager.Instance.WorldToGrid(transform.position);
            return new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.y));
        }
    }

    private Vector2 _moveInput;
    private bool _wantsToSprint;
    private bool _isSprinting;
    private float _regenTimer;
    private Rigidbody2D _rb;
    private Collider2D _collider;
    private Camera _camera;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _collider = GetComponent<Collider2D>();
        CurrentHealth = maxHealth;
        CurrentStamina = maxStamina;
        _camera = Camera.main;

        if (visualRenderer == null) visualRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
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
        Vector3 world = MapManager.Instance != null ? MapManager.Instance.GridToWorld(pos) : new Vector3(pos.x, pos.y, 0f);
        _rb.position = world;
        _rb.velocity = Vector2.zero;
        transform.position = world;
    }

    public void SetMoveInput(Vector2 input)
    {
        _moveInput = input;
        if (_moveInput.sqrMagnitude > 1f) _moveInput.Normalize();
    }

    public void SetSprint(bool sprint) => _wantsToSprint = sprint;

    public void SetDigging(bool isDigging)
    {
        if (animator != null) animator.SetBool("IsDigging", isDigging);
    }

    void Update()
    {
        if (visualRenderer != null && _camera != null)
        {
            Vector3 mouseWorld = _camera.ScreenToWorldPoint(Input.mousePosition);
            if (mouseWorld.x > transform.position.x) visualRenderer.flipX = !spriteFacesRight;
            else if (mouseWorld.x < transform.position.x) visualRenderer.flipX = spriteFacesRight;
        }
        
        if (animator != null && _rb != null) 
            animator.SetFloat("Speed", _rb.velocity.magnitude);
    }

    void FixedUpdate()
    {
        if (!IsAlive) { _rb.velocity = Vector2.zero; return; }
        bool isMoving = _moveInput.sqrMagnitude > 0.01f;
        
        if (_wantsToSprint && isMoving && CurrentStamina > 0)
        {
            _isSprinting = true;
            // Мутатор «Голод»: стамина тратится быстрее
            CurrentStamina -= staminaDrainRate * MutatorSystem.Mods.StaminaDrainMult * Time.fixedDeltaTime;
            _regenTimer = staminaRegenDelay;
            if (CurrentStamina <= 0) { CurrentStamina = 0; _isSprinting = false; }
        }
        else
        {
            _isSprinting = false;
            if (_regenTimer > 0) _regenTimer -= Time.fixedDeltaTime;
            // Мутатор «Голод»: стамина восстанавливается медленнее
            else CurrentStamina = Mathf.Min(CurrentStamina + staminaRegenRate * MutatorSystem.Mods.StaminaRegenMult * Time.fixedDeltaTime, maxStamina);
        }

        // Мутатор «Песчаная буря»: скорость игрока снижается
        float currentSpeed = moveSpeed * MutatorSystem.Mods.PlayerSpeedMult * (_isSprinting ? sprintMultiplier : 1f);
        _rb.velocity = _moveInput * currentSpeed;
    }

    public bool TryDigAt(Vector2Int target)
    {
        if (!IsAlive || MapManager.Instance == null) return false;
        Vector3 cellWorld = MapManager.Instance.GridToWorld(target);
        if (Vector2.Distance(transform.position, cellWorld) > digRadius + 0.2f) return false;

        TileData tile = MapManager.Instance.GetTile(target);
        if (tile.IsVein) return MapManager.Instance.MineVein(target, mineAmountPerHit);
        return MapManager.Instance.DamageTile(target, digDamage);
    }

    public void TakeDamage(int amount)
    {
        if (!IsAlive) return;
        CurrentHealth -= amount;
        if (CurrentHealth <= 0) { CurrentHealth = 0; Die(); }
    }

    public void Heal(int amount)
    {
        if (!IsAlive) return;
        CurrentHealth = Mathf.Min(CurrentHealth + amount, maxHealth);
    }

    protected virtual void Die()
    {
        Debug.Log($"{name} died");
        StartCoroutine(DieRoutine());
    }

    private IEnumerator DieRoutine()
    {
        if (animator != null) animator.SetTrigger("Die");

        if (_collider != null) _collider.enabled = false;
        if (_rb != null) _rb.velocity = Vector2.zero;

        // Отключаем управление
        var controller = GetComponent<PlayerController>();
        if (controller != null) controller.enabled = false;

        this.enabled = false;

        yield return new WaitForSeconds(1.5f); // Ждем анимацию
        gameObject.SetActive(false);
    }
}
