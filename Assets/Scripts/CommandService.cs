using System.Collections.Generic;
using UnityEngine;

public static class CommandService
{
    public static bool Move(int team, IList<UnitScript> units, Vector3 point, float gap = 1f)
    {
        if (NetworkGame.ShouldRelay)
        {
            NetworkGame.Instance.RPC_Move(team, NetworkGame.Ids(units), point, gap);
            return true;
        }

        List<UnitScript> own = Owned(team, units);
        if (own.Count == 0) return false;

        float maxRadius = 0f;
        foreach (UnitScript unit in own)
            maxRadius = Mathf.Max(maxRadius, unit.Radius);

        List<Vector3> positions = FormationPositions(point, own.Count, maxRadius * 2f + gap);
        for (int i = 0; i < own.Count; i++)
            own[i].MoveTo(positions[i]);
        return true;
    }

    public static bool Attack(int team, IList<UnitScript> units, Entity target)
    {
        if (target == null || target.team == team || !IsKnown(team, target)) return false;
        if (NetworkGame.ShouldRelay)
        {
            NetworkGame.Instance.RPC_Attack(team, NetworkGame.Ids(units), target.EntityId);
            return true;
        }

        List<UnitScript> own = Owned(team, units);
        foreach (UnitScript unit in own)
            unit.Attack(target);
        return own.Count > 0;
    }

    public static bool Gather(int team, IList<UnitScript> units, ResourceNode node)
    {
        BuildingScript building = node != null ? node.GetComponent<BuildingScript>() : null;
        if (building == null || building.team != team) return false;
        if (NetworkGame.ShouldRelay)
        {
            NetworkGame.Instance.RPC_Gather(team, NetworkGame.Ids(units), building.EntityId);
            return true;
        }

        bool any = false;
        foreach (UnitScript unit in Owned(team, units))
        {
            Gatherer gatherer = unit.GetComponent<Gatherer>();
            if (gatherer == null) continue;
            gatherer.Gather(node);
            any = true;
        }
        return any;
    }

    public static bool Train(int team, BuildingScript building, UnitScript prefab)
    {
        if (building == null || building.team != team || prefab == null) return false;
        if (NetworkGame.ShouldRelay)
        {
            NetworkGame.Instance.RPC_Train(team, building.EntityId, prefab.TypeName);
            return true;
        }

        UnitTrainer trainer = building.GetComponent<UnitTrainer>();
        if (trainer == null || !trainer.TrainableUnits.Contains(prefab)) return false;
        return trainer.Train(prefab);
    }

    public static bool Research(int team, BuildingScript building)
    {
        if (building == null || building.team != team) return false;
        if (NetworkGame.ShouldRelay)
        {
            NetworkGame.Instance.RPC_Research(team, building.EntityId);
            return true;
        }

        TechResearch research = building.GetComponent<TechResearch>();
        if (research == null || !research.CanResearch) return false;
        research.Research();
        return research.InProgress;
    }

    public static bool CanPlaceBuilding(int team, BuildingScript prefab, Vector2Int cell, int quarterTurns = 0)
    {
        WorldGrid grid = WorldGrid.Instance;
        if (prefab == null) return false;
        Vector2Int size = BuildingScript.RotatedSize(prefab.BaseSize, quarterTurns);
        if (!grid.CanPlace(cell, size, prefab.RequiredTerrain)) return false;
        if (!ResourceManager.Instance.CanAfford(team, prefab.Cost)) return false;

        Vector3 halfExtents = new Vector3(size.x, 0, size.y) * grid.CellSize / 2f;
        halfExtents.y = 2f;
        Vector3 center = BuildingPosition(cell, size) + Vector3.up * halfExtents.y;
        return Physics.OverlapBox(center, halfExtents, Quaternion.identity, LayerMask.GetMask("Unit")).Length == 0;
    }

    public static BuildingScript PlaceBuilding(int team, BuildingScript prefab, Vector2Int cell, int quarterTurns = 0)
    {
        if (!CanPlaceBuilding(team, prefab, cell, quarterTurns)) return null;
        if (NetworkGame.ShouldRelay)
        {
            NetworkGame.Instance.RPC_PlaceBuilding(team, prefab.TypeName, cell.x, cell.y, quarterTurns);
            return null;
        }
        if (!ResourceManager.Instance.TrySpend(team, prefab.Cost)) return null;

        Vector2Int size = BuildingScript.RotatedSize(prefab.BaseSize, quarterTurns);
        return NetworkGame.SpawnEntity(prefab, BuildingPosition(cell, size), team, Quaternion.Euler(0f, 90f * quarterTurns, 0f));
    }

    public static Vector3 BuildingPosition(Vector2Int cell, Vector2Int size)
    {
        WorldGrid grid = WorldGrid.Instance;
        Vector3 corner = grid.GetCellCenter(cell.x, cell.y) - new Vector3(grid.CellSize, 0, grid.CellSize) / 2f;
        return corner + new Vector3(size.x, 0, size.y) * grid.CellSize / 2f;
    }

    public static Entity FindEntity(int id)
    {
        foreach (UnitScript unit in UnitScript.all)
            if (unit.EntityId == id) return unit;
        foreach (BuildingScript building in BuildingScript.all)
            if (building.EntityId == id) return building;
        return null;
    }

    public static bool IsKnown(int team, Entity entity)
    {
        FogOfWar fog = FogOfWar.Instance;
        if (fog == null || fog.Team != team) return true;
        return fog.IsKnown(entity);
    }

    private static List<UnitScript> Owned(int team, IList<UnitScript> units)
    {
        List<UnitScript> own = new List<UnitScript>();
        foreach (UnitScript unit in units)
            if (unit != null && unit.team == team) own.Add(unit);
        return own;
    }

    private static List<Vector3> FormationPositions(Vector3 center, int count, float spacing)
    {
        List<Vector3> positions = new List<Vector3>();
        int columns = Mathf.CeilToInt(Mathf.Sqrt(count));
        int rows = Mathf.CeilToInt(count / (float)columns);

        for (int i = 0; i < count; i++)
        {
            int row = i / columns;
            int col = i % columns;
            float x = (col - (columns - 1) / 2f) * spacing;
            float z = (row - (rows - 1) / 2f) * spacing;
            positions.Add(center + new Vector3(x, 0f, z));
        }

        return positions;
    }
}
