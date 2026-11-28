using System.Collections.Generic;
using UnityEngine;

public class MapGenerator : MonoBehaviour
{
    [SerializeField] private BuildingScript townCenterPrefab;
    [SerializeField] private Vector2Int baseCell = new Vector2Int(6, 6);
    [SerializeField] private Material cryptoMaterial;
    [SerializeField] private Material nanofiberMaterial;
    [SerializeField] private int clustersPerSide = 6;
    [SerializeField] private int maxClusterSize = 3;
    [SerializeField] private int edgeMargin = 3;
    [SerializeField] private float baseClearance = 8f;
    [SerializeField] private int mapSeed = 0;
    [SerializeField] private Transform cameraRig;
    [SerializeField] private int playerTeam = 0;

    private WorldGrid grid;
    private Vector2Int[] baseCenters = new Vector2Int[2];

    private static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    void Start()
    {
        grid = WorldGrid.Instance;
        if (mapSeed != 0) Random.InitState(mapSeed);

        SpawnTownCenters();
        GenerateResources();
    }

    private void SpawnTownCenters()
    {
        Vector2Int size = townCenterPrefab.Size;
        Vector2Int mirrored = new Vector2Int(grid.Width - baseCell.x - size.x, grid.Height - baseCell.y - size.y);

        SpawnTownCenter(baseCell, size, 0);
        SpawnTownCenter(mirrored, size, 1);

        baseCenters[0] = baseCell + size / 2;
        baseCenters[1] = mirrored + size / 2;


    }

    private void SpawnTownCenter(Vector2Int start, Vector2Int size, int team)
    {
        Vector3 corner = grid.GetCellCenter(start.x, start.y) - new Vector3(grid.CellSize, 0, grid.CellSize) / 2f;
        Vector3 position = corner + new Vector3(size.x, 0, size.y) * grid.CellSize / 2f;

        BuildingScript townCenter = Instantiate(townCenterPrefab, position, Quaternion.identity);
        townCenter.team = team;

        if (team == playerTeam)
            cameraRig.position = new Vector3(position.x, cameraRig.position.y, position.z);
    }

    private void GenerateResources()
    {
        int placed = 0;
        int attempts = 0;

        while (placed < clustersPerSide && attempts < 500)
        {
            attempts++;
            Vector2Int seed = new Vector2Int(
                Random.Range(edgeMargin, grid.Width - edgeMargin),
                Random.Range(edgeMargin, grid.Height / 2));

            if (!IsFree(seed)) continue;

            TerrainType type = placed % 2 == 0 ? TerrainType.Crypto : TerrainType.Nanofiber;
            List<Vector2Int> cluster = GrowCluster(seed, Random.Range(1, maxClusterSize + 1));

            foreach (Vector2Int cell in cluster)
            {
                SetResource(cell, type);
                SetResource(Mirror(cell), type);
            }

            placed++;
        }
    }

    private List<Vector2Int> GrowCluster(Vector2Int seed, int size)
    {
        List<Vector2Int> cluster = new List<Vector2Int> { seed };
        int attempts = 0;

        while (cluster.Count < size && attempts < 20)
        {
            attempts++;
            Vector2Int next = cluster[Random.Range(0, cluster.Count)] + Directions[Random.Range(0, Directions.Length)];
            if (IsFree(next) && !cluster.Contains(next))
                cluster.Add(next);
        }

        return cluster;
    }

    private bool IsFree(Vector2Int cell)
    {
        if (cell.x < edgeMargin || cell.x >= grid.Width - edgeMargin) return false;
        if (cell.y < edgeMargin || cell.y >= grid.Height / 2) return false;
        if (grid.GetCell(cell.x, cell.y).terrain != TerrainType.Empty) return false;

        foreach (Vector2Int center in baseCenters)
            if (Vector2Int.Distance(cell, center) < baseClearance) return false;

        return true;
    }

    private Vector2Int Mirror(Vector2Int cell)
    {
        return new Vector2Int(grid.Width - 1 - cell.x, grid.Height - 1 - cell.y);
    }

    private void SetResource(Vector2Int cell, TerrainType type)
    {
        grid.GetCell(cell.x, cell.y).terrain = type;

        GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(tile.GetComponent<Collider>());
        tile.name = type + " Tile";
        tile.transform.SetParent(transform);
        tile.transform.position = grid.GetCellCenter(cell.x, cell.y) + Vector3.up * 0.02f;
        tile.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        tile.transform.localScale = Vector3.one * grid.CellSize;
        tile.GetComponent<Renderer>().sharedMaterial = type == TerrainType.Crypto ? cryptoMaterial : nanofiberMaterial;
    }
}
