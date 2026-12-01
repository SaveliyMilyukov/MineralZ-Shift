using UnityEngine;

public class AuraDamageTower : Building, IHasRadius
{
    [Header("Aura Settings")]
    [SerializeField] private float range = 4f;
    [Tooltip("How much cannon damage is multiplied inside the aura")]
    [SerializeField] private float damageMultiplier = 2f;

    public float Radius => EffectiveRange;

    /// Aura range: base + upgrades
    private float EffectiveRange => range + (_upgrade != null ? _upgrade.GetTotalRangeBonus() : 0f);

    /// Aura strength: base + upgrades (DamageBonus is added to the multiplier)
    private float EffectiveMultiplier => damageMultiplier + (_upgrade != null ? _upgrade.GetTotalDamageBonus() : 0f);

    private BuildingUpgrade _upgrade;

    protected override void Awake()
    {
        base.Awake();
        _upgrade = GetComponent<BuildingUpgrade>();
    }

    /// Cannons ask "am I buffed right now?".
    /// Returns the buff multiplier (e.g. 2.0) or 0 if there is no aura
    /// or the "Null Fields" mutator disabled it.
    public static float GetBuffMultiplierAt(Vector3 pos)
    {
        if (MutatorSystem.Mods.AurasDisabled) return 0f;

        AuraDamageTower[] auras = FindObjectsByType<AuraDamageTower>(FindObjectsSortMode.None);
        float best = 0f;
        foreach (var aura in auras)
        {
            if (!aura.IsAlive) continue;
            if (Vector2.Distance(pos, aura.transform.position) <= aura.EffectiveRange)
                best = Mathf.Max(best, aura.EffectiveMultiplier);
        }
        return best;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, EffectiveRange);
    }
}
