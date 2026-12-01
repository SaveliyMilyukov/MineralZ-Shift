using UnityEngine;

public class AuraShieldTower : Building, IHasRadius
{
    [Header("Aura Settings")]
    [SerializeField] private float range = 4f;
    [SerializeField] private int sulfurCost = 5;
    [SerializeField] private float cooldown = 3f;

    [Header("Shield Bubble")]
    [SerializeField] private GameObject shieldBubblePrefab;
    [SerializeField] private float shieldHealth = 50f;
    [SerializeField] private float shieldDuration = 8f;

    public float Radius => EffectiveRange;

    /// Aura range: base + upgrades
    private float EffectiveRange => range + (_upgrade != null ? _upgrade.GetTotalRangeBonus() : 0f);

    /// Bubble strength: base + upgrades (DamageBonus is added to the bubble HP)
    private float EffectiveShieldHealth => shieldHealth + (_upgrade != null ? _upgrade.GetTotalDamageBonus() : 0f);

    private float _cooldownTimer;
    private BuildingUpgrade _upgrade;

    protected override void Awake()
    {
        base.Awake();
        _upgrade = GetComponent<BuildingUpgrade>();
    }

    protected override void Update()
    {
        base.Update();
        if (!IsAlive) return;

        // "Null Fields" mutator: auras are disabled for this night
        if (MutatorSystem.Mods.AurasDisabled) return;

        _cooldownTimer -= Time.deltaTime;
        if (_cooldownTimer <= 0f) TryApplyShield();
    }

    private void TryApplyShield()
    {
        if (PlayerResources.Instance == null) return;
        if (!PlayerResources.Instance.HasEnough(OreType.Sulfur, sulfurCost)) return;

        Building[] buildings = FindObjectsByType<Building>(FindObjectsSortMode.None);
        Building target = null;
        float minHealthPct = 1f;

        foreach (var b in buildings)
        {
            if (b == this || !b.IsAlive) continue;
            if (Vector2.Distance(transform.position, b.transform.position) > EffectiveRange) continue;

            // Apply the bubble to the most damaged building in range
            float pct = (float)b.CurrentHealth / b.MaxHealth;
            if (pct < minHealthPct) { minHealthPct = pct; target = b; }
        }

        if (target != null && target.CurrentHealth < target.MaxHealth) // Only damaged buildings
        {
            PlayerResources.Instance.TrySpend(OreType.Sulfur, sulfurCost);

            if (shieldBubblePrefab != null)
            {
                // Spawned once per cooldown on a damaged building - not a hot path,
                // but when ShieldBubble moves to PoolManager (IPoolable + Despawn), replace with PoolManager.Instance.Spawn
                GameObject go = Instantiate(shieldBubblePrefab, target.transform.position, Quaternion.identity, target.transform);
                ShieldBubble bubble = go.GetComponent<ShieldBubble>();
                if (bubble != null)
                {
                    bubble.Setup(target, EffectiveShieldHealth, shieldDuration);
                    target.AttachShieldBubble(bubble);
                }
            }

            _cooldownTimer = cooldown;

            if (FloatingTextSystem.Instance != null)
                FloatingTextSystem.ShowResourceGain(OreType.Sulfur, -sulfurCost, transform.position + Vector3.up);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, EffectiveRange);
    }
}
