using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HotbarUI : MonoBehaviour
{
    [Header("Hotbar Settings")]
    public GameObject hotbarSlotPrefab;
    public int slotCount = 8;
    public RawImage dragIcon;

    public event Action<int> OnSelectedSlotChanged;

    private readonly List<SlotUI> slots = new();

    public static HotbarUI Instance { get; private set; }

    private Inventory inventory;
    private int selectedIndex = -1;

    public int SelectedIndex => selectedIndex;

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
        if (IsSelectionBlocked())
            return;

        HandleNumberKeySelection();
        HandleMouseWheelSelection();
    }

    private void HandleNumberKeySelection()
    {
        for (int i = 0; i < slotCount; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                SelectSlot(i);
            }
        }
    }

    private void HandleMouseWheelSelection()
    {
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Approximately(scroll, 0f) || slots.Count == 0)
            return;

        int direction = scroll > 0f ? -1 : 1;
        int nextIndex = selectedIndex < 0 ? 0 : selectedIndex + direction;
        nextIndex = (nextIndex + slots.Count) % slots.Count;

        SelectSlot(nextIndex);
    }

    private bool IsSelectionBlocked()
    {
        bool panelOpen = UIInteractionManager.Instance != null && UIInteractionManager.Instance.IsAnyPanelOpen();
        bool cursorUIOpen = UICursorHandler.OpenUIPanelCount > 0 ||
                            (UICursorHandler.Instance != null && UICursorHandler.Instance.IsCursorActive);

        return panelOpen || cursorUIOpen;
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
            SlotUI slot = SlotUIFactory.Create(
                hotbarSlotPrefab,
                transform,
                i,
                inventory,
                dragIcon,
                inventory.items[i]);

            if (slot != null)
                slots.Add(slot);
        }
    }

    private void RefreshHotbarUI(List<ItemStack> items)
    {
        if (slots.Count == 0) return;

        SlotUIFactory.Refresh(slots, inventory);

        if (selectedIndex >= 0 && selectedIndex < slots.Count)
            OnSelectedSlotChanged?.Invoke(selectedIndex);
    }

    public void SetSlot(int index, ItemStack stack)
    {
        if (index >= 0 && index < slots.Count)
        {
            inventory.items[index] = stack;
            slots[index].SetStack(stack);

            if (index == selectedIndex)
                OnSelectedSlotChanged?.Invoke(selectedIndex);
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

    public void SelectSlot(int index)
    {
        if (index < 0 || index >= slots.Count)
            return;

        if (selectedIndex == index)
            return;

        selectedIndex = index;

        for (int i = 0; i < slots.Count; i++)
            slots[i].SetSelected(i == selectedIndex);

        OnSelectedSlotChanged?.Invoke(selectedIndex);
    }
}
