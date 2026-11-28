using System.Collections.Generic;
using System.Linq;
using Fusion;
using UnityEngine;

public class NetworkGame : NetworkBehaviour
{
    public static NetworkGame Instance { get; private set; }

    public static bool IsAuthority => Instance == null || Instance.HasStateAuthority;
    public static bool ShouldRelay => Instance != null && !Instance.HasStateAuthority;

    [Networked] public int Seed { get; set; }
    [Networked, Capacity(2)] public NetworkArray<int> Crypto => default;
    [Networked, Capacity(2)] public NetworkArray<int> Nanofiber => default;
    [Networked, Capacity(2)] public NetworkArray<int> Sustenance => default;

    public override void Spawned()
    {
        Instance = this;
        int playerTeam = FindAnyObjectByType<GameManagerScript>().PlayerTeam;
        FindAnyObjectByType<MapGenerator>().Generate(Seed, HasStateAuthority, playerTeam);
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (Instance == this) Instance = null;
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;
        for (int t = 0; t < 2; t++)
        {
            TeamResources r = ResourceManager.Instance.Get(t);
            Crypto.Set(t, r.crypto);
            Nanofiber.Set(t, r.nanofiber);
            Sustenance.Set(t, r.sustenance);
        }
    }

    public override void Render()
    {
        if (HasStateAuthority) return;
        for (int t = 0; t < 2; t++)
        {
            TeamResources r = ResourceManager.Instance.Get(t);
            r.crypto = Crypto[t];
            r.nanofiber = Nanofiber[t];
            r.sustenance = Sustenance[t];
        }
    }

    public static T SpawnEntity<T>(T prefab, Vector3 position, int team, Quaternion? rotation = null) where T : Entity
    {
        Quaternion spawnRotation = rotation ?? Quaternion.identity;
        if (Instance == null)
        {
            T local = Instantiate(prefab, position, spawnRotation);
            local.team = team;
            return local;
        }

        return Instance.Runner.Spawn(prefab, position, spawnRotation, null,
            (runner, obj) => obj.GetComponent<Entity>().team = team);
    }

    public static void CompleteTech(int team, string tech, float bonus)
    {
        if (Instance == null) TechManager.Complete(team, tech, bonus);
        else Instance.RPC_TechComplete(team, tech, bonus);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_TechComplete(int team, string tech, float bonus)
    {
        TechManager.Complete(team, tech, bonus);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_Move(int team, string unitIds, Vector3 point, float gap, RpcInfo info = default)
    {
        if (Allowed(team, info)) CommandService.Move(team, Units(unitIds), point, gap);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_Attack(int team, string unitIds, int targetId, RpcInfo info = default)
    {
        if (Allowed(team, info)) CommandService.Attack(team, Units(unitIds), CommandService.FindEntity(targetId));
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_Gather(int team, string unitIds, int nodeBuildingId, RpcInfo info = default)
    {
        if (!Allowed(team, info)) return;
        Entity building = CommandService.FindEntity(nodeBuildingId);
        ResourceNode node = building != null ? building.GetComponent<ResourceNode>() : null;
        CommandService.Gather(team, Units(unitIds), node);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_Train(int team, int buildingId, string unitType, RpcInfo info = default)
    {
        if (!Allowed(team, info)) return;
        BuildingScript building = CommandService.FindEntity(buildingId) as BuildingScript;
        UnitTrainer trainer = building != null ? building.GetComponent<UnitTrainer>() : null;
        UnitScript prefab = trainer != null ? trainer.TrainableUnits.FirstOrDefault(u => u.TypeName == unitType) : null;
        CommandService.Train(team, building, prefab);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_Research(int team, int buildingId, RpcInfo info = default)
    {
        if (Allowed(team, info)) CommandService.Research(team, CommandService.FindEntity(buildingId) as BuildingScript);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_PlaceBuilding(int team, string buildingType, int x, int z, int quarterTurns, RpcInfo info = default)
    {
        if (!Allowed(team, info)) return;
        BuildMenu menu = FindAnyObjectByType<BuildMenu>();
        BuildingScript prefab = menu != null ? menu.Buildings.FirstOrDefault(b => b.TypeName == buildingType) : null;
        CommandService.PlaceBuilding(team, prefab, new Vector2Int(x, z), quarterTurns);
    }

    public static string Ids(IEnumerable<UnitScript> units)
    {
        return string.Join(",", units.Where(u => u != null).Select(u => u.EntityId));
    }

    private static List<UnitScript> Units(string ids)
    {
        List<UnitScript> units = new List<UnitScript>();
        foreach (string part in ids.Split(','))
            if (int.TryParse(part, out int id) && CommandService.FindEntity(id) is UnitScript unit)
                units.Add(unit);
        return units;
    }

    private bool Allowed(int team, RpcInfo info)
    {
        int senderTeam = info.Source == Runner.LocalPlayer ? 0 : 1;
        if (senderTeam == team) return true;
        Debug.LogWarning($"Rejected command for team {team} from player {info.Source} (team {senderTeam})");
        return false;
    }
}
