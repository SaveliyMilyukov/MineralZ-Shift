using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class MineLevelData
{
    public int RequiredOreAmount = 10;
    public int RequiredCalciteAmount = 5;
    public int ProductionAmount = 5;
}

public class Mine : Building
{
    [Header("Mine Settings")]
    public List<MineLevelData> Levels = new List<MineLevelData>();
    
    public OreType AssignedOre { get; private set; } = OreType.None;
    public int CurrentLevel { get; private set; } = 0;

    [Header("Icon Settings")]
    [SerializeField] private SpriteRenderer oreIconRenderer;
    [Tooltip("Опционально: Спрайты иконок в порядке Enum (Lapis, Amethyst, Malachite, Ruby, Sulfur, Calcite)")]
    [SerializeField] private Sprite[] oreSprites; 

    protected override void Awake()
    {
        base.Awake();
        maxHealth = 150;
        currentHealth = maxHealth;

        if (oreIconRenderer == null)
        {
            GameObject iconObj = new GameObject("OreIcon");
            iconObj.transform.SetParent(transform);
            iconObj.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            oreIconRenderer = iconObj.AddComponent<SpriteRenderer>();
        }

        oreIconRenderer.sortingOrder = 15;
        oreIconRenderer.enabled = false; 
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
            
            // Включаем и красим иконку
            oreIconRenderer.enabled = true;
            UpdateIconVisuals();
        }
        else
        {
            chosenOre = AssignedOre;
        }

        if (PlayerResources.Instance != null)
        {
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

    private void UpdateIconVisuals()
    {
        int index = (int)AssignedOre - 1; // 1=Lapis, 2=Amethyst...
        
        // Если в инспекторе назначены спрайты — используем их
        if (oreSprites != null && index >= 0 && index < oreSprites.Length && oreSprites[index] != null)
        {
            oreIconRenderer.sprite = oreSprites[index];
            oreIconRenderer.color = Color.white;
        }
        else
        {
            // Иначе используем цветной квадрат
            oreIconRenderer.color = GetOreColor(AssignedOre);
        }
    }

    private Color GetOreColor(OreType ore)
    {
        switch(ore)
        {
            case OreType.Lapis: return new Color(0.20f, 0.40f, 1.00f);
            case OreType.Amethyst: return new Color(0.90f, 0.40f, 0.90f);
            case OreType.Malachite: return new Color(0.20f, 1.00f, 0.30f);
            case OreType.Ruby: return new Color(1.00f, 0.20f, 0.20f);
            case OreType.Sulfur: return new Color(1.00f, 0.90f, 0.20f);
            case OreType.Calcite: return new Color(1.00f, 0.60f, 0.10f);
            default: return Color.white;
        }
    }
}