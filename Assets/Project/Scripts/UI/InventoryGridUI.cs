using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InventoryGridUI : MonoBehaviour
{
    public enum GridType { Auto, Player, Container }

    [Header("UI Referenzen")]
    public Transform inventoryParent;
    public GameObject slotPrefab;
    public RawImage dragIcon;

    [Header("Einstellungen")]
    public GridType gridType = GridType.Auto;

    private readonly List<SlotUI> inventorySlots = new();
    private Inventory inventory;

    private void OnEnable()
    {
        if (inventory != null)
        {
            inventory.OnInventoryChanged -= RefreshUI;
            inventory.OnInventoryChanged += RefreshUI;
            RefreshUI(inventory.items);
        }
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= RefreshUI;
    }

    public void SetInventory(Inventory newInventory)
    {
        if (newInventory == null)
        {
            Debug.LogWarning("⚠️ InventoryGridUI → SetInventory() wurde mit NULL aufgerufen.");
            return;
        }

        if (inventory != null)
            inventory.OnInventoryChanged -= RefreshUI;

        inventory = newInventory;

        Debug.Log($"🔄 SetInventory → Neues Inventory gesetzt: {inventory.name} ({inventory.maxSlots} Slots)");

        ClearSlots();
        EnsureInventoryHasEnoughSlots();
        GenerateSlots();

        inventory.OnInventoryChanged += RefreshUI;
        RefreshUI(inventory.items);
    }

    private void EnsureInventoryHasEnoughSlots()
    {
        int required = UseHotbarOffset() ? 8 + inventory.maxSlots : inventory.maxSlots;

        while (inventory.items.Count < required)
            inventory.items.Add(null);
    }

    private void ClearSlots()
    {
        foreach (var slot in inventorySlots)
            Destroy(slot.gameObject);

        inventorySlots.Clear();
    }

    private void GenerateSlots()
    {
        if (slotPrefab == null || inventoryParent == null)
        {
            Debug.LogError("❌ InventoryGridUI → slotPrefab oder inventoryParent fehlt!");
            return;
        }

        bool useOffset = UseHotbarOffset();

        for (int i = 0; i < inventory.maxSlots; i++)
        {
            int slotIndex = useOffset ? i + 8 : i;
            SlotUI slot = SlotUIFactory.Create(
                slotPrefab,
                inventoryParent,
                slotIndex,
                inventory,
                dragIcon,
                inventory.items[slotIndex]);

            if (slot != null)
                inventorySlots.Add(slot);
        }

        Debug.Log($"✅ InventoryGridUI → {inventorySlots.Count} Slots generiert (Offset: {(useOffset ? 8 : 0)})");
    }

    private bool UseHotbarOffset()
    {
        return gridType == GridType.Player || (gridType == GridType.Auto && inventory.isPlayerInventory);
    }

    public void RefreshUI(List<ItemStack> inventoryItems)
    {
        if (inventoryItems == null || inventorySlots.Count == 0)
            return;

        SlotUIFactory.Refresh(inventorySlots, inventory);
    }

    public Inventory GetInventory() => inventory;
}
