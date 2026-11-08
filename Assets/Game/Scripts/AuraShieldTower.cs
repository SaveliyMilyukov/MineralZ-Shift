using UnityEngine;

public class AuraShieldTower : Building, IHasRadius
{
    [Header("Aura Settings")]
    [SerializeField] private float range = 4f;
    [SerializeField] private int shieldAmount = 20;
    [SerializeField] private int sulfurCost = 5;
    [SerializeField] private float cooldown = 3f;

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
        
        if (!PlayerResources.Instance.HasEnough(OreType.Sulfur, sulfurCost))
        {
            // Если серы нет, просто молчим, чтобы не спамить в консоль
            return; 
        }

        Building[] buildings = FindObjectsByType<Building>(FindObjectsSortMode.None);
        Building target = null;
        float minHealthPct = 1f;

        foreach (var b in buildings)
        {
            if (b == this || !b.IsAlive) continue;
            if (Vector2.Distance(transform.position, b.transform.position) > range) continue;
            
            // Если у здания maxShield = 0, мы его пропускаем (так как щит не влезет)
            if (b.MaxShield <= 0) continue; 
            
            // Если щит уже полный
            if (b.CurrentShield >= b.MaxShield) continue; 

            float pct = (float)b.CurrentHealth / b.MaxHealth;
            if (pct < minHealthPct) { minHealthPct = pct; target = b; }
        }

        if (target != null)
        {
            PlayerResources.Instance.TrySpend(OreType.Sulfur, sulfurCost);
            target.AddShield(shieldAmount);
            _cooldownTimer = cooldown;
            
            Debug.Log($"[AuraShieldTower] Наложен щит на {target.name} (+{shieldAmount}). Осталось серы: {PlayerResources.Instance.Get(OreType.Sulfur)}");
            
            // Вылетающий текст траты серы
            if (FloatingTextSystem.Instance != null)
                FloatingTextSystem.ShowResourceGain(OreType.Sulfur, -sulfurCost, transform.position + Vector3.up);
        }
        else
        {
            Debug.Log("[AuraShieldTower] Не найдено подходящих зданий в радиусе для наложения щита (проверь Max Shield у зданий).");
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}