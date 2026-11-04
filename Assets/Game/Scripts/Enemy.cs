using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public abstract class Enemy : MonoBehaviour, IDamageable
{
    [Header("Stats")]
    [SerializeField] protected float moveSpeed = 2.5f;
    [SerializeField] protected int maxHealth = 3;
    [SerializeField] protected int attackDamage = 1;
    [SerializeField] protected float attackCooldown = 1f;
    [SerializeField] protected float attackRange = 1.0f;
    [SerializeField] protected float repathInterval = 0.3f;
    [SerializeField] protected float waypointThreshold = 0.2f;

    public event Action<Enemy> OnDeath;

    protected int currentHealth;
    protected Transform target;
    protected IDamageable targetDamageable;
    protected Pathfinding pathfinding;
    protected List<Vector2Int> currentPath;
    protected int pathIndex;
    protected float attackTimer;
    protected float repathTimer;
    protected Vector2Int lastTargetGridPos;
    protected Rigidbody2D rb;
    protected Vector2 moveInput;

    public bool IsAlive => currentHealth > 0;
    public Transform Target => target;

    public Vector2Int GridPosition
    {
        get
        {
            if (MapManager.Instance != null)
                return MapManager.Instance.WorldToGrid(transform.position);
            return new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.y));
        }
    }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public virtual void Initialize(Transform target)
    {
        this.target = target;
        this.targetDamageable = target != null ? target.GetComponent<IDamageable>() : null;
        currentHealth = maxHealth;

        if (pathfinding == null && MapManager.Instance != null)
            pathfinding = new Pathfinding(MapManager.Instance);

        if (target != null && MapManager.Instance != null)
            lastTargetGridPos = MapManager.Instance.WorldToGrid(target.position);

        Repath();
    }

    protected virtual void Update()
    {
        if (!IsAlive) return;
        if (target == null) { moveInput = Vector2.zero; return; }
        if (targetDamageable != null && !targetDamageable.IsAlive) { moveInput = Vector2.zero; return; }
        if (MapManager.Instance == null) { moveInput = Vector2.zero; return; }

        attackTimer -= Time.deltaTime;
        repathTimer -= Time.deltaTime;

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

    protected virtual void FixedUpdate()
    {
        if (!IsAlive) { rb.velocity = Vector2.zero; return; }
        rb.velocity = moveInput * moveSpeed;
    }

    protected virtual void FollowPath()
    {
        if (currentPath == null || currentPath.Count == 0) { moveInput = Vector2.zero; return; }
        if (pathIndex >= currentPath.Count) { moveInput = Vector2.zero; return; }

        Vector2Int nextCell = currentPath[pathIndex];
        Vector3 nextWorld = MapManager.Instance.GridToWorld(nextCell);

        Vector2 dir = nextWorld - transform.position;
        float mag = dir.magnitude;

        if (mag <= waypointThreshold)
        {
            pathIndex++;
            moveInput = Vector2.zero;
            return;
        }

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

    public virtual void TakeDamage(int amount)
    {
        if (!IsAlive) return;
        currentHealth -= amount;
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Die();
        }
    }

    protected virtual void Die()
    {
        DropLoot();
        OnDeath?.Invoke(this);
        Destroy(gameObject);
    }

    protected virtual void DropLoot() { }

    protected abstract void TryAttack();
}