using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerResources : MonoBehaviour
{
    public static PlayerResources Instance { get; private set; }

    [Header("Starting Resources")]
    [SerializeField] private bool giveStarterResources = true;
    [SerializeField] private List<ResourceCost> starterResources = new List<ResourceCost>();

    [Header("Base Capacity")]
    [SerializeField] private int baseCapacity = 100;

    public event Action<OreType, int, int> OnResourceChanged;

    private readonly Dictionary<OreType, int> _amounts = new Dictionary<OreType, int>();
    private readonly Dictionary<OreType, int> _maxCapacities = new Dictionary<OreType, int>();
    private readonly Dictionary<OreType, int> _mineIncomeTonight = new Dictionary<OreType, int>();

    // СТАТИСТИКА
    private readonly Dictionary<OreType, int> _totalGathered = new Dictionary<OreType, int>();
    private readonly Dictionary<OreType, int> _totalSpent = new Dictionary<OreType, int>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        foreach (OreType t in Enum.GetValues(typeof(OreType)))
        {
            _amounts[t] = 0;
            _maxCapacities[t] = baseCapacity;
            _mineIncomeTonight[t] = 0;
            _totalGathered[t] = 0;
            _totalSpent[t] = 0;
        }
    }

    void Start()
    {
        if (giveStarterResources)
            foreach (var res in starterResources)
                if (res.Amount > 0) Add(res.Type, res.Amount);
        
        if (GameTime.Instance != null)
            GameTime.Instance.OnDayStarted += ResetMineIncome;
    }

    void OnDestroy()
    {
        if (GameTime.Instance != null)
            GameTime.Instance.OnDayStarted -= ResetMineIncome;
    }

    private void ResetMineIncome()
    {
        foreach (OreType t in Enum.GetValues(typeof(OreType)))
            _mineIncomeTonight[t] = 0;
    }

    public int Get(OreType type) => _amounts.TryGetValue(type, out int v) ? v : 0;
    public int GetMax(OreType type) => _maxCapacities.TryGetValue(type, out int v) ? v : baseCapacity;
    public int GetMineIncome(OreType type) => _mineIncomeTonight.TryGetValue(type, out int v) ? v : 0;
    
    public int GetTotalGathered(OreType type) => _totalGathered.TryGetValue(type, out int v) ? v : 0;
    public int GetTotalSpent(OreType type) => _totalSpent.TryGetValue(type, out int v) ? v : 0;

    public void AddCapacity(OreType type, int amount)
    {
        // Защита от отрицательного лимита
        _maxCapacities[type] = Mathf.Max(0, GetMax(type) + amount);
        OnResourceChanged?.Invoke(type, Get(type), GetMax(type));
    }

    public void Add(OreType type, int amount)
    {
        if (amount <= 0 || type == OreType.None) return;

        int max = GetMax(type);
        // Защита от выхода за пределы (и снизу, и сверху)
        _amounts[type] = Mathf.Clamp(Get(type) + amount, 0, max);
        
        _totalGathered[type] += amount; 

        OnResourceChanged?.Invoke(type, _amounts[type], max);
    }

    public void AddFromMine(OreType type, int amount)
    {
        Add(type, amount);
        _mineIncomeTonight[type] += amount;
    }

    public bool TrySpend(OreType type, int amount)
    {
        if (amount <= 0) return true;
        if (type == OreType.None) return false;

        int cur = Get(type);
        if (cur < amount) return false;

        // Защита от ухода в минус
        _amounts[type] = Mathf.Max(0, cur - amount);
        _totalSpent[type] += amount; 

        OnResourceChanged?.Invoke(type, _amounts[type], GetMax(type));
        return true;
    }

    public bool HasEnough(OreType type, int amount) => Get(type) >= amount;

    public bool CanAfford(List<ResourceCost> costs)
    {
        foreach (var cost in costs)
            if (cost.Amount > 0 && Get(cost.Type) < cost.Amount) return false;
        return true;
    }

    public bool Spend(List<ResourceCost> costs)
    {
        if (!CanAfford(costs)) return false;
        foreach (var cost in costs)
            if (cost.Amount > 0) TrySpend(cost.Type, cost.Amount);
        return true;
    }
}