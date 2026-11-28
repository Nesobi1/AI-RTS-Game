using UnityEngine;

public static class SnapshotBuilder
{
    public static GameSnapshot Build(int team)
    {
        WorldGrid grid = WorldGrid.Instance;
        FogOfWar fog = FogOfWar.Instance;
        TeamResources resources = ResourceManager.Instance.Get(team);

        GameSnapshot snapshot = new GameSnapshot
        {
            team = team,
            time = Mathf.Round(Time.timeSinceLevelLoad),
            mapWidth = grid.Width,
            mapHeight = grid.Height,
            resources = new ResourceAmounts
            {
                crypto = resources.crypto,
                nanofiber = resources.nanofiber,
                sustenance = resources.sustenance
            }
        };

        foreach (UnitScript unit in UnitScript.all)
        {
            Vector2Int cell = grid.WorldToCell(unit.transform.position);

            if (unit.team == team)
            {
                snapshot.units.Add(new OwnUnitInfo
                {
                    id = unit.EntityId,
                    type = unit.TypeName,
                    x = cell.x,
                    z = cell.y,
                    health = unit.Health,
                    idle = unit.IsIdle
                });
            }
            else if (fog != null && fog.Team == team && fog.IsVisible(unit.transform.position))
            {
                snapshot.visibleEnemies.Add(ToEnemy(unit, cell));
            }
        }

        foreach (BuildingScript building in BuildingScript.all)
        {
            Vector2Int cell = grid.WorldToCell(building.transform.position);

            if (building.team == team)
            {
                OwnBuildingInfo info = new OwnBuildingInfo
                {
                    id = building.EntityId,
                    type = building.TypeName,
                    x = cell.x,
                    z = cell.y,
                    health = building.Health
                };

                UnitTrainer trainer = building.GetComponent<UnitTrainer>();
                if (trainer != null)
                {
                    foreach (UnitScript prefab in trainer.TrainableUnits)
                        info.canTrain.Add(prefab.TypeName);
                    info.trainingQueue = trainer.QueueCount;
                }

                TechResearch research = building.GetComponent<TechResearch>();
                if (research != null && !TechManager.Has(team, research.TechName))
                {
                    info.research = research.TechName;
                    info.researching = research.InProgress;
                }

                snapshot.buildings.Add(info);
            }
            else if (fog != null && fog.Team == team && fog.IsVisible(building.transform.position))
            {
                snapshot.visibleEnemies.Add(ToEnemy(building, cell));
            }
        }

        if (fog != null && fog.Team == team)
        {
            foreach (FogOfWar.Ghost ghost in fog.RememberedBuildings)
            {
                Vector2Int cell = grid.WorldToCell(ghost.position);
                snapshot.rememberedEnemyBuildings.Add(new EnemyInfo { id = ghost.id, type = ghost.type, x = cell.x, z = cell.y, health = -1 });
            }
        }

        snapshot.researchedTech.AddRange(TechManager.Researched(team));

        for (int x = 0; x < grid.Width; x++)
            for (int z = 0; z < grid.Height; z++)
            {
                Cell cell = grid.GetCell(x, z);
                if (cell.terrain == TerrainType.Empty) continue;
                if (fog != null && fog.Team == team && !fog.IsExplored(x, z)) continue;

                bool ownExtractor = cell.occupant != null && cell.occupant.team == team;
                snapshot.knownResourceTiles.Add(new ResourceTileInfo
                {
                    type = cell.terrain.ToString(),
                    x = x,
                    z = z,
                    hasExtractor = ownExtractor
                });
            }

        return snapshot;
    }

    public static string ToJson(int team, bool pretty = false)
    {
        return JsonUtility.ToJson(Build(team), pretty);
    }

    private static EnemyInfo ToEnemy(Entity entity, Vector2Int cell)
    {
        return new EnemyInfo
        {
            id = entity.EntityId,
            type = entity.TypeName,
            x = cell.x,
            z = cell.y,
            health = entity.Health
        };
    }
}
