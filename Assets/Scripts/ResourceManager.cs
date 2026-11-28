using UnityEngine;

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance { get; private set; }

    [SerializeField] private TeamResources[] teams = new TeamResources[2];

    public TeamResources Get(int team) => teams[team];

    void Awake()
    {
        Instance = this;
    }

    public void Add(int team, ResourceType type, int amount)
    {
        TeamResources r = teams[team];
        switch (type)
        {
            case ResourceType.Crypto: r.crypto += amount; break;
            case ResourceType.Nanofiber: r.nanofiber += amount; break;
            case ResourceType.Sustenance: r.sustenance += amount; break;
        }
    }

    public int GetAmount(int team, ResourceType type)
    {
        TeamResources r = teams[team];
        switch (type)
        {
            case ResourceType.Crypto: return r.crypto;
            case ResourceType.Nanofiber: return r.nanofiber;
            case ResourceType.Sustenance: return r.sustenance;
        }
        return 0;
    }

    public bool CanAfford(int team, Cost cost)
    {
        TeamResources r = teams[team];
        return r.crypto >= cost.crypto && r.nanofiber >= cost.nanofiber && r.sustenance >= cost.sustenance;
    }

    public bool TrySpend(int team, Cost cost)
    {
        if (!CanAfford(team, cost)) return false;
        TeamResources r = teams[team];
        r.crypto -= cost.crypto;
        r.nanofiber -= cost.nanofiber;
        r.sustenance -= cost.sustenance;
        return true;
    }
}

public enum ResourceType { Crypto, Nanofiber, Sustenance }

[System.Serializable]
public class TeamResources
{
    public int crypto;
    public int nanofiber;
    public int sustenance;
}

[System.Serializable]
public class Cost
{
    public int crypto;
    public int nanofiber;
    public int sustenance;
}