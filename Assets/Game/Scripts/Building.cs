using System.Collections.Generic;
using UnityEngine;

public class Building : MonoBehaviour, IDamageable
{
    [Header("Stats")]
    [SerializeField] protected int maxHealth = 100;
    [SerializeField] protected int currentHealth;
    
    [Header("Regular Shield (Regenerating)")]
    [SerializeField] protected int maxShield = 0;
    [SerializeField] protected int currentShield;
    [SerializeField] protected float shieldRegenDelay = 3f; 
    [SerializeField] protected float shieldRegenRate = 5f; 

    [Header("Energy")]
    [SerializeField] protected float maxEnergy = 100f;
    [SerializeField] protected float currentEnergy;

    [Header("Health Regen")]
    [SerializeField] protected bool canRegen = true;
    [SerializeField] protected float healthRegenRate = 1f;
    [SerializeField] protected float energyCostPerHP = 2f;

    public Vector2Int GridPosition { get; set; }
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public int CurrentShield => currentShield;
    public int MaxShield => maxShield;
    public bool IsAlive => currentHealth > 0;
    public float CurrentEnergy => currentEnergy;
    public float MaxEnergy => maxEnergy;

    public virtual bool IsBlockingPath => true;

    protected WorldStatusBar _statusBar;
    protected float _regenAccumulator;
    private float _shieldRegenTimer;
    private List<ResourceCost> _buildCosts = new List<ResourceCost>();
    
    // Ссылка на активный аура-щит (если он есть)
    private ShieldBubble _activeShieldBubble;

    protected virtual void Awake()
    {
        currentHealth = maxHealth;
        currentShield = maxShield;
        currentEnergy = 0;
        _shieldRegenTimer = 0f;
        
        _statusBar = GetComponentInChildren<WorldStatusBar>();
        if (_statusBar == null) _statusBar = gameObject.AddComponent<WorldStatusBar>();
        _statusBar.Initialize();
    }

    public void SetBuildCosts(List<ResourceCost> costs) => _buildCosts = costs;

    protected virtual void Update()
    {
        if (!IsAlive) return;
        
        RegenHealth();
        RegenShields();
        UpdateStatusUI();
    }

    protected virtual void UpdateStatusUI() => _statusBar?.UpdateBars(currentHealth, maxHealth, currentShield, maxShield, currentEnergy, maxEnergy);

    private void RegenShields()
    {
        if (maxShield > 0 && currentShield < maxShield)
        {
            if (_shieldRegenTimer > 0)
            {
                _shieldRegenTimer -= Time.deltaTime;
            }
            else
            {
                currentShield += Mathf.CeilToInt(shieldRegenRate * Time.deltaTime);
                currentShield = Mathf.Min(currentShield, maxShield);
            }
        }
    }

    protected virtual void RegenHealth()
    {
        if (!canRegen || currentHealth >= maxHealth) return;
        float healAmount = healthRegenRate * Time.deltaTime;
        if (TrySpendEnergy(healAmount * energyCostPerHP))
        {
            _regenAccumulator += healAmount;
            if (_regenAccumulator >= 1f)
            {
                int healInt = Mathf.FloorToInt(_regenAccumulator);
                currentHealth = Mathf.Min(currentHealth + healInt, maxHealth);
                _regenAccumulator -= healInt;
            }
        }
    }

    public virtual void AddEnergy(float amount) => currentEnergy = Mathf.Min(currentEnergy + amount, maxEnergy);
    
    public virtual bool TrySpendEnergy(float amount)
    {
        if (currentEnergy >= amount) { currentEnergy -= amount; return true; }
        return false;
    }

    public virtual bool HasEnergy(float amount) => currentEnergy >= amount;

    // Вызывается Аура-башней
    public virtual void AttachShieldBubble(ShieldBubble bubble)
    {
        _activeShieldBubble = bubble;
    }

    public virtual void OnPlaced()
    {
        if (BuildingManager.Instance != null) BuildingManager.Instance.Register(this, GridPosition);
    }

    public virtual void Demolish()
    {
        if (PlayerResources.Instance != null && _buildCosts != null)
        {
            foreach (var cost in _buildCosts)
            {
                int refundAmount = Mathf.CeilToInt(cost.Amount * 0.5f);
                if (refundAmount > 0)
                {
                    PlayerResources.Instance.Add(cost.Type, refundAmount);
                    if (FloatingTextSystem.Instance != null) FloatingTextSystem.ShowResourceGain(cost.Type, refundAmount, transform.position);
                }
            }
        }
        Die();
    }

    public virtual void TakeDamage(int amount)
    {
        if (!IsAlive) return;

        // Если есть аура-щит, весь урон идет в него
        if (_activeShieldBubble != null)
        {
            _activeShieldBubble.TakeDamage(amount);
            return; // Здание не получает урон
        }

        // Иначе урон идет в обычный щит
        if (amount > 0 && currentShield > 0)
        {
            int shieldDamage = Mathf.Min(currentShield, amount);
            currentShield -= shieldDamage;
            amount -= shieldDamage;
            _shieldRegenTimer = shieldRegenDelay; 
        }

        // И остаток в HP
        if (amount > 0)
        {
            currentHealth -= amount;
            if (currentHealth <= 0) { currentHealth = 0; Die(); }
        }
    }

    public virtual void Heal(int amount) { if (IsAlive) currentHealth = Mathf.Min(currentHealth + amount, maxHealth); }

    protected virtual void Die()
    {
        if (_activeShieldBubble != null) Destroy(_activeShieldBubble.gameObject);
        if (BuildingManager.Instance != null) BuildingManager.Instance.Unregister(this, GridPosition);
        Destroy(gameObject);
    }
}