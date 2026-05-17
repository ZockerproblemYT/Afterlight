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
            TryProcessItem();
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

    private void TryProcessItem()
    {
        if (furnaceRecipes == null || furnaceRecipes.Count == 0)
        {
            Debug.LogWarning("⚠️ Keine Furnace-Rezepte zugewiesen – Verarbeitung gestoppt.");
            isProcessing = false;
            return;
        }

        // 🔹 alle Furnace‑Rezepte prüfen
        foreach (var recipe in furnaceRecipes.Where(r => r != null && r.craftingStation == CraftingStation.Furnace))
        {
            if (recipe.ingredients == null || recipe.ingredients.Length == 0)
                continue;

            var ingredient = recipe.ingredients[0];

            // --- Fuel‑Slot Verarbeitung (z. B. Holz → Holzkohle) ---
            for (int i = 0; i < fuelSlots.Count; i++)
            {
                var input = fuelSlots[i];
                if (input != null && input.item == ingredient.item && input.amount >= ingredient.amount)
                {
                    if (!TryAddToOutput(recipe.outputItem, recipe.outputAmount))
                    {
                        Debug.LogWarning("⚠️ Kein Platz im Output‑Slot!");
                        return;
                    }

                    input.amount -= ingredient.amount;
                    if (input.amount <= 0) fuelSlots[i] = null;

                    ConsumeFuel();
                    NotifyChange();
                    Debug.Log($"🔥 FuelSlot: {ingredient.item.itemName} → {recipe.outputItem.itemName}");
                    return;
                }
            }

            // --- Process‑Slot Verarbeitung (z. B. Erz → Barren) ---
            for (int i = 0; i < processSlots.Count; i++)
            {
                var input = processSlots[i];
                if (input != null && input.item == ingredient.item && input.amount >= ingredient.amount)
                {
                    if (!TryAddToOutput(recipe.outputItem, recipe.outputAmount))
                    {
                        Debug.LogWarning("⚠️ Kein Platz im Output‑Slot!");
                        return;
                    }

                    input.amount -= ingredient.amount;
                    if (input.amount <= 0) processSlots[i] = null;

                    ConsumeFuel();
                    NotifyChange();
                    Debug.Log($"🔥 ProcessSlot: {ingredient.item.itemName} → {recipe.outputItem.itemName}");
                    return;
                }
            }
        }
    }

    private bool TryAddToOutput(Item outputItem, int amount)
    {
        if (outputItem == null || amount <= 0)
            return false;

        // zuerst in vorhandene Stacks legen
        foreach (var slot in processSlots)
        {
            if (slot != null && slot.item == outputItem && slot.amount + amount <= outputItem.maxStack)
            {
                slot.amount += amount;
                return true;
            }
        }

        // sonst freien Slot suchen
        for (int i = 0; i < processSlots.Count; i++)
        {
            if (processSlots[i] == null)
            {
                processSlots[i] = new ItemStack(outputItem, amount);
                return true;
            }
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
            fuelSlots[index] = stack;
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

        Debug.Log("🔥 Furnace gestartet!");
        isProcessing = true;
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
