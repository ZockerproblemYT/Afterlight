using UnityEngine;

public class RadialInventory : MonoBehaviour
{
    public const int SLOT_COUNT = 8;
    public RadialSlot[] slots = new RadialSlot[SLOT_COUNT];

    [Header("Referenzen")]
    public PlayerStats playerStats;
    public BuildingMenuUI buildingMenuUI;
    public BuildingPlacer buildingPlacer;

    [Header("Steuerung")]
    public KeyCode openMenuKey = KeyCode.B;
    public float deadZone = 0.3f;

    private int highlightedSlot = -1;
    private int activeSlot = -1;
    private bool menuOpen = false;

    private void Awake()
    {
        for (int i = 0; i < SLOT_COUNT; i++)
            if (slots[i] == null) slots[i] = new RadialSlot();
    }

    private void Update()
    {
        HandleMenu();
        HandleCancel();
        HandleSlotAutoEnd();
    }

    private void HandleMenu()
    {
        // Öffnen verhindern, wenn ein anderes UI offen ist
        if (Input.GetKeyDown(openMenuKey))
        {
            bool otherUIOpen = UIInteractionManager.Instance != null && UIInteractionManager.Instance.IsAnyPanelOpen();
            Debug.Log($"Versuche B‑Menü öffnen (RadialInventory) – anderes UI offen? {otherUIOpen}");

            if (!otherUIOpen)
            {
                OpenMenu();
            }
            else
            {
                Debug.Log("🚫 Radial-Menü blockiert – ein UI ist bereits offen.");
            }
        }

        if (menuOpen)
        {
            UpdateMenuSelection();

            if (Input.GetKeyUp(openMenuKey))
            {
                ConfirmSelection();
                CloseMenu();
            }
        }
    }

    private void HandleCancel()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CancelActivePlacement();
        }
    }

    private void HandleSlotAutoEnd()
    {
        if (activeSlot >= 0 &&
            (slots[activeSlot].IsEmpty || slots[activeSlot].def == null))
        {
            Debug.Log("🧱 Aktive Struktur leer – Platzierungsmodus beendet.");
            CancelActivePlacement();
        }
    }

    private void OpenMenu()
    {
        menuOpen = true;

        if (buildingMenuUI != null)
            buildingMenuUI.Show(true);

        highlightedSlot = -1;
    }

    private void CloseMenu()
    {
        menuOpen = false;

        if (buildingMenuUI != null)
            buildingMenuUI.Show(false);
    }

    private void UpdateMenuSelection()
    {
        if (buildingMenuUI == null) return;

        Vector2 mousePos = Input.mousePosition;
        Vector2 center = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Vector2 dir = (mousePos - center).normalized;

        if (dir.magnitude < deadZone)
        {
            buildingMenuUI.HighlightSlot(-1);
            highlightedSlot = -1;
            return;
        }

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        if (angle < 0) angle += 360f;

        int slotIndex = Mathf.FloorToInt((angle + 22.5f) / 45f) % SLOT_COUNT;

        if (slotIndex != highlightedSlot)
        {
            highlightedSlot = slotIndex;
            buildingMenuUI.HighlightSlot(slotIndex);
        }
    }

    private void ConfirmSelection()
    {
        if (highlightedSlot < 0 || highlightedSlot >= SLOT_COUNT) return;

        var slot = slots[highlightedSlot];
        if (slot == null || slot.def == null)
        {
            Debug.Log("❌ Leerer Slot – keine Struktur ausgewählt.");
            return;
        }

        activeSlot = highlightedSlot;

        if (buildingPlacer != null)
        {
            buildingPlacer.StartPlacement(slot.def, highlightedSlot);
            Debug.Log($"🏗️ Aktive Struktur: {slot.def.name} (Slot {highlightedSlot})");
        }
        else
        {
            Debug.LogWarning("⚠️ Kein BuildingPlacer zugewiesen!");
        }
    }

    public void CancelActivePlacement()
    {
        if (buildingPlacer != null && buildingPlacer.IsPlacing)
        {
            buildingPlacer.CancelPlacement();
        }

        activeSlot = -1;

        Debug.Log("🚫 Platzierungsmodus abgebrochen.");
    }

    public bool CanAddCrafted(StructureDefinition def)
    {
        if (def == null)
            return false;

        for (int i = 0; i < SLOT_COUNT; i++)
        {
            if (slots[i].def == def || slots[i].IsEmpty)
                return true;
        }

        return false;
    }

    public bool TryAddCrafted(StructureDefinition def, int amount, Item sourceItem)
    {
        if (def == null || amount <= 0)
            return false;

        for (int i = 0; i < SLOT_COUNT; i++)
        {
            if (slots[i].def == def)
            {
                slots[i].count += amount;
                UpdateWeight();
                RefreshUI();
                return true;
            }
        }

        for (int i = 0; i < SLOT_COUNT; i++)
        {
            if (slots[i].IsEmpty)
            {
                slots[i].def = def;
                slots[i].count = amount;
                slots[i].sourceItem = sourceItem;
                UpdateWeight();
                RefreshUI();
                return true;
            }
        }

        Debug.Log("❌ Kein freier Slot im BuildingMenu!");
        return false;
    }

    public bool Consume(int slotIndex, int amount = 1)
    {
        if (slotIndex < 0 || slotIndex >= SLOT_COUNT) return false;

        var s = slots[slotIndex];
        if (s.IsEmpty || s.count < amount) return false;

        s.count -= amount;
        if (s.count <= 0) s.Clear();

        UpdateWeight();
        RefreshUI();

        if (slotIndex == activeSlot && s.IsEmpty)
        {
            CancelActivePlacement();
        }

        return true;
    }

    public float ComputeTotalWeight()
    {
        float total = 0f;
        for (int i = 0; i < SLOT_COUNT; i++)
        {
            if (!slots[i].IsEmpty && slots[i].def != null)
                total += slots[i].count * slots[i].def.weightPerUnit;
        }
        return total;
    }

    public void UpdateWeight()
    {
        if (playerStats != null)
            playerStats.SetWeight(ComputeTotalWeight());
    }

    public void RefreshUI()
    {
        if (buildingMenuUI == null || buildingMenuUI.slotImages == null) return;

        for (int i = 0; i < SLOT_COUNT; i++)
        {
            var slot = slots[i];

            if (slot.IsEmpty || slot.def == null)
            {
                buildingMenuUI.slotImages[i].texture = null;
                continue;
            }

            Texture tex = null;
            if (slot.sourceItem != null && slot.sourceItem.iconMaterial != null)
                tex = slot.sourceItem.iconMaterial.mainTexture;

            buildingMenuUI.slotImages[i].texture = tex;
        }
    }
}
