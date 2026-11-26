using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public class Enemy : MonoBehaviour, IDamageable, IPoolable
{
    [Header("Stats")]
    [SerializeField] protected float moveSpeed = 2.5f;
    [SerializeField] protected int maxHealth = 3;
    [SerializeField] protected int currentHealth;
    [SerializeField] protected int attackDamage = 1;
    [SerializeField] protected float attackCooldown = 1f;
    [SerializeField] protected float attackRange = 1.0f;
    [SerializeField] protected float repathInterval = 0.3f;
    [SerializeField] protected float waypointThreshold = 0.2f;
    [SerializeField] protected float targetScanInterval = 1f;

    [Header("Visuals")]
    [SerializeField] protected SpriteRenderer visualRenderer;
    [SerializeField] protected bool spriteFacesRight = true;

    public event Action<Enemy> OnDeath;

    protected float speedMultiplier = 1f; // НОВОЕ: Для замедления
    protected float slowTimer = 0f;

    protected Transform target;
    protected IDamageable targetDamageable;
    protected Pathfinding pathfinding;
    protected List<Vector2Int> currentPath;
    protected int pathIndex;
    protected float attackTimer;
    protected float repathTimer;
    protected float targetScanTimer;
    protected Vector2Int lastTargetGridPos;
    protected Rigidbody2D rb;
    protected Vector2 moveInput;
    
    protected WorldStatusBar _statusBar;

    public bool IsAlive => currentHealth > 0;
    public Transform Target => target;
    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;

    public Vector2Int GridPosition
    {
        get
        {
            if (MapManager.Instance != null) return MapManager.Instance.WorldToGrid(transform.position);
            return new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.y));
        }
    }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (visualRenderer == null) visualRenderer = GetComponentInChildren<SpriteRenderer>();
        _statusBar = GetComponentInChildren<WorldStatusBar>();
        if (_statusBar == null) _statusBar = gameObject.AddComponent<WorldStatusBar>();
        _statusBar.Initialize();
    }

    public virtual void Initialize(Transform defaultTarget)
    {
        this.target = defaultTarget;
        this.targetDamageable = defaultTarget != null ? defaultTarget.GetComponent<IDamageable>() : null;
        currentHealth = maxHealth;

        if (pathfinding == null && MapManager.Instance != null) pathfinding = new Pathfinding(MapManager.Instance);
        FindClosestTarget();
    }

    public virtual void OnSpawn()
    {
        currentHealth = maxHealth;
        target = null;
        OnDeath = null;
        currentPath = null;
        attackTimer = 0f;
        repathTimer = 0f;
        targetScanTimer = 0f;
        speedMultiplier = 1f;
        slowTimer = 0f;
        moveInput = Vector2.zero;
        rb.velocity = Vector2.zero;
    }

    public virtual void OnDespawn() => OnDeath = null;

    // НОВЫЙ МЕТОД: Замедление
    public void ApplySlow(float multiplier, float duration)
    {
        if (speedMultiplier > multiplier || slowTimer <= 0)
            speedMultiplier = multiplier;
        
        slowTimer = Mathf.Max(slowTimer, duration);
    }

    protected virtual void Update()
    {
        if (!IsAlive) return;
        if (MapManager.Instance == null) { moveInput = Vector2.zero; return; }

        _statusBar?.UpdateBars(currentHealth, maxHealth, 0, 0, 0, 0);

        // Таймер замедления
        if (slowTimer > 0)
        {
            slowTimer -= Time.deltaTime;
            if (slowTimer <= 0) speedMultiplier = 1f;
        }

        attackTimer -= Time.deltaTime;
        repathTimer -= Time.deltaTime;
        targetScanTimer -= Time.deltaTime;

        if (targetScanTimer <= 0f || target == null || (targetDamageable != null && !targetDamageable.IsAlive))
        {
            targetScanTimer = targetScanInterval;
            FindClosestTarget();
        }

        if (target == null) { moveInput = Vector2.zero; return; }

        float dist = Vector2.Distance(transform.position, target.position);
        if (dist <= attackRange)
        {
            moveInput = Vector2.zero;
            TryAttack();
            return;
        }

        Vector2Int targetGrid = MapManager.Instance.WorldToGrid(target.position);
        if (repathTimer <= 0f || targetGrid != lastTargetGridPos)
        {
            lastTargetGridPos = targetGrid;
            Repath();
        }

        FollowPath();
    }

    protected virtual void FindClosestTarget()
    {
        PlayerCharacter player = FindFirstObjectByType<PlayerCharacter>();
        float minDist = (player != null && player.IsAlive) ? Vector2.Distance(transform.position, player.transform.position) : float.MaxValue;
        Transform bestTarget = (player != null && player.IsAlive) ? player.transform : null;
        IDamageable bestDamageable = player;

        Building[] buildings = FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (var b in buildings)
        {
            if (!b.IsAlive) continue;
            float d = Vector2.Distance(transform.position, b.transform.position);
            if (d < minDist)
            {
                minDist = d;
                bestTarget = b.transform;
                bestDamageable = b;
            }
        }

        target = bestTarget;
        targetDamageable = bestDamageable;
    }

    protected virtual void FixedUpdate()
    {
        if (!IsAlive) return;

        if (visualRenderer != null && Mathf.Abs(moveInput.x) > 0.01f)
        {
            if (moveInput.x > 0) visualRenderer.flipX = !spriteFacesRight;
            else visualRenderer.flipX = spriteFacesRight;
        }

        // Применяем скорость с учетом множителя
        float currentSpeed = moveSpeed * speedMultiplier;
        rb.MovePosition(rb.position + moveInput * currentSpeed * Time.fixedDeltaTime);
    }

    protected virtual void FollowPath()
    {
        if (currentPath == null || currentPath.Count == 0) { moveInput = Vector2.zero; return; }
        if (pathIndex >= currentPath.Count) { moveInput = Vector2.zero; return; }

        Vector2Int nextCell = currentPath[pathIndex];

        if (MapManager.Instance.IsSolid(nextCell)) { moveInput = Vector2.zero; return; }

        if (BuildingManager.Instance != null)
        {
            Building b = BuildingManager.Instance.GetBuilding(nextCell);
            if (b != null && b.IsBlockingPath)
            {
                moveInput = Vector2.zero;
                AttackBuilding(nextCell);
                return;
            }
        }

        Vector3 nextWorld = MapManager.Instance.GridToWorld(nextCell);
        Vector2 dir = nextWorld - transform.position;
        float mag = dir.magnitude;

        if (mag <= waypointThreshold) { pathIndex++; moveInput = Vector2.zero; return; }
        moveInput = dir / mag;
    }

    protected virtual void Repath()
    {
        repathTimer = repathInterval;
        if (target == null || pathfinding == null || MapManager.Instance == null) return;

        Vector2Int startGrid = GridPosition;
        Vector2Int targetGrid = MapManager.Instance.WorldToGrid(target.position);
        currentPath = pathfinding.FindPath(startGrid, targetGrid);
        pathIndex = 0;

        if (currentPath != null && currentPath.Count > 0 && currentPath[0] == startGrid && currentPath.Count > 1)
            pathIndex = 1;
    }

     protected virtual void AttackBuilding(Vector2Int pos)
    {
        if (attackTimer > 0f) return;
        attackTimer = attackCooldown;
        
        if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyAttack(); // ЗВУК

        Building b = BuildingManager.Instance.GetBuilding(pos);
        if (b != null) b.TakeDamage(attackDamage);
    }

    protected virtual void AttackPlayer()
    {
        if (targetDamageable != null && targetDamageable.IsAlive) targetDamageable.TakeDamage(attackDamage);
    }

    public virtual void TakeDamage(int amount)
    {
        if (!IsAlive) return;
        currentHealth -= amount;
        if (currentHealth <= 0) { currentHealth = 0; Die(); }
    }

    protected virtual void Die()
    {
        DropLoot();
        OnDeath?.Invoke(this);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyDeath();
        PoolManager.Instance.Despawn(gameObject);
    }

    protected virtual void DropLoot() { }

       protected virtual void TryAttack()
    {
        if (attackTimer > 0f) return;
        attackTimer = attackCooldown;
        
        if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyAttack(); // ЗВУК
        
        AttackPlayer();
    }
}