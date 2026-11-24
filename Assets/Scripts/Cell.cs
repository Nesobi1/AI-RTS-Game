using UnityEngine;

public class Cell
{
    public TerrainType terrain;
    public Entity occupant;
}

public enum TerrainType
{
    Empty,
    Crypto,
    Nanofiber
}
