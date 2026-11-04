using System;
using UnityEngine;

[Serializable]
public struct LootEntry
{
    public OreType OreType;
    public int Amount;
    [Range(0f, 1f)] public float Probability;

    public LootEntry(OreType type, int amount, float probability)
    {
        OreType = type;
        Amount = amount;
        Probability = probability;
    }
}