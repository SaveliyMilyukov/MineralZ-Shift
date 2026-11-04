using System;

public enum TileSubType
{
    Normal,
    OreRock,
    Vein
}

[Serializable]
public struct TileData
{
    public TileType Type;
    public TileSubType SubType;
    public OreType Ore;
    public int Health;
    public int MaxHealth;

    public int OreAmount;
    public bool OreInfinite;

    public bool IsWall => Type == TileType.Wall;
    public bool IsWalkable => Type == TileType.Empty;
    public bool IsDestructible => Type == TileType.Wall && SubType != TileSubType.Vein;
    public bool HasOre => Ore != OreType.None;
    public bool IsOreRock => Type == TileType.Wall && SubType == TileSubType.OreRock;
    public bool IsVein => Type == TileType.Wall && SubType == TileSubType.Vein;

    public static TileData CreateWall(OreType ore, int hp)
    {
        return new TileData { Type = TileType.Wall, SubType = TileSubType.Normal, Ore = ore, Health = hp, MaxHealth = hp };
    }

    public static TileData CreateOreRock(OreType ore, int hp, int dropAmount)
    {
        return new TileData { Type = TileType.Wall, SubType = TileSubType.OreRock, Ore = ore, Health = hp, MaxHealth = hp, OreAmount = dropAmount };
    }

    public static TileData CreateVein(OreType ore, int amount, bool infinite)
    {
        return new TileData { Type = TileType.Wall, SubType = TileSubType.Vein, Ore = ore, Health = int.MaxValue, MaxHealth = int.MaxValue, OreAmount = amount, OreInfinite = infinite };
    }

    public static TileData CreateEmpty()
    {
        return new TileData { Type = TileType.Empty, SubType = TileSubType.Normal, Ore = OreType.None, Health = 0, MaxHealth = 0 };
    }
}