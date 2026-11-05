using System.Collections.Generic;
using UnityEngine;

public class Healer : Building, IHasRadius
{
    [Header("Healing")]
    [SerializeField] private float healAmount = 10f;
    [SerializeField] private float healInterval = 2f;
    [SerializeField] private float energyCostPerHeal = 5f;
    [SerializeField] private int maxTargets = 3;
    [SerializeField] private float healRange = 5f;

    // Реализация интерфейса IHasRadius
    public float Radius => healRange;

    private float _healTimer;

    protected override void Update()
    {
        base.Update();
        if (!IsAlive) return;

        _healTimer -= Time.deltaTime;
        if (_healTimer <= 0f)
        {
            if (HasEnergy(energyCostPerHeal))
            {
                if (TryHealTargets())
                {
                    TrySpendEnergy(energyCostPerHeal);
                    _healTimer = healInterval;
                }
            }
        }
    }

    private bool TryHealTargets()
    {
        Building[] allBuildings = FindObjectsByType<Building>(FindObjectsSortMode.None);
        List<Building> targets = new List<Building>();

        foreach (var b in allBuildings)
        {
            if (b == this || !b.IsAlive || b.CurrentHealth >= b.MaxHealth) continue;
            if (Vector2.Distance(transform.position, b.transform.position) <= healRange)
            {
                targets.Add(b);
            }
        }

        if (targets.Count == 0) return false;

        // Сортируем, чтобы лечить сначала самых раненых
        targets.Sort((a, b) => a.CurrentHealth.CompareTo(b.CurrentHealth)); 
        
        int count = Mathf.Min(targets.Count, maxTargets);
        for (int i = 0; i < count; i++)
        {
            targets[i].Heal(Mathf.RoundToInt(healAmount));
        }
        return true;
    }
}