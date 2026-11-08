using System.Collections.Generic;
using UnityEngine;

public class Building : MonoBehaviour, IDamageable
{
    [Header("Stats")]
    [SerializeField] protected int maxHealth = 100;
    [SerializeField] protected int currentHealth;
    [SerializeField] protected int maxShield = 0;
    [SerializeField] protected int currentShield;
    [SerializeField] protected float maxEnergy = 100f;
    [SerializeField] protected float currentEnergy;

    [Header("Shield Visual")]
    [Tooltip("Спрайт магической оболочки. Включается при наличии щита.")]
    [SerializeField] protected GameObject shieldVisual;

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
    private List<ResourceCost> _buildCosts = new List<ResourceCost>();

    protected virtual void Awake()
    {
        currentHealth = maxHealth;
        currentShield = maxShield;
        currentEnergy = 0;
        
        if (shieldVisual != null) shieldVisual.SetActive(currentShield > 0);

        _statusBar = GetComponentInChildren<WorldStatusBar>();
        if (_statusBar == null) _statusBar = gameObject.AddComponent<WorldStatusBar>();
        _statusBar.Initialize();
    }

    public void SetBuildCosts(List<ResourceCost> costs) => _buildCosts = costs;

    protected virtual void Update()
    {
        if (!IsAlive) return;
        RegenHealth();
        UpdateStatusUI();
    }

    protected virtual void UpdateStatusUI() => _statusBar?.UpdateBars(currentHealth, maxHealth, currentShield, maxShield, currentEnergy, maxEnergy);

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

    public virtual void AddShield(int amount)
    {
        if (!IsAlive) return;
        currentShield = Mathf.Min(currentShield + amount, maxShield);
        if (shieldVisual != null && currentShield > 0) shieldVisual.SetActive(true);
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
        if (currentShield > 0)
        {
            int shieldDamage = Mathf.Min(currentShield, amount);
            currentShield -= shieldDamage;
            amount -= shieldDamage;
            
            if (currentShield <= 0 && shieldVisual != null) shieldVisual.SetActive(false);
        }

        if (amount > 0)
        {
            currentHealth -= amount;
            if (currentHealth <= 0) { currentHealth = 0; Die(); }
        }
    }

    public virtual void Heal(int amount) { if (IsAlive) currentHealth = Mathf.Min(currentHealth + amount, maxHealth); }

    protected virtual void Die()
    {
        if (BuildingManager.Instance != null) BuildingManager.Instance.Unregister(this, GridPosition);
        Destroy(gameObject);
    }
}