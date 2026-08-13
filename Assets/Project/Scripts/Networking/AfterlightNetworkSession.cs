using System;
using System.Collections.Generic;
using Afterlight.Player;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Object;
using FishNet.Transporting;
using UnityEngine;

namespace Afterlight.Networking
{
    /// <summary>
    /// Production session composition root. It owns process startup and the authoritative player
    /// lifecycle while FishNet's single NetworkManager owns transport and replication services.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AfterlightNetworkSession : MonoBehaviour
    {
        [Header("FishNet composition root")]
        [SerializeField] private NetworkManager networkManager;
        [SerializeField] private NetworkObject playerPrefab;
        [SerializeField] private PlayerSpawnPoint[] playerSpawnPoints = Array.Empty<PlayerSpawnPoint>();
        [SerializeField] private bool startAutomatically = true;

        private readonly Dictionary<int, NetworkObject> players = new();
        private ServerConfiguration configuration;
        private int nextSpawnPoint;
        private bool subscribed;
        private bool started;

        public NetworkManager NetworkManager => networkManager;
        public ServerConfiguration Configuration => configuration;

        private void Awake()
        {
            if (!ValidateComposition(out string error))
            {
                Debug.LogError(error, this);
                enabled = false;
                return;
            }

            SubscribeServerEvents();
        }

        private void Start()
        {
            if (startAutomatically)
                StartConfiguredSession(Environment.GetCommandLineArgs());
        }

        private void OnDestroy()
        {
            UnsubscribeServerEvents();
        }

        public bool StartConfiguredSession(IReadOnlyList<string> arguments)
        {
            if (!enabled)
                return false;

            if (started)
            {
                Debug.LogWarning("The Afterlight network session is already running.", this);
                return true;
            }

            if (!ServerConfiguration.TryParse(arguments, out configuration, out string error))
            {
                Debug.LogError($"Cannot start Afterlight networking: {error}", this);
                return false;
            }

#if UNITY_SERVER
            configuration.ForceDedicatedServer();
#endif

            Transport transport = networkManager.TransportManager.Transport;
            if (transport == null)
            {
                Debug.LogError("The central FishNet NetworkManager has no configured transport.", this);
                return false;
            }

            transport.SetPort(configuration.Port);
            transport.SetClientAddress(configuration.Address);

            if (configuration.RunsServer() && !networkManager.ServerManager.StartConnection())
                return FailStartup("server");

            if (configuration.RunsClient() && !networkManager.ClientManager.StartConnection())
            {
                if (configuration.RunsServer())
                    networkManager.ServerManager.StopConnection(true);
                return FailStartup("client");
            }

            Debug.Log($"Afterlight network session started as {configuration.RunMode} on port {configuration.Port}.", this);
            started = true;
            return true;
        }

        public bool ValidateComposition(out string error)
        {
            if (networkManager == null)
            {
                error = "AfterlightNetworkSession requires the central FishNet NetworkManager.";
                return false;
            }

            if (NetworkManager.Instances.Count > 1)
            {
                error = "Afterlight supports exactly one FishNet NetworkManager.";
                return false;
            }

            if (playerPrefab == null || playerPrefab.GetComponent<AfterlightNetworkPlayer>() == null)
            {
                error = "The player prefab must contain NetworkObject and AfterlightNetworkPlayer.";
                return false;
            }

            if (!playerPrefab.GetIsSpawnable())
            {
                error = "The network player prefab must be marked as spawnable in FishNet.";
                return false;
            }

            PlayerContext context = playerPrefab.GetComponent<PlayerContext>();
            if (context == null || !context.Validate(out error))
                return false;

            if (context.Inventory == null || !context.Inventory.isPlayerInventory)
            {
                error = "The network player prefab requires its own player Inventory.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private void SubscribeServerEvents()
        {
            if (subscribed)
                return;

            networkManager.ServerManager.OnAuthenticationResult += OnAuthenticationResult;
            networkManager.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
            subscribed = true;
        }

        private void UnsubscribeServerEvents()
        {
            if (!subscribed || networkManager == null || networkManager.ServerManager == null)
                return;

            networkManager.ServerManager.OnAuthenticationResult -= OnAuthenticationResult;
            networkManager.ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
            subscribed = false;
        }

        private void OnAuthenticationResult(NetworkConnection connection, bool authenticated)
        {
            if (!authenticated || players.ContainsKey(connection.ClientId))
                return;

            Pose spawnPose = GetNextSpawnPose();
            NetworkObject player = Instantiate(playerPrefab, spawnPose.position, spawnPose.rotation);
            networkManager.ServerManager.Spawn(player, connection);
            players.Add(connection.ClientId, player);
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState != RemoteConnectionState.Stopped ||
                !players.Remove(connection.ClientId, out NetworkObject player) || player == null)
                return;

            networkManager.ServerManager.Despawn(player);
        }

        private Pose GetNextSpawnPose()
        {
            if (playerSpawnPoints.Length == 0)
                return new Pose(transform.position, transform.rotation);

            PlayerSpawnPoint result = playerSpawnPoints[nextSpawnPoint % playerSpawnPoints.Length];
            nextSpawnPoint++;
            return result != null ? result.GetPose() : new Pose(transform.position, transform.rotation);
        }

        private bool FailStartup(string endpoint)
        {
            Debug.LogError($"FishNet failed to start the {endpoint} endpoint.", this);
            return false;
        }
    }
}
