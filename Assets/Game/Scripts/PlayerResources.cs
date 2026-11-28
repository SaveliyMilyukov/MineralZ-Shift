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

    [Header("Logging")]
    [SerializeField] private bool logChanges = true;

    public event Action<OreType, int, int> OnResourceChanged; // Тип, текущее, максимум

    private readonly Dictionary<OreType, int> _amounts = new Dictionary<OreType, int>();
    private readonly Dictionary<OreType, int> _maxCapacities = new Dictionary<OreType, int>();
    
    // Трекер дохода только с шахт за ночь
    private readonly Dictionary<OreType, int> _mineIncomeTonight = new Dictionary<OreType, int>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        foreach (OreType t in Enum.GetValues(typeof(OreType)))
        {
            _amounts[t] = 0;
            _maxCapacities[t] = baseCapacity;
            _mineIncomeTonight[t] = 0;
        }
    }

    void Start()
    {
        if (giveStarterResources)
        {
            foreach (var res in starterResources)
                if (res.Amount > 0) Add(res.Type, res.Amount);
        }
        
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

    public void AddCapacity(OreType type, int amount)
    {
        _maxCapacities[type] += amount;
        OnResourceChanged?.Invoke(type, Get(type), GetMax(type));
    }

    public void Add(OreType type, int amount)
    {
        if (amount <= 0 || type == OreType.None) return;

        int max = GetMax(type);
        _amounts[type] = Mathf.Min(Get(type) + amount, max);
        
        if (logChanges) Debug.Log($"[PlayerResources] +{amount} {type} (now {_amounts[type]}/{max})");
        OnResourceChanged?.Invoke(type, _amounts[type], max);
    }

    // Вызывается шахтами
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

        _amounts[type] = cur - amount;
        if (logChanges) Debug.Log($"[PlayerResources] -{amount} {type} (now {_amounts[type]}/{GetMax(type)})");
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