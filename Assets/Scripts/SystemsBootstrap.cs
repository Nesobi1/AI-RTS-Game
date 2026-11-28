using UnityEngine;

public static class SystemsBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (Object.FindAnyObjectByType<GameManagerScript>() == null) return;

        GameObject systems = new GameObject("Systems");
        systems.AddComponent<MatchManager>();
        systems.AddComponent<FogOfWar>();
        systems.AddComponent<SnapshotDebug>();
        systems.AddComponent<AICommander>();
    }
}
