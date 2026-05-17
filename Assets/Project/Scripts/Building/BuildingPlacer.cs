using UnityEngine;

public class BuildingPlacer : MonoBehaviour
{
    [Header("Referenzen")]
    public Camera playerCamera;
    public RadialInventory radialInventory;
    public LayerMask placementMask;
    public LayerMask buildSurfaceMask; // 👈 Foundations & Ceilings (Layer: BuildSurface)
    public Transform placedParent;

    [Header("Platzierungswerte")]
    public float maxDistance = 10f;
    public float yOffset = 0.0f;
    public bool useCenterRay = true;
    public float snapSearchRange = 1.0f; // wie weit nach Sockets gesucht wird

    private GameObject currentGhost;
    private StructureDefinition currentDef;
    private int currentSlotIndex = -1;
    public bool IsPlacing { get; private set; } = false;

    // Zustand für Snapping/Stabilität
    private Transform lastSnapSocket = null;
    private bool hasValidSupport = false;

    // Cache für Ghost-Materialtönung
    private Renderer[] ghostRenderers;

    private void Update()
{
    if (!IsPlacing || currentGhost == null || currentDef == null) return;

    if (playerCamera == null)
    {
        Debug.LogError("❌ BuildingPlacer benötigt eine PlayerCamera-Referenz.");
        CancelPlacement();
        return;
    }

    // --- Raycast zum Boden / Terrain ---
    Ray ray = useCenterRay
        ? playerCamera.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f))
        : playerCamera.ScreenPointToRay(Input.mousePosition);

    if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, placementMask, QueryTriggerInteraction.Ignore))
    {
        currentGhost.transform.position = hit.point + Vector3.up * yOffset;
        Debug.DrawLine(ray.origin, hit.point, Color.green);
    }
    else
    {
        currentGhost.transform.position = playerCamera.transform.position + playerCamera.transform.forward * 3f;
        Debug.DrawRay(ray.origin, ray.direction * maxDistance, Color.red);
    }

    // --- Snap prüfen & Stabilität bewerten ---
    TrySnapToNearbySockets();
    hasValidSupport = HasValidSupport();

    // 🔹 Zusatz: Echtzeit-Kollisionsprüfung für Deployables
    bool blocked = false;
    if (currentDef.structureType == StructureType.Deployable)
    {
        hasValidSupport = CheckDeployableSupport(currentGhost.transform.position);

        // checke Überschneidungen mit anderen Strukturen
        Bounds bounds = GetGhostBounds(currentGhost);
        float radius = Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.85f;
        Vector3 center = bounds.center;

        Collider[] hits = Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore);

        foreach (var hitCol in hits)
        {
            if (hitCol.transform == currentGhost.transform) continue;
            var ps = hitCol.GetComponent<PlacedStructure>();
            if (ps == null) continue;

            if (ps.structureType == StructureType.Foundation || ps.structureType == StructureType.Ceiling)
                continue;

            blocked = true;
            break;
        }

        if (blocked)
            hasValidSupport = false; // rot färben
    }

    // --- Farbe je nach Status ---
    SetGhostTint(hasValidSupport ? new Color(0f, 1f, 0f, 0.4f)
                                 : new Color(1f, 0f, 0f, 0.4f));

    // --- Rotation mit Mausrad ---
    float scroll = Input.GetAxis("Mouse ScrollWheel");
    if (Mathf.Abs(scroll) > 0.01f)
        currentGhost.transform.Rotate(Vector3.up, scroll * 100f);

    // --- Platzieren ---
    if (Input.GetMouseButtonDown(0))
        PlaceStructure();

    // --- Abbrechen ---
    if (Input.GetKeyDown(KeyCode.Escape))
        CancelPlacement();
}


    // sucht Sockets in der Nähe und richtet Ghost aus
    private void TrySnapToNearbySockets()
    {
        lastSnapSocket = null;

        if (currentGhost == null || currentDef == null) return;

        BuildSocket[] allSockets = FindObjectsByType<BuildSocket>(FindObjectsSortMode.None);

        float closestDist = float.MaxValue;
        Transform bestSocket = null;

        foreach (var socket in allSockets)
        {
            if (!socket.Allows(currentDef.structureType))
                continue;

            float dist = Vector3.Distance(socket.transform.position, currentGhost.transform.position);
            if (dist < socket.snapRange && dist < closestDist)
            {
                closestDist = dist;
                bestSocket = socket.transform;
            }
        }

        if (bestSocket != null)
        {
            currentGhost.transform.position = bestSocket.position;
            currentGhost.transform.rotation = bestSocket.rotation;
            lastSnapSocket = bestSocket;
        }
    }

    // **Stabilitätsregel**
    private bool HasValidSupport()
    {
        // Foundations dürfen immer
        if (currentDef.structureType == StructureType.Foundation)
            return true;

        // 🔹 Deployables: dürfen nur auf BuildSurface (Foundation oder Ceiling)
        if (currentDef.structureType == StructureType.Deployable)
        {
            Vector3 origin = currentGhost.transform.position + Vector3.up * 0.25f;

            // Ray nach unten auf Layer BuildSurface
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 2f, buildSurfaceMask, QueryTriggerInteraction.Ignore))
            {
                // Gültiger Untergrund
                return true;
            }

            return false;
        }

        // Alle anderen (Wall, Ceiling, etc.) brauchen einen gültigen Socket
        return lastSnapSocket != null;
    }

    // ------------------- Platzierung -------------------

    public void StartPlacement(StructureDefinition def, int slotIndex)
    {
        CancelPlacement();

        if (def == null || def.previewPrefab == null || def.prefab == null)
        {
            Debug.LogWarning("⚠️ StructureDefinition benötigt Prefab und PreviewPrefab.");
            return;
        }

        if (radialInventory == null)
        {
            Debug.LogWarning("⚠️ Kein RadialInventory am BuildingPlacer zugewiesen.");
            return;
        }

        currentDef = def;
        currentSlotIndex = slotIndex;
        IsPlacing = true;

        currentGhost = Instantiate(def.previewPrefab);
        currentGhost.layer = LayerMask.NameToLayer("Ignore Raycast");

        foreach (var col in currentGhost.GetComponentsInChildren<Collider>())
            col.enabled = false;

        ghostRenderers = currentGhost.GetComponentsInChildren<Renderer>();
        // anfänglich halbtransparent
        SetGhostTint(new Color(1f, 1f, 1f, 0.4f));

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        lastSnapSocket = null;
        hasValidSupport = false;

        Debug.Log($"👻 Preview gestartet: {def.name}");
    }

    private void PlaceStructure()
{
    if (!IsPlacing || currentDef == null || currentGhost == null || radialInventory == null) return;
    if (currentSlotIndex < 0 || currentSlotIndex >= radialInventory.slots.Length)
    {
        Debug.LogWarning("❌ Ungültiger SlotIndex beim Platzieren – Abbruch.");
        CancelPlacement();
        return;
    }

    var slot = radialInventory.slots[currentSlotIndex];
    if (slot == null || slot.def == null || slot.IsEmpty)
    {
        Debug.Log("⚠️ Slot leer oder ungültig – Platzierung beendet.");
        CancelPlacement();
        return;
    }

    // --- Deployable-Untergrund-Check ---
    if (currentDef.structureType == StructureType.Deployable)
    {
        if (!CheckDeployableSupport(currentGhost.transform.position))
        {
            Debug.Log("❌ Kein gültiger Untergrund (nur Foundation/Ceiling erlaubt).");
            return;
        }

        // --- Überschneidung mit anderen Strukturen prüfen ---
        Bounds bounds = GetGhostBounds(currentGhost);
        float radius = Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.85f;
        Vector3 center = bounds.center;

        Collider[] hits = Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore);
        bool blocked = false;

        foreach (var hit in hits)
        {
            if (hit.transform == currentGhost.transform) continue;
            var ps = hit.GetComponent<PlacedStructure>();
            if (ps == null) continue;

            // Foundations/Ceilings sind erlaubt
            if (ps.structureType == StructureType.Foundation || ps.structureType == StructureType.Ceiling)
                continue;

            blocked = true;
            break;
        }

        if (blocked)
        {
            Debug.Log("❌ Platz blockiert – Objekt würde mit anderen Strukturen kollidieren!");
            return;
        }
    }
    else
    {
        // Normale Strukturen: Stabilität prüfen
        if (!hasValidSupport)
        {
            Debug.Log("❌ Keine stabile Verbindung – Platzierung verweigert.");
            return;
        }
    }

    // --- Platzieren ---
    Vector3 pos = currentGhost.transform.position;
    Quaternion rot = currentGhost.transform.rotation;

    var placed = Instantiate(currentDef.prefab, pos, rot, placedParent);

    // Collider aktivieren
    foreach (var col in placed.GetComponentsInChildren<Collider>())
        col.enabled = true;

    // Deployables auf Default-Layer setzen für volle Physik
    if (currentDef.structureType == StructureType.Deployable)
    {
        placed.layer = LayerMask.NameToLayer("Default");
        foreach (Transform child in placed.transform)
            child.gameObject.layer = LayerMask.NameToLayer("Default");
    }

    radialInventory.Consume(currentSlotIndex, 1);

    if (slot.IsEmpty)
    {
        Debug.Log("🧱 Letzte Struktur platziert – Baumodus beendet.");
        CancelPlacement();
    }
    else
    {
        Debug.Log($"✅ Struktur platziert – verbleibend: {slot.count}");
    }
}

// --- Unterstützungscheck für Deployables ---
private bool CheckDeployableSupport(Vector3 pos)
{
    // leicht über Position starten, um sicher Terrain zu treffen
    Vector3 origin = pos + Vector3.up * 0.25f;
    if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1.0f, ~0))
    {
        var ps = hit.collider.GetComponent<PlacedStructure>();
        if (ps != null &&
            (ps.structureType == StructureType.Foundation ||
             ps.structureType == StructureType.Ceiling))
        {
            return true;
        }
    }
    return false;
}

// --- Bounds-Ermittlung ---
private Bounds GetGhostBounds(GameObject obj)
{
    Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
    if (renderers.Length == 0)
        return new Bounds(obj.transform.position, Vector3.one * 0.5f);

    Bounds b = renderers[0].bounds;
    for (int i = 1; i < renderers.Length; i++)
        b.Encapsulate(renderers[i].bounds);
    return b;
}




    public void CancelPlacement()
    {
        if (!IsPlacing && currentGhost == null) return;

        if (currentGhost != null)
        {
            Destroy(currentGhost);
            currentGhost = null;
        }

        currentDef = null;
        currentSlotIndex = -1;
        IsPlacing = false;

        lastSnapSocket = null;
        hasValidSupport = false;
        ghostRenderers = null;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        Debug.Log("🚫 Platzierungsmodus beendet.");
    }

    private void OnDisable()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void SetGhostTint(Color c)
    {
        if (ghostRenderers == null) return;
        foreach (var rend in ghostRenderers)
        {
            foreach (var mat in rend.materials)
            {
                // nur alpha/farbe ändern – Shader muss Farbe unterstützen
                var col = mat.color;
                col.r = c.r; col.g = c.g; col.b = c.b; col.a = c.a;
                mat.color = col;
            }
        }
    }
}
