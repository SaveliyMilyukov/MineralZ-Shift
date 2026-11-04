using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerResources : MonoBehaviour
{
    public static PlayerResources Instance { get; private set; }

    [Header("Starting Resources")]
    [SerializeField] private bool giveStarterResources = true;
    [SerializeField] private List<ResourceCost> starterResources = new List<ResourceCost>();

    [Header("Logging")]
    [SerializeField] private bool logChanges = true;

    public event Action<OreType, int> OnResourceChanged;

    private readonly Dictionary<OreType, int> _amounts = new Dictionary<OreType, int>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        foreach (OreType t in Enum.GetValues(typeof(OreType)))
            _amounts[t] = 0;
    }

    void Start()
    {
        if (giveStarterResources)
        {
            foreach (var res in starterResources)
            {
                if (res.Amount > 0)
                    Add(res.Type, res.Amount);
            }
        }
    }

    public int Get(OreType type)
    {
        return _amounts.TryGetValue(type, out int v) ? v : 0;
    }

    public void Add(OreType type, int amount)
    {
        if (amount <= 0 || type == OreType.None) return;

        _amounts[type] = Get(type) + amount;
        if (logChanges) Debug.Log($"[PlayerResources] +{amount} {type} (now {_amounts[type]})");
        OnResourceChanged?.Invoke(type, _amounts[type]);
    }

    public bool TrySpend(OreType type, int amount)
    {
        if (amount <= 0) return true;
        if (type == OreType.None) return false;

        int cur = Get(type);
        if (cur < amount) return false;

        _amounts[type] = cur - amount;
        if (logChanges) Debug.Log($"[PlayerResources] -{amount} {type} (now {_amounts[type]})");
        OnResourceChanged?.Invoke(type, _amounts[type]);
        return true;
    }

    public bool HasEnough(OreType type, int amount)
    {
        return Get(type) >= amount;
    }

    // --- Новая логика для мульти-цен ---
    public bool CanAfford(List<ResourceCost> costs)
    {
        foreach (var cost in costs)
        {
            if (cost.Amount <= 0) continue;
            if (Get(cost.Type) < cost.Amount) return false;
        }
        return true;
    }

    public bool Spend(List<ResourceCost> costs)
    {
        if (!CanAfford(costs)) return false;

        foreach (var cost in costs)
        {
            if (cost.Amount > 0)
                TrySpend(cost.Type, cost.Amount);
        }
        return true;
    }
}