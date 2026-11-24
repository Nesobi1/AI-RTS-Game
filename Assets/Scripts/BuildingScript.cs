using UnityEngine;

public class BuildingScript : Entity
{
    [SerializeField] private Vector2Int size = new Vector2Int(2, 2);
    public Vector2Int Size => size;
    private Vector2Int startCell;

    void Start()
    {
        startCell = WorldGrid.Instance.GetStartCell(transform.position, Size);
        WorldGrid.Instance.SetOccupant(startCell, Size, this);
    }

    void OnDestroy()
    {
        if (WorldGrid.Instance != null)
            WorldGrid.Instance.SetOccupant(startCell, Size, null);
    }
}
