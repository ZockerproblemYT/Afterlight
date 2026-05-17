using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class CraftingManager : MonoBehaviour
{
    [Header("⚒️ Crafting System")]
    public Recipe[] allRecipes;

    [Header("📦 References")]
    public RadialInventory radialInventory;   // für das Building-System
    private Inventory playerInventory;
    private PlayerBlueprints playerBlueprints;
    private CraftingStation currentStation = CraftingStation.Inventory;

    void Start()
    {
        playerInventory = FindAnyObjectByType<Inventory>();
        playerBlueprints = FindAnyObjectByType<PlayerBlueprints>();

        foreach (var recipe in allRecipes ?? System.Array.Empty<Recipe>())
        {
            if (recipe != null && recipe.isUnlocked)
                Debug.Log("🟢 Standardmäßig freigeschaltet: " + recipe.recipeName);
        }
    }

    public void SetCraftingStation(CraftingStation station)
    {
        currentStation = station;
    }

    public List<Recipe> GetAvailableRecipes()
    {
        if (allRecipes == null || playerInventory == null)
            return new List<Recipe>();

        return allRecipes
            .Where(r =>
                r != null &&
                r.craftingStation == currentStation &&
                (r.isUnlocked || (playerBlueprints != null && playerBlueprints.HasUnlocked(r)) || playerInventory.HasTemporaryBlueprint(r)))
            .ToList();
    }

    public bool CanCraft(Recipe recipe)
    {
        if (recipe == null || playerInventory == null || recipe.craftingStation != currentStation)
            return false;

        bool unlocked = recipe.isUnlocked
            || (playerBlueprints != null && playerBlueprints.HasUnlocked(recipe))
            || playerInventory.HasTemporaryBlueprint(recipe);

        if (!unlocked || recipe.ingredients == null)
            return false;

        foreach (var ing in recipe.ingredients)
        {
            if (ing == null || ing.item == null || playerInventory.GetAmountOf(ing.item) < ing.amount)
                return false;
        }

        return true;
    }

    public bool Craft(Recipe recipe)
    {
        if (!CanCraft(recipe))
            return false;

        if (recipe.outputItem == null)
        {
            Debug.LogWarning($"⚠️ Rezept '{recipe.recipeName}' hat kein Output-Item.");
            return false;
        }

        // Zutaten entfernen
        foreach (var ing in recipe.ingredients)
        {
            playerInventory.RemoveItem(ing.item, ing.amount);
        }

        // 🔍 Blueprint mit Stats finden (falls vorhanden)
        Item blueprintStats = playerInventory.FindBlueprintFor(recipe);

        // Ergebnis-Item vorbereiten
        Item output = recipe.outputItem;
        Item craftedItem = Instantiate(output);

        // 🎯 Wenn es ein Blueprint gibt, wende dessen Stat-Multiplikatoren an
        if (blueprintStats != null && blueprintStats.itemType == ItemType.Blueprint)
        {
            craftedItem.value *= blueprintStats.value > 0 ? blueprintStats.value : 1f; // Beispiel: ökonomischer Wert
            craftedItem.durabilityMultiplier *= blueprintStats.durabilityMultiplier;
            craftedItem.damageMultiplier *= blueprintStats.damageMultiplier;
            craftedItem.speedMultiplier *= blueprintStats.speedMultiplier;
        }

        // 🏗 Spezialfall: Building-Struktur
        if (craftedItem.buildingDefinition != null && radialInventory != null)
        {
            bool added = radialInventory.TryAddCrafted(craftedItem.buildingDefinition, recipe.outputAmount, craftedItem);

            if (added)
            {
                Debug.Log($"🏗️ {craftedItem.itemName} ins BuildingMenu gelegt ({recipe.outputAmount}x).");
            }
            else
            {
                Debug.LogWarning($"⚠️ Kein Platz im BuildingMenu – {craftedItem.itemName} ins Inventar verschoben.");
                playerInventory.AddItem(craftedItem, recipe.outputAmount, preferHotbar: true);
            }
        }
        else
        {
            // 🧺 Normales Item ins Inventar legen
            for (int i = 0; i < recipe.outputAmount; i++)
            {
                playerInventory.AddItem(craftedItem, 1, preferHotbar: true);
            }

            Debug.Log($"✅ {craftedItem.itemName} x{recipe.outputAmount} gecraftet.");
        }

        return true;
    }
}
