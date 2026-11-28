using Fusion;
using UnityEditor;
using UnityEngine;

public static class NetworkSetup
{
    private static readonly string[] EntityPrefabs =
    {
        "Assets/Prefabs/Soldier.prefab",
        "Assets/Prefabs/TownCenterNode.prefab",
        "Assets/Prefabs/BarrackNode.prefab",
        "Assets/Prefabs/CryptoMine.prefab",
        "Assets/Prefabs/NanofiberFactory.prefab",
        "Assets/Prefabs/NutriantVat.prefab",
    };

    private const string NetworkGamePath = "Assets/Resources/NetworkGame.prefab";

    [MenuItem("RTS/Setup Networking")]
    private static void Setup()
    {
        foreach (string path in EntityPrefabs)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root.GetComponent<NetworkObject>() == null) root.AddComponent<NetworkObject>();
            if (root.GetComponent<UnitScript>() != null && root.GetComponent<NetworkTransform>() == null)
                root.AddComponent<NetworkTransform>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        if (AssetDatabase.LoadAssetAtPath<GameObject>(NetworkGamePath) == null)
        {
            GameObject game = new GameObject("NetworkGame");
            game.AddComponent<NetworkObject>();
            game.AddComponent<NetworkGame>();
            PrefabUtility.SaveAsPrefabAsset(game, NetworkGamePath);
            Object.DestroyImmediate(game);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("RTS networking setup done.");
    }
}
