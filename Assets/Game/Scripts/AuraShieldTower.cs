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

    public float Radius => range;
    private float _cooldownTimer;

    protected override void Update()
    {
        base.Update();
        if (!IsAlive) return;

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
            if (Vector2.Distance(transform.position, b.transform.position) > range) continue;
            
            // Проверяем, нет ли уже аура-щита (чтобы не спамить)
            // В идеале нужно проверять через b.HasAuraShield, но для простоты просто лечим раненые здания
            float pct = (float)b.CurrentHealth / b.MaxHealth;
            if (pct < minHealthPct) { minHealthPct = pct; target = b; }
        }

        if (target != null && target.CurrentHealth < target.MaxHealth) // Накладываем только если здание ранено
        {
            PlayerResources.Instance.TrySpend(OreType.Sulfur, sulfurCost);
            
            if (shieldBubblePrefab != null)
            {
                GameObject go = Instantiate(shieldBubblePrefab, target.transform.position, Quaternion.identity, target.transform);
                ShieldBubble bubble = go.GetComponent<ShieldBubble>();
                if (bubble != null)
                {
                    bubble.Setup(target, shieldHealth, shieldDuration);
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
        Gizmos.DrawWireSphere(transform.position, range);
    }
}