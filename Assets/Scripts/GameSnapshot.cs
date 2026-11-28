using System;
using System.Collections.Generic;

[Serializable]
public class GameSnapshot
{
    public int team;
    public float time;
    public int mapWidth;
    public int mapHeight;
    public ResourceAmounts resources = new ResourceAmounts();
    public List<OwnUnitInfo> units = new List<OwnUnitInfo>();
    public List<OwnBuildingInfo> buildings = new List<OwnBuildingInfo>();
    public List<EnemyInfo> visibleEnemies = new List<EnemyInfo>();
    public List<EnemyInfo> rememberedEnemyBuildings = new List<EnemyInfo>();
    public List<string> researchedTech = new List<string>();
    public List<ResourceTileInfo> knownResourceTiles = new List<ResourceTileInfo>();
}

[Serializable]
public class ResourceAmounts
{
    public int crypto;
    public int nanofiber;
    public int sustenance;
}

[Serializable]
public class OwnUnitInfo
{
    public int id;
    public string type;
    public int x;
    public int z;
    public float health;
    public bool idle;
}

[Serializable]
public class OwnBuildingInfo
{
    public int id;
    public string type;
    public int x;
    public int z;
    public float health;
    public List<string> canTrain = new List<string>();
    public int trainingQueue;
    public string research;
    public bool researching;
}

[Serializable]
public class EnemyInfo
{
    public int id;
    public string type;
    public int x;
    public int z;
    public float health;
}

[Serializable]
public class ResourceTileInfo
{
    public string type;
    public int x;
    public int z;
    public bool hasExtractor;
}
