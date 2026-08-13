using UnityEngine;

namespace Afterlight.Networking
{
    /// <summary>
    /// Marks a server-authoritative player spawn location. The stable kind is intentionally small
    /// so selection policies can later distinguish initial, respawn, bed, and sleeping-bag spawns.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerSpawnPoint : MonoBehaviour
    {
        public enum SpawnKind
        {
            Initial,
            Respawn,
            Bed,
            SleepingBag
        }

        [SerializeField] private SpawnKind kind = SpawnKind.Initial;
        [SerializeField, Min(0)] private int priority;

        public SpawnKind Kind => kind;
        public int Priority => priority;

        public Pose GetPose() => new(transform.position, transform.rotation);

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.1f, 0.8f, 1f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, 0.4f);
            Gizmos.DrawRay(transform.position, transform.forward);
        }
#endif
    }
}
