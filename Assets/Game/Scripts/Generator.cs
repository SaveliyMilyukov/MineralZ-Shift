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
    [SerializeField] private float selfRepairCost = 2f; // Тратим 2 энергии на 1 HP
    [SerializeField] private float selfRepairRate = 1f; // HP в секунду

    public float Radius => distributeRange;

    private float _currentStoredEnergy;
    private float _distributeTimer;
    private float _repairAccumulator;

    protected override void Update()
    {
        base.Update(); // Вызывает логику энергии Building (но там Max Energy = 0, так что он ничего не делает)
        if (!IsAlive) return;

        _currentStoredEnergy = Mathf.Min(_currentStoredEnergy + energyProductionRate * Time.deltaTime, maxStoredEnergy);
        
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
        if (CurrentHealth >= MaxHealth) return;
        if (_currentStoredEnergy <= 0) return;

        float healAmount = selfRepairRate * Time.deltaTime;
        float cost = healAmount * selfRepairCost;

        if (_currentStoredEnergy >= cost)
        {
            _currentStoredEnergy -= cost;
            _repairAccumulator += healAmount;
            if (_repairAccumulator >= 1f)
            {
                int healInt = Mathf.FloorToInt(_repairAccumulator);
                Heal(healInt); 
                _repairAccumulator -= healInt;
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
            if (Vector2.Distance(transform.position, b.transform.position) <= distributeRange)
            {
                if (b.CurrentEnergy < b.MaxEnergy) 
                {
                    targets.Add(b);
                }
            }
        }

        targets.Sort((a, b) => Vector2.Distance(transform.position, a.transform.position).CompareTo(Vector2.Distance(transform.position, b.transform.position)));

        int count = Mathf.Min(targets.Count, maxTargets);
        for (int i = 0; i < count; i++)
        {
            float amount = Mathf.Min(distributeAmountPerTarget, _currentStoredEnergy);
            targets[i].AddEnergy(amount);
            _currentStoredEnergy -= amount;
            if (_currentStoredEnergy <= 0) break;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, distributeRange); // ИСПРАВЛЕНО: убран range:
    }
}