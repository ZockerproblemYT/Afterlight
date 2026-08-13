#if UNITY_EDITOR
using System;
using System.Linq;
using Afterlight.Networking;
using Afterlight.Player;
using FishNet.Editing;
using FishNet.Managing;
using FishNet.Managing.Transporting;
using FishNet.Object;
using FishNet.Transporting.Tugboat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Afterlight.Editor
{
    /// <summary>
    /// Non-destructive, idempotent composition of the production player and FishNet session.
    /// It deliberately uses Unity APIs rather than hand-authored YAML identifiers.
    /// </summary>
    public static class AfterlightFishNetSetup
    {
        private const string PlayerPrefabPath = "Assets/Project/Prefabs/Networking/AfterlightNetworkPlayer.prefab";

        [MenuItem("Tools/Afterlight/Networking/Compose Open Gameplay Scene")]
        public static void ComposeOpenGameplayScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before composing networking.");

            PlayerContext source = FindStandalonePlayer();
            GameObject prefab = CreateOrUpdatePlayerPrefab(source);
            NetworkObject networkPlayer = prefab.GetComponent<NetworkObject>();
            PlayerSpawnPoint spawnPoint = GetOrCreateSpawnPoint(source.transform);
            NetworkManager manager = GetOrCreateNetworkManager();
            AfterlightNetworkSession session = GetOrAdd<AfterlightNetworkSession>(manager.gameObject);

            SerializedObject sessionObject = new(session);
            sessionObject.FindProperty("networkManager").objectReferenceValue = manager;
            sessionObject.FindProperty("playerPrefab").objectReferenceValue = networkPlayer;
            SerializedProperty points = sessionObject.FindProperty("playerSpawnPoints");
            points.arraySize = 1;
            points.GetArrayElementAtIndex(0).objectReferenceValue = spawnPoint;
            sessionObject.ApplyModifiedPropertiesWithoutUndo();

            RefreshDefaultPrefabsMenu.RebuildDefaultPrefabs();
            EditorUtility.SetDirty(session);
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            AssetDatabase.SaveAssets();

            ValidatePlayer(prefab);
            Debug.Log($"Afterlight FishNet composition is ready in '{manager.gameObject.scene.path}'. " +
                      "The legacy scene player was intentionally retained until a successful host Play Mode test.", manager);
            Selection.activeObject = manager.gameObject;
        }

        private static PlayerContext FindStandalonePlayer()
        {
            PlayerContext[] contexts = UnityEngine.Object.FindObjectsByType<PlayerContext>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(context => !EditorUtility.IsPersistent(context)).ToArray();
            if (contexts.Length != 1)
                throw new InvalidOperationException($"Expected exactly one scene PlayerContext to migrate, found {contexts.Length}.");
            return contexts[0];
        }

        private static GameObject CreateOrUpdatePlayerPrefab(PlayerContext source)
        {
            EnsureFolder("Assets/Project/Prefabs/Networking");
            GameObject instance = UnityEngine.Object.Instantiate(source.gameObject);
            instance.name = "AfterlightNetworkPlayer";
            try
            {
                PlayerContext context = instance.GetComponent<PlayerContext>();
                SerializedObject contextObject = new(context);
                contextObject.FindProperty("startAsLocalStandalonePlayer").boolValue = false;
                contextObject.ApplyModifiedPropertiesWithoutUndo();
                GetOrAdd<NetworkObject>(instance).SetIsSpawnable(true);
                GetOrAdd<AfterlightNetworkPlayer>(instance);
                ValidatePlayer(instance);
                return PrefabUtility.SaveAsPrefabAsset(instance, PlayerPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static NetworkManager GetOrCreateNetworkManager()
        {
            NetworkManager[] managers = UnityEngine.Object.FindObjectsByType<NetworkManager>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(manager => !EditorUtility.IsPersistent(manager)).ToArray();
            if (managers.Length > 1)
                throw new InvalidOperationException("More than one scene NetworkManager exists; resolve this before setup.");

            GameObject root = managers.Length == 1 ? managers[0].gameObject : new GameObject("Afterlight NetworkManager");
            NetworkManager manager = GetOrAdd<NetworkManager>(root);
            TransportManager transportManager = GetOrAdd<TransportManager>(root);
            Tugboat tugboat = GetOrAdd<Tugboat>(root);
            transportManager.Transport = tugboat;
            EditorUtility.SetDirty(transportManager);
            return manager;
        }

        private static PlayerSpawnPoint GetOrCreateSpawnPoint(Transform source)
        {
            PlayerSpawnPoint[] points = UnityEngine.Object.FindObjectsByType<PlayerSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(point => !EditorUtility.IsPersistent(point)).ToArray();
            if (points.Length > 0)
                return points[0];

            GameObject spawn = new("Player Spawn Point");
            spawn.transform.SetPositionAndRotation(source.position, source.rotation);
            return spawn.AddComponent<PlayerSpawnPoint>();
        }

        private static void ValidatePlayer(GameObject player)
        {
            PlayerContext context = player.GetComponent<PlayerContext>();
            if (player.GetComponent<NetworkObject>() == null || player.GetComponent<AfterlightNetworkPlayer>() == null || context == null)
                throw new InvalidOperationException("The network player graph is incomplete.");
            if (!context.Validate(out string error))
                throw new InvalidOperationException(error);
            if (context.Inventory == null || !context.Inventory.isPlayerInventory || !context.Inventory.transform.IsChildOf(player.transform))
                throw new InvalidOperationException("The player Inventory must be marked as player-owned and live inside the prefab.");
            if (player.GetComponent<PlayerController>() == null || player.GetComponent<PlayerStats>() == null ||
                player.GetComponent<PlayerEquipment>() == null || player.GetComponent<PlayerInteractor>() == null ||
                player.GetComponent<PlayerInput>() == null || player.GetComponent<Rigidbody>() == null ||
                player.GetComponentInChildren<Collider>(true) == null || player.GetComponentInChildren<Animator>(true) == null ||
                player.GetComponentInChildren<Camera>(true) == null || player.GetComponentInChildren<AudioListener>(true) == null)
                throw new InvalidOperationException("The migrated player is missing a required gameplay or presentation component.");
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component => target.GetComponent<T>() ?? target.AddComponent<T>();

        private static void EnsureFolder(string path)
        {
            string current = "Assets";
            foreach (string segment in path.Split('/').Skip(1))
            {
                string next = $"{current}/{segment}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, segment);
                current = next;
            }
        }
    }
}
#endif
