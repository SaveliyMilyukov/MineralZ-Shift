using UnityEngine;

public abstract class Building : MonoBehaviour, IDamageable
{
    [Header("Stats")]
    [SerializeField] protected int maxHealth = 10;
    [SerializeField] protected float maxEnergy = 100f;
    
    [Header("Health Regen")]
    [SerializeField] protected bool canRegen = true;
    [SerializeField] protected float healthRegenRate = 1f; // HP в секунду
    [SerializeField] protected float energyCostPerHP = 2f; // Трата энергии на 1 HP

    public Vector2Int GridPosition { get; set; }
    public int CurrentHealth { get; protected set; }
    public int MaxHealth => maxHealth;
    public bool IsAlive => CurrentHealth > 0;

    public float CurrentEnergy { get; protected set; }
    public float MaxEnergy => maxEnergy;

    public virtual bool IsBlockingPath => true;

    private SpriteRenderer _hpBar;
    private SpriteRenderer _energyBar;
    private float _regenAccumulator;

    protected virtual void Awake()
    {
        CurrentHealth = maxHealth;
        CurrentEnergy = 0;
        CreateStatusBars();
    }

    protected virtual void Update()
    {
        if (!IsAlive) return;

        RegenHealth();
        UpdateStatusBars();
    }

    protected virtual void RegenHealth()
    {
        if (!canRegen || CurrentHealth >= maxHealth) return;

        float healAmount = healthRegenRate * Time.deltaTime;
        float energyCost = healAmount * energyCostPerHP;

        if (TrySpendEnergy(energyCost))
        {
            _regenAccumulator += healAmount;
            if (_regenAccumulator >= 1f)
            {
                int healInt = Mathf.FloorToInt(_regenAccumulator);
                CurrentHealth = Mathf.Min(CurrentHealth + healInt, maxHealth);
                _regenAccumulator -= healInt;
            }
        }
    }

    public void AddEnergy(float amount)
    {
        CurrentEnergy = Mathf.Min(CurrentEnergy + amount, maxEnergy);
    }

    public bool TrySpendEnergy(float amount)
    {
        if (CurrentEnergy >= amount)
        {
            CurrentEnergy -= amount;
            return true;
        }
        return false;
    }

    public bool HasEnergy(float amount) => CurrentEnergy >= amount;

    public virtual void OnPlaced()
    {
        if (BuildingManager.Instance != null)
            BuildingManager.Instance.Register(this, GridPosition);
    }

    public virtual void TakeDamage(int amount)
    {
        if (!IsAlive) return;
        CurrentHealth -= amount;
        if (CurrentHealth <= 0)
        {
            CurrentHealth = 0;
            Die();
        }
    }

    protected virtual void Die()
    {
        if (BuildingManager.Instance != null)
            BuildingManager.Instance.Unregister(this, GridPosition);
        Destroy(gameObject);
    }

    // --- Визуализация полосок ---
    private static Sprite _barSprite;
    private static Sprite GetBarSprite()
    {
        if (_barSprite == null)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _barSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f)); // Пивот слева
        }
        return _barSprite;
    }

    private void CreateStatusBars()
    {
        GameObject hpObj = new GameObject("HPBar");
        hpObj.transform.SetParent(transform);
        hpObj.transform.localPosition = new Vector3(-0.5f, 0.5f, 0);
        _hpBar = hpObj.AddComponent<SpriteRenderer>();
        _hpBar.sprite = GetBarSprite();
        _hpBar.color = new Color(0.2f, 0.9f, 0.2f);
        _hpBar.sortingOrder = 40;

        GameObject enObj = new GameObject("EnergyBar");
        enObj.transform.SetParent(transform);
        enObj.transform.localPosition = new Vector3(-0.5f, 0.65f, 0);
        _energyBar = enObj.AddComponent<SpriteRenderer>();
        _energyBar.sprite = GetBarSprite();
        _energyBar.color = new Color(0.2f, 0.8f, 1f);
        _energyBar.sortingOrder = 40;
    }

    private void UpdateStatusBars()
    {
        if (_hpBar != null)
        {
            float hpPct = Mathf.Clamp01((float)CurrentHealth / maxHealth);
            _hpBar.transform.localScale = new Vector3(hpPct, 0.1f, 1f);
        }
        if (_energyBar != null)
        {
            float enPct = Mathf.Clamp01(CurrentEnergy / maxEnergy);
            _energyBar.transform.localScale = new Vector3(enPct, 0.08f, 1f);
        }
    }
}