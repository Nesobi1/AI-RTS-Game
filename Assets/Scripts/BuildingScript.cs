using System.Collections.Generic;
using UnityEngine;

public class BuildingScript : Entity
{
    public static List<BuildingScript> all = new List<BuildingScript>();
    [SerializeField] private Vector2Int size = new Vector2Int(2, 2);
    public Vector2Int BaseSize => size;
    public Vector2Int Size => RotatedSize(size, Mathf.RoundToInt(transform.eulerAngles.y / 90f));

    public static Vector2Int RotatedSize(Vector2Int size, int quarterTurns)
    {
        return Mathf.Abs(quarterTurns) % 2 == 1 ? new Vector2Int(size.y, size.x) : size;
    }
    private Vector2Int startCell;
    [SerializeField] private TerrainType requiredTerrain = TerrainType.Empty;
    public TerrainType RequiredTerrain => requiredTerrain;

    void Start()
    {
        startCell = WorldGrid.Instance.GetStartCell(transform.position, Size);
        WorldGrid.Instance.SetOccupant(startCell, Size, this);
    }

    void OnEnable()
    {
        all.Add(this);
    }

    void OnDisable()
    {
        all.Remove(this);
    }

    void OnDestroy()
    {
        if (WorldGrid.Instance != null)
            WorldGrid.Instance.SetOccupant(startCell, Size, null);
    }
}
