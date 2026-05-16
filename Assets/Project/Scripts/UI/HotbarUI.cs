using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HotbarUI : MonoBehaviour
{
    [Header("Hotbar Settings")]
    public GameObject hotbarSlotPrefab;
    public int slotCount = 8;
    public RawImage dragIcon;

    private readonly List<SlotUI> slots = new();

    public static HotbarUI Instance { get; private set; }

    private Inventory inventory;
    private int selectedIndex = -1;

    private void Awake()
    {
        Instance = this;

        inventory = FindAnyObjectByType<Inventory>();

        if (inventory == null)
        {
            Debug.LogWarning("⚠️ Kein Inventory gefunden beim HotbarUI Awake!");
            return;
        }

        GenerateSlots();
    }

    private void OnEnable()
    {
        if (inventory != null)
        {
            inventory.OnInventoryChanged -= RefreshHotbarUI;
            inventory.OnInventoryChanged += RefreshHotbarUI;
            RefreshHotbarUI(inventory.items);
        }
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= RefreshHotbarUI;
    }

    private void Update()
    {
        for (int i = 0; i < slotCount; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                SelectSlot(i);
            }
        }
    }

    private void GenerateSlots()
    {
        if (hotbarSlotPrefab == null)
        {
            Debug.LogError("❌ HotbarUI: Kein Slot-Prefab zugewiesen!");
            return;
        }

        while (inventory.items.Count < slotCount)
            inventory.items.Add(null);

        for (int i = 0; i < slotCount; i++)
        {
            GameObject obj = Instantiate(hotbarSlotPrefab, transform);
            SlotUI slot = obj.GetComponent<SlotUI>();

            slot.slotIndex = i;
            slot.slotContainer = inventory;
            slot.dragIcon = dragIcon;

            slots.Add(slot);
        }
    }

    private void RefreshHotbarUI(List<ItemStack> items)
    {
        if (slots.Count == 0) return;

        for (int i = 0; i < slots.Count; i++)
        {
            ItemStack stack = (i < items.Count) ? items[i] : null;
            slots[i].SetStackSilently(stack);
        }
    }

    public void SetSlot(int index, ItemStack stack)
    {
        if (index >= 0 && index < slots.Count)
        {
            inventory.items[index] = stack;
            slots[index].SetStack(stack);
        }
    }

    public void HighlightSlot(int index)
    {
        for (int i = 0; i < slots.Count; i++)
            slots[i].OnPointerExit(null);

        if (index >= 0 && index < slots.Count)
            slots[index].OnPointerEnter(null);
    }

    public SlotUI GetSlot(int index)
    {
        return index >= 0 && index < slots.Count ? slots[index] : null;
    }

    private void SelectSlot(int index)
    {
        selectedIndex = index;

        for (int i = 0; i < slots.Count; i++)
            slots[i].SetSelected(i == selectedIndex);
    }
}
