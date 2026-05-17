using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class Inventory : MonoBehaviour, ISlotContainer
{
    [Header("📦 Inventar Einstellungen")]
    public int maxSlots = 30;

    [Tooltip("Start-Items (werden automatisch ab Slot 8 eingefügt)")]
    public List<ItemStack> defaultStartItems = new();

    [HideInInspector]
    public List<ItemStack> items = new();

    [Tooltip("Gibt an, ob dies das Spieler-Inventar ist (Hotbar + Start-Items)")]
    public bool isPlayerInventory = false;

    [Tooltip("Gibt an, ob dies ein Container (z. B. Kiste) ist.")]
    public bool isContainerInventory = false;

    public delegate void InventoryChanged(List<ItemStack> items);
    public event InventoryChanged OnInventoryChanged;

    private void Start()
    {
        int totalSlots = isPlayerInventory ? 8 + maxSlots : maxSlots;
        items = new List<ItemStack>(new ItemStack[totalSlots]);

        if (isPlayerInventory && defaultStartItems != null && defaultStartItems.Count > 0)
        {
            int index = 8;
            foreach (var stack in defaultStartItems)
            {
                if (stack?.item != null && index < totalSlots)
                {
                    items[index] = new ItemStack(stack.item, stack.amount);
                    index++;
                }
            }
        }

        Debug.Log($"{gameObject.name} → Inventory initialisiert mit {items.Count} Slots.");
        NotifyChange();
    }

    public void NotifyChange() => OnInventoryChanged?.Invoke(items);

    public bool CanAddItem(Item item, int amount = 1, bool preferHotbar = false)
    {
        if (item == null || amount <= 0)
            return false;

        int maxStack = Mathf.Max(1, item.maxStack);
        int remaining = amount;
        var ranges = GetSlotRanges(preferHotbar);

        foreach (var (start, end) in ranges)
        {
            for (int i = start; i < end; i++)
            {
                if (items[i] != null && items[i].item == item && items[i].amount < maxStack)
                    remaining -= Mathf.Min(maxStack - items[i].amount, remaining);

                if (remaining <= 0)
                    return true;
            }
        }

        foreach (var (start, end) in ranges)
        {
            for (int i = start; i < end; i++)
            {
                if (items[i] == null)
                    remaining -= Mathf.Min(maxStack, remaining);

                if (remaining <= 0)
                    return true;
            }
        }

        return false;
    }

    public bool AddItem(Item item, int amount = 1, bool preferHotbar = false)
    {
        if (!CanAddItem(item, amount, preferHotbar))
        {
            Debug.LogWarning($"❌ Kein Platz im Inventar ({name}).");
            return false;
        }

        int maxStack = Mathf.Max(1, item.maxStack);
        int remaining = amount;
        var ranges = GetSlotRanges(preferHotbar);

        foreach (var (start, end) in ranges)
        {
            for (int i = start; i < end; i++)
            {
                if (items[i] == null || items[i].item != item || items[i].amount >= maxStack)
                    continue;

                int toAdd = Mathf.Min(maxStack - items[i].amount, remaining);
                items[i].amount += toAdd;
                remaining -= toAdd;

                if (remaining <= 0)
                {
                    NotifyChange();
                    return true;
                }
            }
        }

        foreach (var (start, end) in ranges)
        {
            for (int i = start; i < end; i++)
            {
                if (items[i] != null)
                    continue;

                int toAdd = Mathf.Min(maxStack, remaining);
                items[i] = new ItemStack(item, toAdd);
                remaining -= toAdd;

                if (remaining <= 0)
                {
                    NotifyChange();
                    return true;
                }
            }
        }

        return false;
    }

    private List<(int, int)> GetSlotRanges(bool preferHotbar)
    {
        if (!isPlayerInventory)
            return new List<(int, int)> { (0, items.Count) };

        int hotbarEnd = Mathf.Min(8, items.Count);
        var hotbarRange = (0, hotbarEnd);
        var inventoryRange = (hotbarEnd, items.Count);

        return preferHotbar
            ? new List<(int, int)> { hotbarRange, inventoryRange }
            : new List<(int, int)> { inventoryRange, hotbarRange };
    }

    public int GetAmountOf(Item item) =>
        items.Where(i => i != null && i.item == item).Sum(i => i.amount);

    public bool RemoveItem(Item item, int amount)
    {
        bool changed = false;

        for (int i = 0; i < items.Count; i++)
        {
            var stack = items[i];
            if (stack != null && stack.item == item)
            {
                if (stack.amount > amount)
                {
                    stack.amount -= amount;
                    changed = true;
                    break;
                }
                else
                {
                    amount -= stack.amount;
                    items[i] = null;
                    changed = true;
                    if (amount <= 0)
                        break;
                }
            }
        }

        if (changed)
            NotifyChange();

        return changed;
    }

    public bool HasItem(Item item) =>
        items.Any(i => i != null && i.item == item && i.amount > 0);

    public void ClearInventory()
    {
        for (int i = 0; i < items.Count; i++)
            items[i] = null;

        NotifyChange();
    }

    public void MoveItem(int fromIndex, int toIndex)
    {
        if (fromIndex < 0 || fromIndex >= items.Count ||
            toIndex < 0 || toIndex >= items.Count ||
            fromIndex == toIndex)
            return;

        var fromStack = items[fromIndex];
        var toStack = items[toIndex];

        if (fromStack == null) return;

        if (toStack != null && fromStack.item == toStack.item && fromStack.item.maxStack > 1)
        {
            int space = toStack.item.maxStack - toStack.amount;
            int move = Mathf.Min(space, fromStack.amount);

            toStack.amount += move;
            fromStack.amount -= move;

            if (fromStack.amount <= 0)
                items[fromIndex] = null;
        }
        else
        {
            items[fromIndex] = toStack;
            items[toIndex] = fromStack;
        }

        NotifyChange();
    }

    public bool HasTemporaryBlueprint(Recipe recipe)
    {
        return items.Any(stack =>
            stack != null &&
            stack.item != null &&
            stack.item.itemType == ItemType.Blueprint &&
            stack.item.unlocksRecipes != null &&
            stack.item.unlocksRecipes.Contains(recipe) &&
            !stack.item.isEngram);
    }

    public Item FindBlueprintFor(Recipe recipe)
    {
        return items
            .Where(stack =>
                stack != null &&
                stack.item != null &&
                stack.item.itemType == ItemType.Blueprint &&
                stack.item.unlocksRecipes != null &&
                stack.item.unlocksRecipes.Contains(recipe) &&
                !stack.item.isEngram)
            .Select(stack => stack.item)
            .FirstOrDefault();
    }

    // 📦 Für SlotUI-Zugriff (ISlotContainer)
    public ItemStack GetItemStack(int index) => index >= 0 && index < items.Count ? items[index] : null;

    public void SetItemStack(int index, ItemStack stack)
    {
        if (index >= 0 && index < items.Count)
        {
            items[index] = stack;
            NotifyChange();
        }
    }
}
