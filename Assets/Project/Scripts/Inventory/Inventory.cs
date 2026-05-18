using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Inventory : MonoBehaviour, ISlotContainer
{
    [Header("Inventory Settings")]
    public int maxSlots = 30;

    [Tooltip("Start items are inserted from slot 8 for player inventories.")]
    public List<ItemStack> defaultStartItems = new();

    [HideInInspector]
    public List<ItemStack> items = new();

    [Tooltip("Marks this as the player inventory with hotbar slots.")]
    public bool isPlayerInventory = false;

    [Tooltip("Marks this as a container inventory, for example a chest.")]
    public bool isContainerInventory = false;

    public delegate void InventoryChanged(List<ItemStack> items);
    public event InventoryChanged OnInventoryChanged;

    private bool hasInitializedSlots;

    private void Start()
    {
        EnsureInitialized();
        NotifyChange();
    }

    public static Inventory FindPlayerInventory()
    {
        Inventory[] inventories = FindObjectsByType<Inventory>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        foreach (Inventory inventory in inventories)
        {
            if (inventory != null && inventory.isPlayerInventory)
                return inventory;
        }

        return inventories.Length > 0 ? inventories[0] : null;
    }

    public void NotifyChange()
    {
        EnsureInitialized();
        OnInventoryChanged?.Invoke(items);
    }

    public bool CanAddItem(Item item, int amount = 1, bool preferHotbar = false)
    {
        EnsureInitialized();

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
        EnsureInitialized();

        if (!CanAddItem(item, amount, preferHotbar))
        {
            Debug.LogWarning($"No inventory space in {name}.");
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

    public int GetAmountOf(Item item)
    {
        EnsureInitialized();
        return items.Where(i => i != null && i.item == item).Sum(i => i.amount);
    }

    public bool RemoveItem(Item item, int amount)
    {
        EnsureInitialized();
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

                amount -= stack.amount;
                items[i] = null;
                changed = true;
                if (amount <= 0)
                    break;
            }
        }

        if (changed)
            NotifyChange();

        return changed;
    }

    public bool HasItem(Item item)
    {
        EnsureInitialized();
        return items.Any(i => i != null && i.item == item && i.amount > 0);
    }

    public void ClearInventory()
    {
        EnsureInitialized();

        for (int i = 0; i < items.Count; i++)
            items[i] = null;

        NotifyChange();
    }

    public void MoveItem(int fromIndex, int toIndex)
    {
        EnsureInitialized();

        if (fromIndex < 0 || fromIndex >= items.Count ||
            toIndex < 0 || toIndex >= items.Count ||
            fromIndex == toIndex)
            return;

        var fromStack = items[fromIndex];
        var toStack = items[toIndex];

        if (fromStack == null)
            return;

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
        EnsureInitialized();
        return items.Any(stack =>
            stack != null &&
            stack.item != null &&
            stack.item.IsFoundOnlyBlueprint &&
            stack.item.unlocksRecipes != null &&
            stack.item.unlocksRecipes.Contains(recipe));
    }

    public Item FindBlueprintFor(Recipe recipe)
    {
        EnsureInitialized();
        return items
            .Where(stack =>
                stack != null &&
                stack.item != null &&
                stack.item.IsFoundOnlyBlueprint &&
                stack.item.unlocksRecipes != null &&
                stack.item.unlocksRecipes.Contains(recipe))
            .Select(stack => stack.item)
            .FirstOrDefault();
    }

    public ItemStack GetItemStack(int index)
    {
        EnsureInitialized();
        return index >= 0 && index < items.Count ? items[index] : null;
    }

    public void SetItemStack(int index, ItemStack stack)
    {
        EnsureInitialized();

        if (index >= 0 && index < items.Count)
        {
            items[index] = stack;
            NotifyChange();
        }
    }

    public void SortByNameAscending()
    {
        SortSlots((a, b) => string.Compare(GetItemDisplayName(a), GetItemDisplayName(b), System.StringComparison.OrdinalIgnoreCase));
    }

    public void SortByNameDescending()
    {
        SortSlots((a, b) => string.Compare(GetItemDisplayName(b), GetItemDisplayName(a), System.StringComparison.OrdinalIgnoreCase));
    }

    public void SortByWeight()
    {
        SortSlots((a, b) =>
        {
            int weightCompare = GetStackWeight(b).CompareTo(GetStackWeight(a));
            return weightCompare != 0
                ? weightCompare
                : string.Compare(GetItemDisplayName(a), GetItemDisplayName(b), System.StringComparison.OrdinalIgnoreCase);
        });
    }

    private void EnsureInitialized()
    {
        if (hasInitializedSlots)
            return;

        int totalSlots = isPlayerInventory ? 8 + maxSlots : maxSlots;
        if (items == null)
            items = new List<ItemStack>();

        if (items.Count != totalSlots)
        {
            var existingItems = items.Where(stack => stack?.item != null && stack.amount > 0).ToList();
            items = new List<ItemStack>(new ItemStack[totalSlots]);

            int index = isPlayerInventory ? 8 : 0;
            foreach (var stack in existingItems)
            {
                if (index >= items.Count)
                    break;

                items[index] = stack;
                index++;
            }
        }

        if (isPlayerInventory && defaultStartItems != null && defaultStartItems.Count > 0)
        {
            int index = 8;
            foreach (var stack in defaultStartItems)
            {
                if (stack?.item == null)
                    continue;

                while (index < items.Count && items[index] != null)
                    index++;

                if (index >= items.Count)
                    break;

                items[index] = new ItemStack(stack.item, stack.amount);
                index++;
            }
        }

        Debug.Log($"{gameObject.name} -> Inventory initialized with {items.Count} slots.");
        hasInitializedSlots = true;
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

    private void SortSlots(System.Comparison<ItemStack> comparison)
    {
        EnsureInitialized();

        int startIndex = isPlayerInventory ? Mathf.Min(8, items.Count) : 0;
        int slotCount = items.Count - startIndex;
        if (slotCount <= 1)
            return;

        List<ItemStack> sortedStacks = items
            .Skip(startIndex)
            .Where(stack => stack?.item != null && stack.amount > 0)
            .ToList();

        sortedStacks.Sort(comparison);

        for (int i = 0; i < slotCount; i++)
            items[startIndex + i] = i < sortedStacks.Count ? sortedStacks[i] : null;

        NotifyChange();
    }

    private string GetItemDisplayName(ItemStack stack)
    {
        if (stack?.item == null)
            return string.Empty;

        return !string.IsNullOrWhiteSpace(stack.item.itemName) ? stack.item.itemName : stack.item.name;
    }

    private float GetStackWeight(ItemStack stack)
    {
        return stack?.item != null ? Mathf.Max(0f, stack.item.weight) * Mathf.Max(1, stack.amount) : 0f;
    }
}
