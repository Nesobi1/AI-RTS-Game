using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class AIActionExecutor
{
    public static string Describe(PlanAction a)
    {
        switch (a.type)
        {
            case "TRAIN": return $"Train {Mathf.Max(1, a.count)} {a.unit_type}";
            case "BUILD": return $"Build {a.building_type}";
            case "GATHER": return a.count > 0 ? $"Send {a.count} workers to {a.resource}" : $"Send idle workers to {a.resource}";
            case "RESEARCH": return $"Research {a.tech}";
            case "ATTACK": return $"Attack target #{a.target_id}";
            case "DEFEND": return "Defend the base";
            default: return a.type;
        }
    }

    public static string Execute(int team, PlanAction a)
    {
        switch (a.type)
        {
            case "TRAIN": return Train(team, a.unit_type, Mathf.Clamp(a.count, 1, 5));
            case "BUILD": return Build(team, a.building_type);
            case "GATHER": return Gather(team, a.resource, a.count);
            case "RESEARCH": return Research(team, a.tech);
            case "ATTACK": return Attack(team, a.target_id);
            case "DEFEND": return Defend(team);
            default: return "unknown action";
        }
    }

    private static string Train(int team, string unitType, int count)
    {
        int queued = 0;
        for (int i = 0; i < count; i++)
        {
            UnitTrainer best = null;
            UnitScript prefab = null;
            foreach (BuildingScript building in OwnBuildings(team))
            {
                UnitTrainer trainer = building.GetComponent<UnitTrainer>();
                UnitScript match = trainer != null ? trainer.TrainableUnits.FirstOrDefault(u => u.TypeName == unitType) : null;
                if (match == null) continue;
                if (best == null || trainer.QueueCount < best.QueueCount)
                {
                    best = trainer;
                    prefab = match;
                }
            }

            if (best == null) return $"no building can train {unitType}";
            if (!CommandService.Train(team, best.GetComponent<BuildingScript>(), prefab)) break;
            queued++;
        }
        return queued > 0 ? $"queued {queued} {unitType}" : "not enough resources";
    }

    private static string Build(int team, string buildingType)
    {
        BuildMenu menu = Object.FindAnyObjectByType<BuildMenu>();
        BuildingScript prefab = menu != null ? menu.Buildings.FirstOrDefault(b => b.TypeName == buildingType) : null;
        if (prefab == null) return $"{buildingType} cannot be built";

        BuildingScript townCenter = TownCenter(team);
        if (townCenter == null) return "no Town Center";

        WorldGrid grid = WorldGrid.Instance;
        Vector2Int center = grid.WorldToCell(townCenter.transform.position);
        int start = prefab.RequiredTerrain == TerrainType.Empty ? 3 : 0;

        for (int r = start; r <= 30; r++)
            for (int x = center.x - r; x <= center.x + r; x++)
                for (int z = center.y - r; z <= center.y + r; z++)
                {
                    if (Mathf.Max(Mathf.Abs(x - center.x), Mathf.Abs(z - center.y)) != r) continue;
                    if (FogOfWar.Instance != null && FogOfWar.Instance.Team == team && !FogOfWar.Instance.IsExplored(x, z)) continue;

                    Vector2Int cell = new Vector2Int(x, z);
                    if (!CommandService.CanPlaceBuilding(team, prefab, cell)) continue;
                    BuildingScript placed = CommandService.PlaceBuilding(team, prefab, cell);
                    return placed != null || NetworkGame.ShouldRelay ? $"built at cell {x},{z}" : "placement failed";
                }

        return ResourceManager.Instance.CanAfford(team, prefab.Cost) ? "no free spot found" : "not enough resources";
    }

    private static string Gather(int team, string resource, int count)
    {
        ResourceType type = resource == "Nanofiber" ? ResourceType.Nanofiber : ResourceType.Crypto;
        BuildingScript townCenter = TownCenter(team);
        Vector3 home = townCenter != null ? townCenter.transform.position : Vector3.zero;

        ResourceNode node = OwnBuildings(team)
            .Select(b => b.GetComponent<ResourceNode>())
            .Where(n => n != null && n.Type == type)
            .OrderBy(n => (n.transform.position - home).sqrMagnitude)
            .FirstOrDefault();
        if (node == null) return $"no {resource} extractor";

        List<UnitScript> workers = OwnUnits(team).Where(u => u.GetComponent<Gatherer>() != null)
            .OrderByDescending(u => u.IsIdle).ToList();
        int idle = workers.Count(u => u.IsIdle);
        int take = count > 0 ? count : Mathf.Max(idle, 1);
        List<UnitScript> chosen = workers.Take(take).ToList();
        if (chosen.Count == 0) return "no workers";

        return CommandService.Gather(team, chosen, node) ? $"{chosen.Count} workers gathering {resource}" : "gather failed";
    }

    private static string Research(int team, string tech)
    {
        foreach (BuildingScript building in OwnBuildings(team))
        {
            TechResearch research = building.GetComponent<TechResearch>();
            if (research != null && research.TechName == tech && research.CanResearch)
                return CommandService.Research(team, building) ? $"researching {tech}" : "not enough resources";
        }
        return $"{tech} cannot be researched now";
    }

    private static string Attack(int team, int targetId)
    {
        Entity target = CommandService.FindEntity(targetId);
        if (target == null) return "target no longer exists";

        List<UnitScript> army = Army(team);
        if (army.Count == 0) return "no military units";
        return CommandService.Attack(team, army, target) ? $"{army.Count} units attacking {target.TypeName}" : "target not visible";
    }

    private static string Defend(int team)
    {
        BuildingScript townCenter = TownCenter(team);
        if (townCenter == null) return "no Town Center";

        List<UnitScript> army = Army(team);
        if (army.Count == 0) return "no military units";

        Vector3 toCenter = (Vector3.zero - townCenter.transform.position).normalized;
        Vector3 point = townCenter.transform.position + toCenter * WorldGrid.Instance.CellSize * 3f;
        return CommandService.Move(team, army, point) ? $"{army.Count} units defending" : "move failed";
    }

    private static IEnumerable<UnitScript> OwnUnits(int team) => UnitScript.all.Where(u => u != null && u.team == team);

    private static IEnumerable<BuildingScript> OwnBuildings(int team) => BuildingScript.all.Where(b => b != null && b.team == team);

    private static List<UnitScript> Army(int team) => OwnUnits(team).Where(u => u.CanAttack).ToList();

    private static BuildingScript TownCenter(int team) => OwnBuildings(team).FirstOrDefault(b => b.GetComponent<DropOff>() != null);
}
