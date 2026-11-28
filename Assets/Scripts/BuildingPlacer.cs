using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class BuildingPlacer : MonoBehaviour
{
    [SerializeField] private WorldGrid grid;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask unitLayer;
    [SerializeField] private int playerTeam = 0;

    [SerializeField] private Material ghostMaterial;
    [SerializeField] private Color validColor = new Color(0f, 1f, 0f, 0.4f);
    [SerializeField] private Color invalidColor = new Color(1f, 0f, 0f, 0.4f);
    private Material ghostInstance;

    private BuildingScript currentPrefab;
    private GameObject ghost;

    public bool IsPlacing => ghost != null;

    public void StartPlacing(BuildingScript prefab)
    {
        if (ghost != null) Destroy(ghost);

        currentPrefab = prefab;
        ghost = Instantiate(prefab).gameObject;

        Destroy(ghost.GetComponent<BuildingScript>());
        foreach (Collider c in ghost.GetComponentsInChildren<Collider>()) Destroy(c);
        foreach (NavMeshObstacle o in ghost.GetComponentsInChildren<NavMeshObstacle>()) Destroy(o);

        ghostInstance = new Material(ghostMaterial);
        foreach (Renderer r in ghost.GetComponentsInChildren<Renderer>())
            r.sharedMaterial = ghostInstance;
    }

    void Update()
    {
        if (!IsPlacing) return;

        if (Mouse.current.rightButton.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Destroy(ghost);
            return;
        }

        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, 10000f, groundLayer)) return;

        Vector2Int cell = grid.WorldToCell(hit.point);
        if (!grid.IsInside(cell.x, cell.y)) return;

        Vector2Int size = currentPrefab.Size;
        Vector3 corner = grid.GetCellCenter(cell.x, cell.y) - new Vector3(grid.CellSize, 0, grid.CellSize) / 2f;
        Vector3 offset = new Vector3(size.x, 0, size.y) * grid.CellSize / 2f;
        ghost.transform.position = corner + offset;

        bool valid = grid.CanPlace(cell, size, currentPrefab.RequiredTerrain);

        if (valid)
        {
            Vector3 halfExtents = new Vector3(size.x, 0, size.y) * grid.CellSize / 2f;
            halfExtents.y = 2f;
            Vector3 center = ghost.transform.position + Vector3.up * halfExtents.y;

            if (Physics.OverlapBox(center, halfExtents, Quaternion.identity, unitLayer).Length > 0)
                valid = false;
        }
        ghostInstance.color = valid ? validColor : invalidColor;

        if (valid && Mouse.current.leftButton.wasPressedThisFrame && !EventSystem.current.IsPointerOverGameObject() && ResourceManager.Instance.TrySpend(playerTeam, currentPrefab.Cost))
        {
            BuildingScript building = Instantiate(currentPrefab, ghost.transform.position, Quaternion.identity);
            building.team = playerTeam;
            Destroy(ghost);
        }
    }
}
