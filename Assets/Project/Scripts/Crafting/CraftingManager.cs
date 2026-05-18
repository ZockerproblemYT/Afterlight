using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class CraftingManager : MonoBehaviour
{
    [Header("⚒️ Crafting System")]
    public Recipe[] allRecipes;

    [Tooltip("Blueprint-Item-ScriptableObjects, die im Research-Panel angezeigt werden können.")]
    public Item[] allBlueprints;

    [Header("📦 References")]
    public RadialInventory radialInventory;   // für das Building-System
    private Inventory playerInventory;
    private PlayerBlueprints playerBlueprints;
    private CraftingStation currentStation = CraftingStation.Inventory;
    private readonly HashSet<Recipe> runtimeUnlockedRecipes = new();

    void Start()
    {
        playerInventory = Inventory.FindPlayerInventory();
        playerBlueprints = FindAnyObjectByType<PlayerBlueprints>();

        foreach (var recipe in allRecipes ?? System.Array.Empty<Recipe>())
        {
            if (recipe != null && recipe.learnedAtStart)
                Debug.Log("🟢 Standardmäßig freigeschaltet: " + recipe.recipeName);
        }
    }

    public void SetCraftingStation(CraftingStation station)
    {
        currentStation = station;
    }

    public CraftingStation CurrentStation => currentStation;

    public IReadOnlyList<Recipe> GetAllRecipes()
    {
        return allRecipes ?? System.Array.Empty<Recipe>();
    }

    public IReadOnlyList<Item> GetAllBlueprints()
    {
        return allBlueprints ?? System.Array.Empty<Item>();
    }

    public bool IsRecipeUnlocked(Recipe recipe)
    {
        EnsureReferences();

        if (recipe == null)
            return false;

        return recipe.learnedAtStart
            || runtimeUnlockedRecipes.Contains(recipe)
            || (playerBlueprints != null && playerBlueprints.HasUnlocked(recipe))
            || (playerInventory != null && playerInventory.HasTemporaryBlueprint(recipe));
    }

    public bool UnlockRecipe(Recipe recipe)
    {
        if (recipe == null)
            return false;

        if (recipe.learnedAtStart)
            return false;

        if (playerBlueprints == null)
            playerBlueprints = FindAnyObjectByType<PlayerBlueprints>();

        if (playerBlueprints != null)
            return playerBlueprints.UnlockRecipe(recipe);

        bool added = runtimeUnlockedRecipes.Add(recipe);
        if (added)
            Debug.Log($"🔓 Rezept für diese Session freigeschaltet: {recipe.recipeName}");

        return added;
    }

    public bool UnlockBlueprint(Item blueprint)
    {
        if (!CanResearchBlueprint(blueprint))
            return false;

        if (playerBlueprints == null)
            playerBlueprints = FindAnyObjectByType<PlayerBlueprints>();

        if (playerBlueprints != null)
            return playerBlueprints.UnlockBlueprint(blueprint);

        bool unlockedAny = false;
        foreach (var recipe in blueprint.unlocksRecipes ?? System.Array.Empty<Recipe>())
        {
            if (recipe == null || recipe.learnedAtStart)
                continue;

            unlockedAny |= runtimeUnlockedRecipes.Add(recipe);
        }

        if (unlockedAny)
            Debug.Log($"🔓 Blueprint für diese Session erforscht: {blueprint.itemName}");

        return unlockedAny;
    }

    public bool CanResearchBlueprint(Item blueprint)
    {
        return blueprint != null &&
            blueprint.IsLearnableBlueprint &&
            blueprint.unlocksRecipes != null &&
            blueprint.unlocksRecipes.Any(recipe => recipe != null && !IsRecipeUnlocked(recipe));
    }

    public List<Recipe> GetAvailableRecipes()
    {
        EnsureReferences();

        if (allRecipes == null || playerInventory == null)
            return new List<Recipe>();

        return allRecipes
            .Where(r =>
                r != null &&
                r.craftingStation == currentStation &&
                IsRecipeUnlocked(r))
            .ToList();
    }

    public bool CanCraft(Recipe recipe)
    {
        EnsureReferences();

        if (recipe == null || playerInventory == null || recipe.craftingStation != currentStation)
            return false;

        if (!IsRecipeUnlocked(recipe) || recipe.ingredients == null)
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

        // 🔍 Blueprint mit Stats finden (falls vorhanden)
        Item blueprintStats = playerInventory.FindBlueprintFor(recipe);

        // Ergebnis-Item vorbereiten
        Item output = recipe.outputItem;
        Item craftedItem = CreateCraftedItem(output, blueprintStats);

        if (!CanStoreCraftedOutput(craftedItem, recipe.outputAmount, recipe.ingredients))
        {
            Debug.LogWarning($"⚠️ Nicht genug Platz für '{recipe.recipeName}' – Crafting abgebrochen, Zutaten bleiben erhalten.");

            if (craftedItem != output)
                Destroy(craftedItem);

            return false;
        }

        // Zutaten erst entfernen, nachdem Ziel-Inventar/Radialmenü geprüft wurde
        foreach (var ing in recipe.ingredients)
        {
            playerInventory.RemoveItem(ing.item, ing.amount);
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
            playerInventory.AddItem(craftedItem, recipe.outputAmount, preferHotbar: true);

            Debug.Log($"✅ {craftedItem.itemName} x{recipe.outputAmount} gecraftet.");
        }

        return true;
    }

    private void EnsureReferences()
    {
        if (playerInventory == null)
            playerInventory = Inventory.FindPlayerInventory();

        if (playerBlueprints == null)
            playerBlueprints = FindAnyObjectByType<PlayerBlueprints>();
    }

    private Item CreateCraftedItem(Item output, Item blueprintStats)
    {
        if (blueprintStats == null || blueprintStats.itemType != ItemType.Blueprint)
            return output;

        Item craftedItem = Instantiate(output);
        craftedItem.value *= blueprintStats.value > 0 ? blueprintStats.value : 1f;
        craftedItem.durabilityMultiplier *= blueprintStats.durabilityMultiplier;
        craftedItem.damageMultiplier *= blueprintStats.damageMultiplier;
        craftedItem.speedMultiplier *= blueprintStats.speedMultiplier;

        return craftedItem;
    }

    private bool CanStoreCraftedOutput(Item craftedItem, int amount, Recipe.Ingredient[] consumedIngredients)
    {
        if (craftedItem == null || amount <= 0 || playerInventory == null)
            return false;

        if (craftedItem.buildingDefinition != null &&
            radialInventory != null &&
            radialInventory.CanAddCrafted(craftedItem.buildingDefinition))
            return true;

        if (playerInventory.CanAddItem(craftedItem, amount, preferHotbar: true))
            return true;

        return CanAddAfterConsumingIngredients(craftedItem, amount, consumedIngredients);
    }

    private bool CanAddAfterConsumingIngredients(Item craftedItem, int amount, Recipe.Ingredient[] consumedIngredients)
    {
        if (consumedIngredients == null || consumedIngredients.Length == 0)
            return false;

        Dictionary<Item, int> remainingConsumption = new();
        foreach (var ingredient in consumedIngredients)
        {
            if (ingredient?.item == null || ingredient.amount <= 0)
                continue;

            remainingConsumption.TryGetValue(ingredient.item, out int current);
            remainingConsumption[ingredient.item] = current + ingredient.amount;
        }

        int maxStack = Mathf.Max(1, craftedItem.maxStack);
        int remainingOutput = amount;

        foreach (ItemStack stack in playerInventory.items)
        {
            if (stack?.item == null)
            {
                remainingOutput -= Mathf.Min(maxStack, remainingOutput);
            }
            else
            {
                int amountAfterConsumption = GetAmountAfterConsumption(stack, remainingConsumption);
                if (amountAfterConsumption <= 0)
                {
                    remainingOutput -= Mathf.Min(maxStack, remainingOutput);
                }
                else if (stack.item == craftedItem && amountAfterConsumption < maxStack)
                {
                    remainingOutput -= Mathf.Min(maxStack - amountAfterConsumption, remainingOutput);
                }
            }

            if (remainingOutput <= 0)
                return true;
        }

        return false;
    }

    private int GetAmountAfterConsumption(ItemStack stack, Dictionary<Item, int> remainingConsumption)
    {
        if (stack?.item == null || !remainingConsumption.TryGetValue(stack.item, out int remaining) || remaining <= 0)
            return stack?.amount ?? 0;

        int consumedFromStack = Mathf.Min(stack.amount, remaining);
        remainingConsumption[stack.item] = remaining - consumedFromStack;
        return stack.amount - consumedFromStack;
    }

}
