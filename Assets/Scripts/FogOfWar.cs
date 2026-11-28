using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FogOfWar : MonoBehaviour
{
    public class Ghost
    {
        public int id;
        public string type;
        public Vector3 position;
        public GameObject visual;
    }

    public static FogOfWar Instance { get; private set; }

    [SerializeField] private float buildingSight = 60f;
    [SerializeField] private float updateInterval = 0.2f;
    [SerializeField] private byte exploredAlpha = 140;
    [SerializeField] private byte unexploredAlpha = 235;

    private WorldGrid grid;
    private int team;
    private bool[,] visible;
    private bool[,] explored;
    private Texture2D texture;
    private Color32[] pixels;
    private readonly HashSet<BuildingScript> seenBuildings = new HashSet<BuildingScript>();
    private readonly Dictionary<BuildingScript, Ghost> ghosts = new Dictionary<BuildingScript, Ghost>();
    private readonly List<Ghost> orphanGhosts = new List<Ghost>();

    public int Team => team;

    public IEnumerable<Ghost> RememberedBuildings
    {
        get
        {
            foreach (Ghost ghost in ghosts.Values) yield return ghost;
            foreach (Ghost ghost in orphanGhosts) yield return ghost;
        }
    }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        grid = WorldGrid.Instance;
        team = FindAnyObjectByType<GameManagerScript>().PlayerTeam;
        visible = new bool[grid.Width, grid.Height];
        explored = new bool[grid.Width, grid.Height];
        CreateOverlay();
        StartCoroutine(UpdateLoop());
    }

    private IEnumerator UpdateLoop()
    {
        while (true)
        {
            Recalculate();
            yield return new WaitForSeconds(updateInterval);
        }
    }

    private void Recalculate()
    {
        System.Array.Clear(visible, 0, visible.Length);

        foreach (UnitScript unit in UnitScript.all)
            if (unit.team == team) Reveal(unit.transform.position, unit.SightRange);

        foreach (BuildingScript building in BuildingScript.all)
            if (building.team == team) Reveal(building.transform.position, buildingSight);

        foreach (UnitScript unit in UnitScript.all)
            if (unit.team != team) SetHidden(unit, !IsVisible(unit.transform.position));

        foreach (BuildingScript building in BuildingScript.all)
            if (building.team != team) UpdateBuilding(building);

        UpdateGhosts();
        UpdateTexture();
    }

    private void Reveal(Vector3 position, float radius)
    {
        Vector2Int center = grid.WorldToCell(position);
        float cells = radius / grid.CellSize;
        int r = Mathf.CeilToInt(cells);

        for (int x = center.x - r; x <= center.x + r; x++)
            for (int z = center.y - r; z <= center.y + r; z++)
            {
                if (!grid.IsInside(x, z)) continue;
                int dx = x - center.x;
                int dz = z - center.y;
                if (dx * dx + dz * dz > cells * cells) continue;
                visible[x, z] = true;
                explored[x, z] = true;
            }
    }

    public bool IsVisible(Vector3 position)
    {
        Vector2Int cell = grid.WorldToCell(position);
        return grid.IsInside(cell.x, cell.y) && visible[cell.x, cell.y];
    }

    public bool IsExplored(int x, int z)
    {
        return grid.IsInside(x, z) && explored[x, z];
    }

    public bool IsKnown(Entity entity)
    {
        if (entity.team == team || IsVisible(entity.transform.position)) return true;
        return entity is BuildingScript building && seenBuildings.Contains(building);
    }

    private void UpdateBuilding(BuildingScript building)
    {
        if (IsVisible(building.transform.position))
        {
            seenBuildings.Add(building);
            RemoveGhost(building);
            SetHidden(building, false);
            return;
        }

        SetHidden(building, true);
        if (seenBuildings.Contains(building) && !ghosts.ContainsKey(building))
            ghosts[building] = CreateGhost(building);
    }

    private void UpdateGhosts()
    {
        List<BuildingScript> destroyed = new List<BuildingScript>();
        foreach (KeyValuePair<BuildingScript, Ghost> pair in ghosts)
            if (pair.Key == null) destroyed.Add(pair.Key);

        foreach (BuildingScript building in destroyed)
        {
            orphanGhosts.Add(ghosts[building]);
            ghosts.Remove(building);
        }

        seenBuildings.RemoveWhere(b => b == null);

        for (int i = orphanGhosts.Count - 1; i >= 0; i--)
        {
            if (!IsVisible(orphanGhosts[i].position)) continue;
            Destroy(orphanGhosts[i].visual);
            orphanGhosts.RemoveAt(i);
        }
    }

    private void RemoveGhost(BuildingScript building)
    {
        if (!ghosts.TryGetValue(building, out Ghost ghost)) return;
        Destroy(ghost.visual);
        ghosts.Remove(building);
    }

    private Ghost CreateGhost(BuildingScript building)
    {
        GameObject visual = new GameObject("Ghost " + building.name);
        visual.transform.SetParent(transform);
        visual.transform.position = building.transform.position;

        foreach (MeshRenderer source in building.GetComponentsInChildren<MeshRenderer>(true))
        {
            MeshFilter filter = source.GetComponent<MeshFilter>();
            if (filter == null || !source.enabled || !source.gameObject.activeInHierarchy) continue;

            GameObject part = new GameObject("Part", typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            part.transform.localScale = source.transform.lossyScale;
            part.transform.SetParent(visual.transform, true);
            part.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            part.GetComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials;
        }

        return new Ghost
        {
            id = building.EntityId,
            type = building.TypeName,
            position = building.transform.position,
            visual = visual
        };
    }

    private void SetHidden(Entity entity, bool hidden)
    {
        foreach (Renderer r in entity.GetComponentsInChildren<Renderer>(true))
            r.forceRenderingOff = hidden;
    }

    private void CreateOverlay()
    {
        texture = new Texture2D(grid.Width, grid.Height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        pixels = new Color32[grid.Width * grid.Height];

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(quad.GetComponent<Collider>());
        quad.name = "Fog Overlay";
        quad.transform.SetParent(transform);
        quad.transform.position = new Vector3(0f, 0.1f, 0f);
        quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        quad.transform.localScale = new Vector3(grid.Width * grid.CellSize, grid.Height * grid.CellSize, 1f);

        Renderer renderer = quad.GetComponent<Renderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture };
    }

    private void UpdateTexture()
    {
        for (int z = 0; z < grid.Height; z++)
            for (int x = 0; x < grid.Width; x++)
            {
                byte alpha = visible[x, z] ? (byte)0 : explored[x, z] ? exploredAlpha : unexploredAlpha;
                pixels[z * grid.Width + x] = new Color32(0, 0, 0, alpha);
            }

        texture.SetPixels32(pixels);
        texture.Apply();
    }
}
