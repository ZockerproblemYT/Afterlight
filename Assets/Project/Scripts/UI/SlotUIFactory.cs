using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class SlotUIFactory
{
    public static SlotUI Create(GameObject prefab, Transform parent, int slotIndex, ISlotContainer container, RawImage dragIcon = null, ItemStack initialStack = null, string name = null)
    {
        if (prefab == null || parent == null)
            return null;

        GameObject slotObject = Object.Instantiate(prefab, parent);
        if (!string.IsNullOrEmpty(name))
            slotObject.name = name;

        SlotUI slot = slotObject.GetComponent<SlotUI>();
        if (slot == null)
        {
            Debug.LogError($"❌ Slot prefab '{prefab.name}' enthält keine SlotUI-Komponente.");
            Object.Destroy(slotObject);
            return null;
        }

        Bind(slot, slotIndex, container, dragIcon, initialStack);
        return slot;
    }

    public static void Bind(SlotUI slot, int slotIndex, ISlotContainer container, RawImage dragIcon = null, ItemStack initialStack = null)
    {
        if (slot == null)
            return;

        slot.slotIndex = slotIndex;
        slot.slotContainer = container;
        slot.dragIcon = dragIcon;
        slot.SetStackSilently(initialStack ?? container?.GetItemStack(slotIndex));
    }

    public static void Refresh(IEnumerable<SlotUI> slots, ISlotContainer container)
    {
        if (slots == null)
            return;

        foreach (var slot in slots)
        {
            if (slot == null)
                continue;

            slot.SetStackSilently(container?.GetItemStack(slot.slotIndex));
        }
    }

    public static void SetDragIcon(IEnumerable<SlotUI> slots, RawImage dragIcon)
    {
        if (slots == null)
            return;

        foreach (var slot in slots)
        {
            if (slot != null)
                slot.dragIcon = dragIcon;
        }
    }
}
