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
    [Tooltip("Optional: sprite icons in enum order (Lapis, Amethyst, Malachite, Ruby, Sulfur, Calcite)")]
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

    /// Level cost with the "Greed" mutator applied
    public static void GetLevelCost(MineLevelData level, out int requiredOre, out int requiredCalcite)
    {
        float mult = MutatorSystem.Mods.BuildCostMult;
        requiredOre = Mathf.CeilToInt(level.RequiredOreAmount * mult);
        requiredCalcite = Mathf.CeilToInt(level.RequiredCalciteAmount * mult);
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

        // The first level requires an explicit ore choice
        if (CurrentLevel == 0 && chosenOre == OreType.None) return false;

        OreType targetOre = CurrentLevel == 0 ? chosenOre : AssignedOre;
        GetLevelCost(nextLevel, out int requiredOre, out int requiredCalcite);

        // Payment check BEFORE assigning the ore and enabling the icon:
        // if resources are insufficient, the ore stays unchosen and the player can try again
        if (PlayerResources.Instance != null)
        {
            if (targetOre == OreType.Calcite)
            {
                int totalCalciteNeeded = requiredOre + requiredCalcite;
                if (PlayerResources.Instance.Get(OreType.Calcite) < totalCalciteNeeded) return false;
            }
            else
            {
                if (PlayerResources.Instance.Get(targetOre) < requiredOre) return false;
                if (PlayerResources.Instance.Get(OreType.Calcite) < requiredCalcite) return false;
            }

            // Spending
            if (targetOre == OreType.Calcite)
            {
                PlayerResources.Instance.TrySpend(OreType.Calcite, requiredOre + requiredCalcite);
            }
            else
            {
                PlayerResources.Instance.TrySpend(targetOre, requiredOre);
                PlayerResources.Instance.TrySpend(OreType.Calcite, requiredCalcite);
            }
        }

        // Only after successful payment assign the ore and show the icon
        if (CurrentLevel == 0)
        {
            AssignedOre = targetOre;
            oreIconRenderer.enabled = true;
            UpdateIconVisuals();
        }

        CurrentLevel++;
        return true;
    }

    private void UpdateIconVisuals()
    {
        int index = (int)AssignedOre - 1; // 1=Lapis, 2=Amethyst...

        // If sprites are assigned in the inspector - use them
        if (oreSprites != null && index >= 0 && index < oreSprites.Length && oreSprites[index] != null)
        {
            oreIconRenderer.sprite = oreSprites[index];
            oreIconRenderer.color = Color.white;
        }
        else
        {
            // Otherwise use a colored square
            oreIconRenderer.color = GetOreColor(AssignedOre);
        }
    }

    private Color GetOreColor(OreType ore)
    {
        switch (ore)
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
