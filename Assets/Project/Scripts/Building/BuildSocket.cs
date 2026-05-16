using UnityEngine;

public class BuildSocket : MonoBehaviour
{
    [Tooltip("Mit welchen Struktur-Typen darf hier verbunden werden?")]
    public StructureType[] allowedConnections = new StructureType[1]; // z. B. Foundation, Wall, Ceiling

    [Tooltip("Wie weit darf der Snap entfernt sein?")]
    public float snapRange = 0.5f;

    [Tooltip("Optional: Beschreibender Name (z. B. 'Top', 'Side', 'Bottom')")]
    public string socketName = "Socket";

    // Prüft, ob der Socket den gegebenen Typ erlaubt
    public bool Allows(StructureType type)
    {
        if (allowedConnections == null) return false;
        foreach (var t in allowedConnections)
        {
            if (t == type)
                return true;
        }
        return false;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(transform.position, 0.08f);
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * 0.3f);
        UnityEditor.Handles.Label(transform.position + Vector3.up * 0.1f, socketName);
    }
#endif
}
