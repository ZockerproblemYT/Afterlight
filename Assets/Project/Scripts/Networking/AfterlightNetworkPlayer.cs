using Afterlight.Player;
using FishNet.Connection;
using FishNet.Object;
using UnityEngine;

namespace Afterlight.Networking
{
    /// <summary>
    /// FishNet authority adapter for a player entity. Gameplay systems consume PlayerContext and
    /// remain independent from FishNet's session-scoped object and connection identifiers.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkObject), typeof(PlayerContext))]
    public sealed class AfterlightNetworkPlayer : NetworkBehaviour
    {
        private PlayerContext playerContext;

        private void Awake()
        {
            playerContext = GetComponent<PlayerContext>();
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            ApplyRuntimeRole();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            ApplyRuntimeRole();
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ApplyRuntimeRole();
        }

        public override void OnOwnershipClient(NetworkConnection previousOwner)
        {
            base.OnOwnershipClient(previousOwner);
            ApplyRuntimeRole();
        }

        public override void OnStopNetwork()
        {
            playerContext.ConfigureRuntimeRole(false, false);
            base.OnStopNetwork();
        }

        private void ApplyRuntimeRole()
        {
            if (playerContext == null)
            {
                Debug.LogError("A network player requires PlayerContext on its root object.", this);
                return;
            }

            // A host is both owner and server. A dedicated server never enables presentation.
            playerContext.ConfigureRuntimeRole(IsClientInitialized && IsOwner, IsServerInitialized);
        }
    }
}
