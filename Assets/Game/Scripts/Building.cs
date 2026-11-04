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

    [Header("Health Regen")]
    [SerializeField] protected bool canRegen = true;
    [SerializeField] protected float healthRegenRate = 1f;
    [SerializeField] protected float energyCostPerHP = 2f;

    public Vector2Int GridPosition { get; set; }
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsAlive => currentHealth > 0;
    public float CurrentEnergy => currentEnergy;
    public float MaxEnergy => maxEnergy;

    public virtual bool IsBlockingPath => true;

    protected WorldStatusBar _statusBar;
    protected float _regenAccumulator;

    protected virtual void Awake()
    {
        currentHealth = maxHealth;
        currentShield = maxShield;
        currentEnergy = 0;
        
        _statusBar = GetComponentInChildren<WorldStatusBar>();
        if (_statusBar == null)
            _statusBar = gameObject.AddComponent<WorldStatusBar>();
        
        _statusBar.Initialize();
    }

    protected virtual void Update()
    {
        if (!IsAlive) return;
        
        RegenHealth();
        UpdateStatusUI();
    }

    protected virtual void UpdateStatusUI()
    {
        _statusBar?.UpdateBars(currentHealth, maxHealth, currentShield, maxShield, currentEnergy, maxEnergy);
    }

    protected virtual void RegenHealth()
    {
        if (!canRegen || currentHealth >= maxHealth) return;

        float healAmount = healthRegenRate * Time.deltaTime;
        float energyCost = healAmount * energyCostPerHP;

        if (TrySpendEnergy(energyCost))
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

    public virtual void AddEnergy(float amount)
    {
        currentEnergy = Mathf.Min(currentEnergy + amount, maxEnergy);
    }

    public virtual bool TrySpendEnergy(float amount)
    {
        if (currentEnergy >= amount)
        {
            currentEnergy -= amount;
            return true;
        }
        return false;
    }

    public virtual bool HasEnergy(float amount) => currentEnergy >= amount;

    public virtual void OnPlaced()
    {
        if (BuildingManager.Instance != null)
            BuildingManager.Instance.Register(this, GridPosition);
    }

    public virtual void TakeDamage(int amount)
    {
        if (!IsAlive) return;

        if (currentShield > 0)
        {
            int shieldDamage = Mathf.Min(currentShield, amount);
            currentShield -= shieldDamage;
            amount -= shieldDamage;
        }

        if (amount > 0)
        {
            currentHealth -= amount;
            if (currentHealth <= 0)
            {
                currentHealth = 0;
                Die();
            }
        }
    }

    public virtual void Heal(int amount)
    {
        if (!IsAlive) return;
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
    }

    protected virtual void Die()
    {
        if (BuildingManager.Instance != null)
            BuildingManager.Instance.Unregister(this, GridPosition);
        Destroy(gameObject);
    }
}