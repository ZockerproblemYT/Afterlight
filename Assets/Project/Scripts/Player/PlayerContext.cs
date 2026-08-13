using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Afterlight.Player
{
    /// <summary>
    /// Explicit object graph for one player entity. Networking adapters configure authority and
    /// ownership after the server spawns the entity; gameplay code never discovers "the player".
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerContext : MonoBehaviour
    {
        [Header("Gameplay components")]
        [SerializeField] private PlayerController controller;
        [SerializeField] private PlayerStats stats;
        [SerializeField] private Inventory inventory;
        [SerializeField] private PlayerEquipment equipment;
        [SerializeField] private PlayerInteractor interactor;

        [Header("Owner-only presentation")]
        [SerializeField] private PlayerInput playerInput;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private AudioListener audioListener;

        [Header("Scene migration")]
        [SerializeField, Tooltip("Only for the current non-networked scene player. Network prefabs must leave this disabled.")]
        private bool startAsLocalStandalonePlayer;

        public PlayerController Controller => controller;
        public PlayerStats Stats => stats;
        public Inventory Inventory => inventory;
        public PlayerEquipment Equipment => equipment;
        public PlayerInteractor Interactor => interactor;
        public PlayerInput Input => playerInput;
        public Transform ViewTransform => playerCamera != null ? playerCamera.transform : null;
        public bool IsLocalOwner { get; private set; }
        public bool HasServerAuthority { get; private set; }
        public bool IsConfigured { get; private set; }

        public event Action<PlayerContext> RuntimeRoleChanged;

        private void Awake()
        {
            ResolveEntityComponents();
            SetOwnerPresentationActive(false);

            if (startAsLocalStandalonePlayer)
                ConfigureRuntimeRole(true, true);
        }

        /// <summary>
        /// Called by the session adapter after spawn. Ownership enables presentation/input only;
        /// server authority controls simulation of critical state.
        /// </summary>
        public void ConfigureRuntimeRole(bool isLocalOwner, bool hasServerAuthority)
        {
            IsLocalOwner = isLocalOwner;
            HasServerAuthority = hasServerAuthority;
            IsConfigured = true;
            SetOwnerPresentationActive(isLocalOwner);
            RuntimeRoleChanged?.Invoke(this);
        }

        public bool Validate(out string error)
        {
            if (controller == null || stats == null || inventory == null || equipment == null || interactor == null)
            {
                error = $"PlayerContext on '{name}' has an incomplete gameplay object graph.";
                return false;
            }

            if (playerInput == null || playerCamera == null || audioListener == null)
            {
                error = $"PlayerContext on '{name}' has incomplete owner presentation references.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private void ResolveEntityComponents()
        {
            controller ??= GetComponent<PlayerController>();
            stats ??= GetComponent<PlayerStats>();
            equipment ??= GetComponent<PlayerEquipment>();
            interactor ??= GetComponent<PlayerInteractor>();
            playerInput ??= GetComponent<PlayerInput>();
        }

        private void SetOwnerPresentationActive(bool active)
        {
            if (playerInput != null)
                playerInput.enabled = active;
            if (playerCamera != null)
                playerCamera.enabled = active;
            if (audioListener != null)
                audioListener.enabled = active;
            if (interactor != null)
                interactor.enabled = active;
            if (controller != null)
                controller.enabled = active;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            ResolveEntityComponents();
        }
#endif
    }
}
