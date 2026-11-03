using System;

[Serializable]
public struct TileData
{
    public TileType Type;
    public OreType Ore;
    public int Health;
    public int MaxHealth;

    public bool IsWall => Type == TileType.Wall;
    public bool IsWalkable => Type == TileType.Empty;
    public bool IsDestructible => Type == TileType.Wall;
    public bool HasOre => Ore != OreType.None;

    public static TileData CreateWall(OreType ore, int hp)
    {
        return new TileData
        {
            Type = TileType.Wall,
            Ore = ore,
            Health = hp,
            MaxHealth = hp
        };
    }

    public static TileData CreateEmpty()
    {
        return new TileData
        {
            Type = TileType.Empty,
            Ore = OreType.None,
            Health = 0,
            MaxHealth = 0
        };
    }
}