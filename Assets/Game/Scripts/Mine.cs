using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class MineLevelData
{
    public int RequiredOreAmount = 10;
    public int RequiredCalciteAmount = 5;
    public int ProductionAmount = 5; // Сколько дает за 1 ночь
}

public class Mine : Building
{
    [Header("Mine Settings")]
    public List<MineLevelData> Levels = new List<MineLevelData>();
    
    public OreType AssignedOre { get; private set; } = OreType.None;
    public int CurrentLevel { get; private set; } = 0;

    protected override void Awake()
    {
        base.Awake();
        maxHealth = 150;
        currentHealth = maxHealth;
    }

    void Start()
    {
        if (GameTime.Instance != null)
            GameTime.Instance.OnNightEnded += HandleNightEnded;
    }

    void OnDestroy()
    {
        if (GameTime.Instance != null)
            GameTime.Instance.OnNightEnded -= HandleNightEnded;
    }

    private void HandleNightEnded()
    {
        if (!IsAlive) return;
        if (CurrentLevel <= 0 || AssignedOre == OreType.None) return;

        int amount = Levels[CurrentLevel - 1].ProductionAmount;
        if (amount <= 0) return;

        if (PlayerResources.Instance != null)
        {
            PlayerResources.Instance.Add(AssignedOre, amount);
            
            if (FloatingTextSystem.Instance != null)
                FloatingTextSystem.ShowResourceGain(AssignedOre, amount, transform.position + Vector3.up * 0.5f);
        }
    }

    public MineLevelData GetNextLevelData()
    {
        if (CurrentLevel >= Levels.Count) return null;
        return Levels[CurrentLevel];
    }

    public bool TryUpgrade(OreType chosenOre = OreType.None)
    {
        if (CurrentLevel >= Levels.Count) return false;
        
        MineLevelData nextLevel = Levels[CurrentLevel];

        if (CurrentLevel == 0)
        {
            if (chosenOre == OreType.None) return false; 
            AssignedOre = chosenOre;
        }
        else
        {
            chosenOre = AssignedOre;
        }

        if (PlayerResources.Instance != null)
        {
            // Если мы качаем шахту на Кальцит, кальцит суммируется, чтобы не требовать 2 разные кучи кальцита
            if (chosenOre == OreType.Calcite)
            {
                int totalCalciteNeeded = nextLevel.RequiredOreAmount + nextLevel.RequiredCalciteAmount;
                if (PlayerResources.Instance.Get(OreType.Calcite) < totalCalciteNeeded) return false;
                
                PlayerResources.Instance.TrySpend(OreType.Calcite, totalCalciteNeeded);
            }
            else
            {
                if (PlayerResources.Instance.Get(chosenOre) < nextLevel.RequiredOreAmount) return false;
                if (PlayerResources.Instance.Get(OreType.Calcite) < nextLevel.RequiredCalciteAmount) return false;

                PlayerResources.Instance.TrySpend(chosenOre, nextLevel.RequiredOreAmount);
                PlayerResources.Instance.TrySpend(OreType.Calcite, nextLevel.RequiredCalciteAmount);
            }
        }

        CurrentLevel++;
        return true;
    }
}