using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;

public class Furnace : MonoBehaviour, ISlotContainer
{
    [Header("🔥 Furnace Slots")]
    private const int FuelSlotCount = 3;
    private const int ProcessSlotCount = 9;

    public List<ItemStack> fuelSlots = new(new ItemStack[FuelSlotCount]);
    public List<ItemStack> processSlots = new(new ItemStack[ProcessSlotCount]);

    [Header("📦 Bekannte Furnace‑Rezepte")]
    public List<Recipe> furnaceRecipes;

    [Header("⚙️ Verarbeitungseinstellungen")]
    public float processingTime = 5f;
    private float currentTimer = 0f;

    private FurnaceUI boundUI;
    private bool isProcessing = false;
    private string saveKey;

    private void Awake()
    {
        CleanSlots(fuelSlots);
        CleanSlots(processSlots);

        saveKey = $"Furnace_{transform.position.x}_{transform.position.y}_{transform.position.z}";
        LoadState();
    }

    private void Update()
    {
        if (isProcessing)
            ProcessTick(Time.deltaTime);
    }

    public void RegisterUI(FurnaceUI ui) => boundUI = ui;

    private void ProcessTick(float deltaTime)
    {
        if (!HasFuel())
        {
            Debug.Log("⛔ Kein Brennstoff mehr – Schmelzen gestoppt.");
            isProcessing = false;
            return;
        }

        currentTimer += deltaTime;

        if (currentTimer >= processingTime)
        {
            if (!TryProcessItem())
                isProcessing = false;

            currentTimer = 0f;
        }
    }

    private bool HasFuel() =>
        fuelSlots.Any(s => s != null && s.item != null && s.item.isFuel && s.amount > 0);

    private void ConsumeFuel()
    {
        for (int i = 0; i < fuelSlots.Count; i++)
        {
            var stack = fuelSlots[i];
            if (stack != null && stack.item != null && stack.item.isFuel && stack.amount > 0)
            {
                stack.amount--;
                if (stack.amount <= 0)
                    fuelSlots[i] = null;
                break;
            }
        }
    }

    private bool TryProcessItem()
    {
        if (!TryFindProcessableItem(out var recipe, out var ingredient, out int inputSlotIndex, out string failureReason))
        {
            Debug.LogWarning($"⚠️ Furnace-Verarbeitung gestoppt: {failureReason}");
            return false;
        }

        var input = processSlots[inputSlotIndex];
        input.amount -= ingredient.amount;
        if (input.amount <= 0)
            processSlots[inputSlotIndex] = null;

        if (!TryAddToOutput(recipe.outputItem, recipe.outputAmount))
        {
            Debug.LogWarning("⚠️ Kein Platz im Output‑Slot, obwohl vorher Platz geprüft wurde. Verarbeitung gestoppt.");
            input.amount += ingredient.amount;
            processSlots[inputSlotIndex] = input;
            return false;
        }

        ConsumeFuel();
        NotifyChange();
        Debug.Log($"🔥 ProcessSlot: {GetItemName(ingredient.item)} → {GetItemName(recipe.outputItem)}");
        return true;
    }

    private bool TryFindProcessableItem(out Recipe recipe, out Recipe.Ingredient ingredient, out int inputSlotIndex, out string failureReason)
    {
        recipe = null;
        ingredient = null;
        inputSlotIndex = -1;
        failureReason = string.Empty;

        if (furnaceRecipes == null || furnaceRecipes.Count == 0)
        {
            failureReason = "keine Furnace-Rezepte zugewiesen";
            return false;
        }

        bool foundInputWithoutOutputSpace = false;
        bool foundInputWithInsufficientAmount = false;
        string insufficientInputName = string.Empty;
        int insufficientRequiredAmount = 0;
        int insufficientAvailableAmount = 0;

        foreach (var candidateRecipe in furnaceRecipes.Where(r => r != null && r.craftingStation == CraftingStation.Furnace))
        {
            if (candidateRecipe.ingredients == null || candidateRecipe.ingredients.Length == 0)
                continue;

            var candidateIngredient = candidateRecipe.ingredients[0];
            if (candidateIngredient?.item == null || candidateIngredient.amount <= 0 || candidateRecipe.outputItem == null || candidateRecipe.outputAmount <= 0)
                continue;

            for (int i = 0; i < processSlots.Count; i++)
            {
                var input = processSlots[i];
                if (input == null || input.item == null || !ItemsMatch(input.item, candidateIngredient.item))
                    continue;

                if (input.amount < candidateIngredient.amount)
                {
                    foundInputWithInsufficientAmount = true;
                    insufficientInputName = GetItemName(input.item);
                    insufficientRequiredAmount = candidateIngredient.amount;
                    insufficientAvailableAmount = input.amount;
                    continue;
                }

                if (!CanAddOutputAfterConsuming(i, candidateIngredient.amount, candidateRecipe.outputItem, candidateRecipe.outputAmount))
                {
                    foundInputWithoutOutputSpace = true;
                    continue;
                }

                recipe = candidateRecipe;
                ingredient = candidateIngredient;
                inputSlotIndex = i;
                return true;
            }
        }

        if (foundInputWithInsufficientAmount)
        {
            failureReason = $"zu wenig {insufficientInputName} im Process-Slot ({insufficientAvailableAmount}/{insufficientRequiredAmount})";
            return false;
        }

        failureReason = foundInputWithoutOutputSpace
            ? "kein Platz für das verarbeitete Item"
            : "kein passendes Item im Process-Slot";
        return false;
    }

    private bool CanAddOutputAfterConsuming(int inputSlotIndex, int consumedInputAmount, Item outputItem, int outputAmount)
    {
        int remaining = outputAmount;

        for (int i = 0; i < processSlots.Count; i++)
        {
            var slot = processSlots[i];
            if (slot == null || slot.item == null || !ItemsMatch(slot.item, outputItem))
                continue;

            int slotAmountAfterInputConsumption = i == inputSlotIndex
                ? Mathf.Max(0, slot.amount - consumedInputAmount)
                : slot.amount;

            int space = Mathf.Max(0, outputItem.maxStack - slotAmountAfterInputConsumption);
            remaining -= space;

            if (remaining <= 0)
                return true;
        }

        for (int i = 0; i < processSlots.Count; i++)
        {
            var slot = processSlots[i];
            bool slotWillBeEmpty = slot == null || slot.item == null || (i == inputSlotIndex && slot.amount <= consumedInputAmount);
            if (!slotWillBeEmpty)
                continue;

            remaining -= Mathf.Max(1, outputItem.maxStack);
            if (remaining <= 0)
                return true;
        }

        return false;
    }

    private bool TryAddToOutput(Item outputItem, int amount)
    {
        if (outputItem == null || amount <= 0)
            return false;

        int remaining = amount;
        int maxStack = Mathf.Max(1, outputItem.maxStack);

        // zuerst in vorhandene Stacks legen
        foreach (var slot in processSlots)
        {
            if (slot == null || slot.item == null || !ItemsMatch(slot.item, outputItem) || slot.amount >= maxStack)
                continue;

            int toAdd = Mathf.Min(maxStack - slot.amount, remaining);
            slot.amount += toAdd;
            remaining -= toAdd;

            if (remaining <= 0)
                return true;
        }

        // sonst freie Slots suchen
        for (int i = 0; i < processSlots.Count; i++)
        {
            if (processSlots[i] != null)
                continue;

            int toAdd = Mathf.Min(maxStack, remaining);
            processSlots[i] = new ItemStack(outputItem, toAdd);
            remaining -= toAdd;

            if (remaining <= 0)
                return true;
        }

        return false;
    }

    public ItemStack GetItemStack(int index)
    {
        if (index < 0)
        {
            Debug.LogWarning($"[Furnace] Ungültiger Index: {index}");
            return null;
        }

        return index < fuelSlots.Count
            ? fuelSlots[index]
            : processSlots.ElementAtOrDefault(index - fuelSlots.Count);
    }

    public void SetItemStack(int index, ItemStack stack)
    {
        if (index < 0)
        {
            Debug.LogWarning($"[Furnace] ❌ Ungültiger Index {index}");
            return;
        }

        stack = (stack == null || stack.item == null || stack.amount <= 0) ? null : stack;

        if (index < fuelSlots.Count)
        {
            if (stack != null && !stack.item.isFuel && TryMoveToProcessSlots(stack))
            {
                Debug.Log($"[Furnace] ↪️ {GetItemName(stack.item)} ist kein Brennstoff und wurde in einen Process-Slot gelegt.");
            }
            else
            {
                fuelSlots[index] = stack;
            }
        }
        else
        {
            int adj = index - fuelSlots.Count;
            if (adj < processSlots.Count)
                processSlots[adj] = stack;
            else
                Debug.LogWarning($"[Furnace] ❌ Index {index} außerhalb der Slotbereiche.");
        }

        Debug.Log($"[Furnace] ✅ SetItemStack {index}: {(stack?.item?.itemName ?? "null")} x{(stack?.amount ?? 0)}");
        NotifyChange();
    }

    public void NotifyChange()
    {
        boundUI?.UpdateUI();
        SaveState();
    }

    private void CleanSlots(List<ItemStack> slots)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i]?.item == null) slots[i] = null;
        }
    }

    public void ManualProcess()
    {
        if (isProcessing)
        {
            Debug.Log("⏸️ Furnace läuft bereits.");
            return;
        }

        if (!HasFuel())
        {
            Debug.Log("❌ Kein Brennstoff vorhanden – Furnace kann nicht gestartet werden.");
            return;
        }

        MoveNonFuelOutOfFuelSlots();

        if (!TryFindProcessableItem(out _, out _, out _, out string failureReason))
        {
            Debug.Log($"❌ Furnace kann nicht gestartet werden: {failureReason}.");
            return;
        }

        currentTimer = 0f;
        Debug.Log("🔥 Furnace gestartet!");
        isProcessing = true;
    }

    private bool TryMoveToProcessSlots(ItemStack stack)
    {
        if (stack == null || stack.item == null || stack.amount <= 0)
            return true;

        int remaining = stack.amount;
        int maxStack = Mathf.Max(1, stack.item.maxStack);

        foreach (var processStack in processSlots)
        {
            if (processStack == null || processStack.item == null || !ItemsMatch(processStack.item, stack.item) || processStack.amount >= maxStack)
                continue;

            int toAdd = Mathf.Min(maxStack - processStack.amount, remaining);
            processStack.amount += toAdd;
            remaining -= toAdd;

            if (remaining <= 0)
                return true;
        }

        for (int i = 0; i < processSlots.Count; i++)
        {
            if (processSlots[i] != null)
                continue;

            int toAdd = Mathf.Min(maxStack, remaining);
            processSlots[i] = new ItemStack(stack.item, toAdd);
            remaining -= toAdd;

            if (remaining <= 0)
                return true;
        }

        stack.amount = remaining;
        return false;
    }

    private void MoveNonFuelOutOfFuelSlots()
    {
        for (int i = 0; i < fuelSlots.Count; i++)
        {
            var stack = fuelSlots[i];
            if (stack == null || stack.item == null || stack.item.isFuel)
                continue;

            if (TryMoveToProcessSlots(stack))
                fuelSlots[i] = null;
        }
    }

    private bool ItemsMatch(Item a, Item b)
    {
        if (a == null || b == null)
            return false;

        return a == b ||
               (!string.IsNullOrWhiteSpace(a.itemName) && a.itemName == b.itemName) ||
               (!string.IsNullOrWhiteSpace(a.name) && a.name == b.name);
    }

    private string GetItemName(Item item)
    {
        if (item == null)
            return "Unbekannt";

        return string.IsNullOrWhiteSpace(item.itemName) ? item.name : item.itemName;
    }

    // --- Persistenz ---
    private void SaveState()
    {
        try
        {
            var data = new FurnaceSaveData
            {
                fuelSlots = CreateSaveSlots(fuelSlots),
                processSlots = CreateSaveSlots(processSlots)
            };
            string path = Application.persistentDataPath + "/" + saveKey + ".dat";

            using FileStream fs = new(path, FileMode.Create);
            new BinaryFormatter().Serialize(fs, data);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[Furnace] Fehler beim Speichern: {ex}");
        }
    }



    private List<FurnaceItemStackSaveData> CreateSaveSlots(List<ItemStack> slots)
    {
        var saveSlots = new List<FurnaceItemStackSaveData>(slots.Count);

        foreach (var slot in slots)
        {
            if (slot?.item == null || slot.amount <= 0)
            {
                saveSlots.Add(null);
                continue;
            }

            saveSlots.Add(new FurnaceItemStackSaveData
            {
                itemId = slot.item.name,
                amount = slot.amount
            });
        }

        return saveSlots;
    }

    private List<ItemStack> RestoreSlots(List<FurnaceItemStackSaveData> savedSlots, int slotCount)
    {
        var restoredSlots = new List<ItemStack>(new ItemStack[slotCount]);

        if (savedSlots == null)
            return restoredSlots;

        int slotsToRestore = Mathf.Min(savedSlots.Count, slotCount);
        for (int i = 0; i < slotsToRestore; i++)
        {
            var savedSlot = savedSlots[i];
            if (savedSlot == null || string.IsNullOrWhiteSpace(savedSlot.itemId) || savedSlot.amount <= 0)
                continue;

            var item = FindItemById(savedSlot.itemId);
            if (item == null)
            {
                Debug.LogWarning($"[Furnace] Gespeichertes Item '{savedSlot.itemId}' konnte nicht gefunden werden.");
                continue;
            }

            restoredSlots[i] = new ItemStack(item, savedSlot.amount);
        }

        return restoredSlots;
    }

    private Item FindItemById(string itemId)
    {
        foreach (var item in GetKnownItems())
        {
            if (item != null && (item.name == itemId || item.itemName == itemId))
                return item;
        }

        return null;
    }

    private IEnumerable<Item> GetKnownItems()
    {
        var returnedItems = new HashSet<Item>();

        void YieldIfNew(Item item, List<Item> items)
        {
            if (item != null && returnedItems.Add(item))
                items.Add(item);
        }

        var knownItems = new List<Item>();

        if (furnaceRecipes != null)
        {
            foreach (var recipe in furnaceRecipes)
            {
                if (recipe == null)
                    continue;

                YieldIfNew(recipe.outputItem, knownItems);

                if (recipe.ingredients == null)
                    continue;

                foreach (var ingredient in recipe.ingredients)
                    YieldIfNew(ingredient?.item, knownItems);
            }
        }

        foreach (var slot in fuelSlots)
            YieldIfNew(slot?.item, knownItems);

        foreach (var slot in processSlots)
            YieldIfNew(slot?.item, knownItems);

        foreach (var item in Resources.LoadAll<Item>(string.Empty))
            YieldIfNew(item, knownItems);

#if UNITY_EDITOR
        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:Item"))
        {
            string assetPath = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            YieldIfNew(UnityEditor.AssetDatabase.LoadAssetAtPath<Item>(assetPath), knownItems);
        }
#endif

        return knownItems;
    }

    private void LoadState()
    {
        string path = Application.persistentDataPath + "/" + saveKey + ".dat";
        if (!File.Exists(path)) return;

        try
        {
            using FileStream fs = new(path, FileMode.Open);
            var data = (FurnaceSaveData)new BinaryFormatter().Deserialize(fs);
            fuelSlots = RestoreSlots(data.fuelSlots, FuelSlotCount);
            processSlots = RestoreSlots(data.processSlots, ProcessSlotCount);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[Furnace] Fehler beim Laden: {ex}");
        }
    }
}

[System.Serializable]
public class FurnaceSaveData
{
    public List<FurnaceItemStackSaveData> fuelSlots;
    public List<FurnaceItemStackSaveData> processSlots;
}

[System.Serializable]
public class FurnaceItemStackSaveData
{
    public string itemId;
    public int amount;
}
