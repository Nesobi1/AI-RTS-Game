using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class BuildingPlacer : MonoBehaviour
{
    [SerializeField] private WorldGrid grid;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask unitLayer;
    private GameManagerScript gameManager;
    private int playerTeam => gameManager != null ? gameManager.PlayerTeam : 0;

    void Awake()
    {
        gameManager = FindAnyObjectByType<GameManagerScript>();
    }

    [SerializeField] private Material ghostMaterial;
    [SerializeField] private Color validColor = new Color(0f, 1f, 0f, 0.4f);
    [SerializeField] private Color invalidColor = new Color(1f, 0f, 0f, 0.4f);
    private Material ghostInstance;

    private BuildingScript currentPrefab;
    private int quarterTurns;
    private GameObject ghost;

    public bool IsPlacing => ghost != null;

    public void StartPlacing(BuildingScript prefab)
    {
        if (ghost != null) Destroy(ghost);

        currentPrefab = prefab;
        ghost = Instantiate(prefab).gameObject;

        foreach (MonoBehaviour behaviour in ghost.GetComponentsInChildren<MonoBehaviour>()) Destroy(behaviour);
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

        if (Keyboard.current.rKey.wasPressedThisFrame)
            quarterTurns = (quarterTurns + 1) % 4;

        Vector2Int size = BuildingScript.RotatedSize(currentPrefab.BaseSize, quarterTurns);
        ghost.transform.SetPositionAndRotation(CommandService.BuildingPosition(cell, size), Quaternion.Euler(0f, 90f * quarterTurns, 0f));

        bool valid = CommandService.CanPlaceBuilding(playerTeam, currentPrefab, cell, quarterTurns);
        ghostInstance.color = valid ? validColor : invalidColor;

        if (valid && Mouse.current.leftButton.wasPressedThisFrame && !EventSystem.current.IsPointerOverGameObject())
        {
            CommandService.PlaceBuilding(playerTeam, currentPrefab, cell, quarterTurns);
            Destroy(ghost);
        }
    }
}
