using System.Collections.Generic;
using UnityEngine;

public class Generator : Building, IHasRadius
{
    [Header("Generation")]
    [SerializeField] private float energyProductionRate = 5f;
    [SerializeField] private float maxStoredEnergy = 100f;

    [Header("Distribution")]
    [SerializeField] private float distributeInterval = 3f;
    [SerializeField] private float distributeAmountPerTarget = 20f;
    [SerializeField] private int maxTargets = 3;
    [SerializeField] private float distributeRange = 8f;

    [Header("Self-Repair")]
    [SerializeField] private float selfRepairCost = 2f;
    [SerializeField] private float selfRepairRate = 1f;

    [Header("Effects")]
    [SerializeField] private ParticleSystem sparkEffect;

    public float Radius => EffectiveRange;

    /// Distribution range: base + upgrades
    private float EffectiveRange => distributeRange + (_upgrade != null ? _upgrade.GetTotalRangeBonus() : 0f);

    /// Production rate: base x the "Power Failure" mutator + upgrades
    /// (for the Generator, the DamageBonus upgrade means extra energy production per second)
    private float ProductionRate => energyProductionRate * MutatorSystem.Mods.GeneratorEnergyMult + (_upgrade != null ? _upgrade.GetTotalDamageBonus() : 0f);

    private float _currentStoredEnergy;
    private float _distributeTimer;
    private float _repairAccumulator;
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

        _currentStoredEnergy = Mathf.Min(_currentStoredEnergy + ProductionRate * Time.deltaTime, maxStoredEnergy);

        _distributeTimer -= Time.deltaTime;
        if (_distributeTimer <= 0f && _currentStoredEnergy > 0)
        {
            _distributeTimer = distributeInterval;
            DistributeEnergy();
        }
        SelfRepair();
    }

    private void SelfRepair()
    {
        if (CurrentHealth >= MaxHealth || _currentStoredEnergy <= 0) return;
        float healAmount = selfRepairRate * Time.deltaTime;
        float cost = healAmount * selfRepairCost;

        if (_currentStoredEnergy >= cost)
        {
            _currentStoredEnergy -= cost;
            _repairAccumulator += healAmount;
            if (_repairAccumulator >= 1f)
            {
                Heal(Mathf.FloorToInt(_repairAccumulator));
                _repairAccumulator -= Mathf.FloorToInt(_repairAccumulator);
            }
        }
    }

    private void DistributeEnergy()
    {
        Building[] allBuildings = FindObjectsByType<Building>(FindObjectsSortMode.None);
        List<Building> targets = new List<Building>();

        foreach (var b in allBuildings)
        {
            if (b == this || !b.IsAlive) continue;
            if (Vector2.Distance(transform.position, b.transform.position) <= EffectiveRange)
                if (b.CurrentEnergy < b.MaxEnergy) targets.Add(b);
        }

        targets.Sort((a, b) => Vector2.Distance(transform.position, a.transform.position).CompareTo(Vector2.Distance(transform.position, b.transform.position)));

        int count = Mathf.Min(targets.Count, maxTargets);
        bool distributed = false;

        for (int i = 0; i < count; i++)
        {
            float amount = Mathf.Min(distributeAmountPerTarget, _currentStoredEnergy);
            targets[i].AddEnergy(amount);
            _currentStoredEnergy -= amount;
            distributed = true;
            if (_currentStoredEnergy <= 0) break;
        }

        // Sparks on distribution
        if (distributed && sparkEffect != null)
            sparkEffect.Play();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, EffectiveRange);
    }
}
