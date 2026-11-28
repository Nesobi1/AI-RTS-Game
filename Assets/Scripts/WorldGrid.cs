using UnityEngine;
using UnityEngine.InputSystem;

public class WorldGrid : MonoBehaviour
{

    public static WorldGrid Instance { get; private set; }

    [SerializeField] private int width = 50, height = 50;
    [SerializeField] float cellSize = 2f;
    public float CellSize => cellSize;
    private Vector3 origin;
    private Cell[,] cells;
    public int Width => width;
    public int Height => height;
    public Cell GetCell(int x, int z) => cells[x, z];

    [SerializeField] private Transform debugCube;
    [SerializeField] private LayerMask groundLayer;


    void Awake()
    {
        Instance = this;
        origin.x = -width * cellSize / 2;
        origin.z = -height * cellSize / 2;

        cells = new Cell[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                cells[x, z] = new Cell();
            }
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        /*
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit, 10000f, groundLayer))
        {
            Vector2Int cell = WorldToCell(hit.point);
            if (IsInside(cell.x, cell.y))
                debugCube.position = GetCellCenter(cell.x, cell.y);
        }
        */
    }

    public Vector2Int WorldToCell(Vector3 worldPos)
    {

        Vector3 local = (worldPos - origin) / cellSize;
        return new Vector2Int(Mathf.FloorToInt(local.x), Mathf.FloorToInt(local.z));
    }

    public Vector3 GetCellCenter(int x, int z)
    {
        return origin + new Vector3((x + 0.5f) * cellSize, 0, (z + 0.5f) * cellSize);
    }

    public bool IsInside(int x, int z)
    {
        return x >= 0 && z >= 0 && x < width && z < height;
    }


    public void OnDrawGizmos()
    {
        origin = new Vector3(-width * cellSize / 2, 0, -height * cellSize / 2);
        Gizmos.color = Color.cyan;

        for (int x = 0; x <= width; x++)
        {
            Vector3 start = origin + new Vector3(x * cellSize, 0, 0);
            Gizmos.DrawLine(start, start + new Vector3(0, 0, height * cellSize));
        }

        for (int z = 0; z <= height; z++)
        {
            Vector3 start = origin + new Vector3(0, 0, z * cellSize);
            Gizmos.DrawLine(start, start + new Vector3(width * cellSize, 0, 0));
        }
    }

    public bool CanPlace(Vector2Int start, Vector2Int size, TerrainType required)
    {
        for (int x = start.x; x < start.x + size.x; x++)
            for (int z = start.y; z < start.y + size.y; z++)
            {
                if (!IsInside(x, z)) return false;
                if (cells[x, z].terrain != required) return false;
                if (cells[x, z].occupant != null) return false;
            }
        return true;
    }

    public void SetOccupant(Vector2Int start, Vector2Int size, Entity occupant)
    {
        for (int x = start.x; x < start.x + size.x; x++)
            for (int z = start.y; z < start.y + size.y; z++)
                if (IsInside(x, z))
                    cells[x, z].occupant = occupant;
    }

    public Vector2Int GetStartCell(Vector3 center, Vector2Int size)
    {
        Vector3 corner = center - new Vector3(size.x, 0, size.y) * cellSize / 2f;
        return WorldToCell(corner + new Vector3(cellSize, 0, cellSize) / 2f);
    }
}
