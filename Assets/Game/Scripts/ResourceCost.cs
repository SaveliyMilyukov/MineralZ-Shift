using System;
using UnityEngine;

[Serializable]
public struct ResourceCost
{
    public OreType Type;
    public int Amount;

    public ResourceCost(OreType type, int amount)
    {
        Type = type;
        Amount = amount;
    }
}