using System.Collections.Generic;
using UnityEngine;

public class Generator : Building, IHasRadius
{
    [Header("Generation")]
    [SerializeField] private float energyProductionRate = 5f; // Энергии в секунду
    [SerializeField] private float maxStoredEnergy = 100f;
    
    [Header("Distribution")]
    [SerializeField] private float distributeInterval = 3f;
    [SerializeField] private float distributeAmountPerTarget = 20f;
    [SerializeField] private int maxTargets = 3;
    [SerializeField] private float distributeRange = 8f;

    // Реализация интерфейса IHasRadius для отображения круга при строительстве
    public float Radius => distributeRange;

    private float _currentStoredEnergy;
    private float _distributeTimer;

    protected override void Update()
    {
        base.Update();
        if (!IsAlive) return;

        _currentStoredEnergy = Mathf.Min(_currentStoredEnergy + energyProductionRate * Time.deltaTime, maxStoredEnergy);
        
        _distributeTimer -= Time.deltaTime;
        if (_distributeTimer <= 0f && _currentStoredEnergy > 0)
        {
            _distributeTimer = distributeInterval;
            DistributeEnergy();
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

        // Сортируем по расстоянию (сначала ближайшие)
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
}