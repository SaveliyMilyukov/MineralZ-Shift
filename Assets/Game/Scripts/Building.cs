using System.Collections.Generic;
using UnityEngine;

public class Building : MonoBehaviour, IDamageable
{
    [Header("Stats")]
    [SerializeField] protected int maxHealth = 100;
    [SerializeField] protected int currentHealth;

    [Header("Regular Shield")]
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

    [Header("Stealth System")]
    [SerializeField] protected bool isInvisible = false;
    public bool IsInvisible => isInvisible;

    // If true, enemies can see this building (e.g. a detector is nearby)
    public bool IsRevealed { get; set; } = false;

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
            if (_shieldRegenTimer > 0) _shieldRegenTimer -= Time.deltaTime;
            else
            {
                // "Toxic Sludge" mutator: shield regen slowed down
                currentShield += Mathf.CeilToInt(shieldRegenRate * MutatorSystem.Mods.ShieldRegenMult * Time.deltaTime);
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

    public virtual void AttachShieldBubble(ShieldBubble bubble) => _activeShieldBubble = bubble;

    /// Upgrade bonuses (called from BuildingUpgrade.Upgrade)
    public virtual void ApplyUpgradeBonuses(int hpBonus, int shieldBonus, int energyBonus)
    {
        if (hpBonus != 0)
        {
            maxHealth += hpBonus;
            currentHealth = Mathf.Min(currentHealth + hpBonus, maxHealth);
        }
        if (shieldBonus != 0)
        {
            maxShield += shieldBonus;
            currentShield = Mathf.Min(currentShield + shieldBonus, maxShield);
        }
        if (energyBonus != 0)
        {
            maxEnergy += energyBonus;
            currentEnergy = Mathf.Min(currentEnergy + energyBonus, maxEnergy);
        }
    }

    public virtual void OnPlaced()
    {
        if (BuildingManager.Instance != null) BuildingManager.Instance.Register(this, GridPosition);
    }

    public virtual void Demolish()
    {
        if (PlayerResources.Instance != null)
        {
            // Refund for the building itself (50%)
            if (_buildCosts != null)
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

            // Refund for upgrades (50% of everything spent on levels)
            BuildingUpgrade upgrade = GetComponent<BuildingUpgrade>();
            if (upgrade != null)
            {
                foreach (var refund in upgrade.GetRefundCosts())
                {
                    if (refund.Amount > 0)
                    {
                        PlayerResources.Instance.Add(refund.Type, refund.Amount);
                        if (FloatingTextSystem.Instance != null) FloatingTextSystem.ShowResourceGain(refund.Type, refund.Amount, transform.position);
                    }
                }
            }
        }
        Die();
    }

    public virtual void TakeDamage(int amount)
    {
        if (!IsAlive) return;
        if (_activeShieldBubble != null) { _activeShieldBubble.TakeDamage(amount); return; }

        // "Venom Fangs" mutator: enemy attacks ignore the regular shield.
        // The ShieldBubble from the aura tower still absorbs damage.
        if (amount > 0 && currentShield > 0 && !MutatorSystem.Mods.EnemiesIgnoreShields)
        {
            int shieldDamage = Mathf.Min(currentShield, amount);
            currentShield -= shieldDamage;
            amount -= shieldDamage;
            _shieldRegenTimer = shieldRegenDelay;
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
        if (_activeShieldBubble != null) Destroy(_activeShieldBubble.gameObject);
        if (BuildingManager.Instance != null) BuildingManager.Instance.Unregister(this, GridPosition);
        Destroy(gameObject);
    }
}
