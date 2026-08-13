using System;
using UnityEngine;

namespace Afterlight.Networking
{
    /// <summary>
    /// Stable persistence identity. This is deliberately separate from FishNet's runtime ObjectId,
    /// which is only valid for one network session.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PersistentEntityId : MonoBehaviour
    {
        [SerializeField, Tooltip("Server-owned stable ID. Scene-authored entities may be assigned in the editor.")]
        private string value;

        public bool IsAssigned => Guid.TryParseExact(value, "N", out _);
        public string Value => IsAssigned ? value : string.Empty;

        /// <summary>Assigns a newly spawned entity's ID. Call only from server spawn authority.</summary>
        public void AssignNewOnServer()
        {
            AssignOnServer(Guid.NewGuid());
        }

        /// <summary>Restores a persisted entity's ID. Call before exposing the entity to observers.</summary>
        public void AssignOnServer(Guid id)
        {
            if (id == Guid.Empty)
                throw new ArgumentException("Persistent entity IDs cannot be empty.", nameof(id));

            string next = id.ToString("N");
            if (IsAssigned && !string.Equals(value, next, StringComparison.Ordinal))
                throw new InvalidOperationException($"Persistent ID on '{name}' is immutable once assigned.");

            value = next;
        }

        public bool TryGetGuid(out Guid id) => Guid.TryParseExact(value, "N", out id);
    }
}
