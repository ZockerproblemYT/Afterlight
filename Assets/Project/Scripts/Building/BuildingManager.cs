using UnityEngine;

public class BuildingManager : MonoBehaviour
{
    [Header("References")]
    public BuildingMenuUI buildingMenu;
    public RadialInventory radialInventory;
    public BuildingPlacer buildingPlacer;
    public PlayerStats playerStats;

    private int selectedSlot = -1;
    private StructureDefinition selectedDef;
    private bool isMenuOpen = false;

    void Update()
    {
        HandleMenu();
        HandleCancel();
    }

    private void HandleMenu()
    {
        // Öffnen blockieren, wenn ein anderes UI aktiv ist oder das Menü bereits offen ist
        if (Input.GetKeyDown(KeyCode.B))
        {
            bool otherUIOpen = UIInteractionManager.Instance != null && UIInteractionManager.Instance.IsAnyPanelOpen();
            bool alreadyOpen = buildingMenu != null && buildingMenu.IsOpen;

            Debug.Log($"Versuche B‑Menü öffnen – anderes UI offen? {otherUIOpen}, Menü schon offen? {alreadyOpen}");

            if (!otherUIOpen && !alreadyOpen && buildingMenu != null)
            {
                buildingMenu.Open();
                isMenuOpen = true;
                Debug.Log("📂 B‑Menü geöffnet.");
            }
            else
            {
                Debug.Log("🚫 B‑Menü blockiert – ein UI ist bereits offen oder Menü ist schon geöffnet.");
            }
        }

        // Highlight im geöffneten Menü aktualisieren
        if (Input.GetKey(KeyCode.B) && isMenuOpen && buildingMenu != null)
        {
            buildingMenu.UpdateHighlight();
        }

        // Auswahl bestätigen und Menü schließen
        if (Input.GetKeyUp(KeyCode.B) && isMenuOpen && buildingMenu != null)
        {
            int index = buildingMenu.highlightedIndex;
            buildingMenu.Close();
            isMenuOpen = false;

            Debug.Log($"🔎 Highlighted Slot Index: {index}");

            if (index >= 0 && index < RadialInventory.SLOT_COUNT && radialInventory != null)
            {
                var slot = radialInventory.slots[index];
                if (!slot.IsEmpty && slot.def != null)
                {
                    Debug.Log($"✅ Gültiger Slot gewählt: {slot.def.name}");
                    SelectSlot(index, slot.def);
                }
                else
                {
                    Debug.Log("📭 Leerer Slot gewählt – Platzierung abgebrochen.");
                    CancelPlacement();
                }
            }
            else
            {
                Debug.Log("⚠️ Ungültiger Slot‑Index – kein Platzieren.");
                CancelPlacement();
            }
        }
    }

    private void HandleCancel()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CancelPlacement();
        }

        if (selectedSlot >= 0 &&
            radialInventory != null &&
            selectedSlot < radialInventory.slots.Length &&
            buildingPlacer != null &&
            buildingPlacer.IsPlacing &&
            radialInventory.slots[selectedSlot].IsEmpty)
        {
            CancelPlacement();
        }
    }

    private void SelectSlot(int index, StructureDefinition def)
    {
        selectedSlot = index;
        selectedDef = def;

        if (buildingPlacer == null)
        {
            Debug.LogError("❌ Kein BuildingPlacer zugewiesen!");
            return;
        }

        buildingPlacer.StartPlacement(def, index);
        Debug.Log($"🏗️ Baumodus aktiviert: {def.name}");
    }

    public void CancelPlacement()
    {
        if (buildingPlacer != null && buildingPlacer.IsPlacing)
        {
            buildingPlacer.CancelPlacement();
        }

        selectedSlot = -1;
        selectedDef = null;
        isMenuOpen = false;

        Debug.Log("🚫 Baumodus beendet.");
    }
}
