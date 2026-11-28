using UnityEngine;

public static class SystemsBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateLauncher()
    {
        if (Object.FindAnyObjectByType<GameManagerScript>() == null) return;
        new GameObject("Network Launcher").AddComponent<NetworkLauncher>();
    }

    public static void CreateSystems()
    {
        GameObject systems = new GameObject("Systems");
        systems.AddComponent<MatchManager>();
        systems.AddComponent<FogOfWar>();
        systems.AddComponent<SnapshotDebug>();
        systems.AddComponent<AICommander>();
    }
}
