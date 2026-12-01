using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BuildingUpgradeLevel
{
    [Tooltip("Cost to move to this level. Scaled by the Greed mutator at purchase time.")]
    public List<ResourceCost> Cost = new List<ResourceCost>();

    [Tooltip("Meaning depends on the building type: Cannon/Trap - flat damage, AuraDamage - aura multiplier, AuraShield - bubble HP, AuraSlow - slow strength, Generator - energy/sec, Healer - heal amount")]
    public float DamageBonus = 0f;

    [Tooltip("Extra max HP (added immediately, healing the same amount)")]
    public int HpBonus = 0;

    [Tooltip("Extra max shield")]
    public int ShieldBonus = 0;

    [Tooltip("Extra max energy")]
    public float EnergyBonus = 0f;

    [Tooltip("Attack cooldown multiplier (0.85 = 15% faster). Cannon only.")]
    public float FireRateMult = 1f;

    [Tooltip("Extra range in world units. Cannons and aura/generator/healer buildings.")]
    public float RangeBonus = 0f;
}

/// Upgrade component. Attach to building prefabs (except Mine).
/// Levels[0] describes the upgrade from level 0 (base) to level 1, and so on.
public class BuildingUpgrade : MonoBehaviour
{
    [SerializeField] private List<BuildingUpgradeLevel> _levels = new List<BuildingUpgradeLevel>();

    private int _currentLevel = 0;
    private readonly List<ResourceCost> _spentCosts = new List<ResourceCost>();

    public int LevelCount => _levels.Count;
    public int CurrentLevelIndex => _currentLevel;

    /// Data of the next level, or null if max level is reached
    public BuildingUpgradeLevel GetNextLevel()
    {
        if (_currentLevel >= _levels.Count) return null;
        return _levels[_currentLevel];
    }

    /// Buys the next level. Price is scaled by the Greed mutator -
    /// the same scaling UpgradePanelUI shows, so display matches the charge.
    public bool TryUpgrade()
    {
        BuildingUpgradeLevel next = GetNextLevel();
        if (next == null) return false;

        if (PlayerResources.Instance == null) return false;

        List<ResourceCost> scaled = MutatorSystem.ApplyCostMult(next.Cost);

        if (!PlayerResources.Instance.CanAfford(scaled)) return false;
        if (!PlayerResources.Instance.Spend(scaled)) return false;

        // Track everything actually paid - the demolition refund counts from this
        foreach (var c in scaled)
        {
            if (c.Amount <= 0) continue;
            ResourceCost spent = new ResourceCost();
            spent.Type = c.Type;
            spent.Amount = c.Amount;
            _spentCosts.Add(spent);
        }

        // Apply bonuses to the building component
        Building building = GetComponent<Building>();
        if (building != null)
        {
            building.ApplyUpgradeBonuses(
                Mathf.RoundToInt(next.HpBonus),
                Mathf.RoundToInt(next.ShieldBonus),
                Mathf.RoundToInt(next.EnergyBonus));
        }

        _currentLevel++;
        return true;
    }

    // === Aggregated bonuses from all APPLIED levels (index < _currentLevel) ===

    public float GetTotalDamageBonus()
    {
        float sum = 0f;
        for (int i = 0; i < _currentLevel && i < _levels.Count; i++)
            sum += _levels[i].DamageBonus;
        return sum;
    }

    public float GetTotalFireRateMult()
    {
        float mult = 1f;
        for (int i = 0; i < _currentLevel && i < _levels.Count; i++)
            mult *= _levels[i].FireRateMult;
        return mult;
    }

    public float GetTotalRangeBonus()
    {
        float sum = 0f;
        for (int i = 0; i < _currentLevel && i < _levels.Count; i++)
            sum += _levels[i].RangeBonus;
        return sum;
    }

    /// Refund at demolition: 50% of everything actually spent on levels.
    /// Amounts are already halved - Building.Demolish adds them as is.
    public List<ResourceCost> GetRefundCosts()
    {
        Dictionary<OreType, int> totals = new Dictionary<OreType, int>();
        foreach (var c in _spentCosts)
        {
            if (c.Amount <= 0) continue;
            if (totals.ContainsKey(c.Type)) totals[c.Type] += c.Amount;
            else totals[c.Type] = c.Amount;
        }

        List<ResourceCost> result = new List<ResourceCost>();
        foreach (var pair in totals)
        {
            ResourceCost refund = new ResourceCost();
            refund.Type = pair.Key;
            refund.Amount = Mathf.FloorToInt(pair.Value * 0.5f);
            result.Add(refund);
        }
        return result;
    }
}
