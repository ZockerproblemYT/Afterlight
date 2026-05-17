using UnityEngine;
using TMPro;

public class CraftingUI : MonoBehaviour
{
    public CraftingManager craftingManager;
    public Transform recipeListParent;
    public GameObject recipeButtonPrefab;
    public ItemTooltip recipeTooltip;

    [Header("Crafting Station")]
    [Tooltip("Legt fest, an welcher Station diese UI craftet. Rezepte werden in Recipe.craftingStation gefiltert.")]
    public CraftingStation craftingStation = CraftingStation.Inventory;

    [Tooltip("Wenn aktiv, wird die Station beim Start aus dem GameObject-Namen erkannt (z. B. WorkbenchPanel → Workbench).")]
    public bool autoDetectStationFromName = true;

    private Inventory inventory;

    private void Awake()
    {
        DetectStationFromName();
    }

    private void Start()
    {
        inventory = FindAnyObjectByType<Inventory>();
        RefreshRecipes();
    }

    private void OnEnable()
    {
        ApplyStation();
        RefreshRecipes();
        UICursorHandler.RegisterUIOpen();
        Debug.Log($"🧪 CraftingUI aktiviert ({craftingStation}) – Cursor freigegeben.");
    }

    private void OnDisable()
    {
        UICursorHandler.RegisterUIClose();
        Debug.Log("🧪 CraftingUI deaktiviert – Cursor gesperrt.");
    }

    public void RefreshRecipes()
    {
        if (craftingManager == null || recipeButtonPrefab == null || recipeListParent == null)
        {
            Debug.LogWarning("⚠️ CraftingUI ist nicht vollständig konfiguriert.");
            return;
        }

        ApplyStation();

        foreach (Transform child in recipeListParent)
            Destroy(child.gameObject);

        foreach (var recipe in craftingManager.GetAvailableRecipes())
        {
            GameObject btnObj = Instantiate(recipeButtonPrefab, recipeListParent);
            RecipeButtonUI btn = btnObj.GetComponent<RecipeButtonUI>();
            if (btn != null)
                btn.Setup(recipe, this);
        }
    }

    public void TryCraft(Recipe recipe)
    {
        ApplyStation();

        if (craftingManager != null && craftingManager.Craft(recipe))
        {
            Debug.Log($"✅ {recipe.recipeName} wurde gecraftet.");
            ShowRecipeTooltip(recipe);
            RefreshRecipes();
        }
        else
        {
            Debug.Log("❌ Nicht genug Zutaten, Rezept nicht gelernt oder falsche Crafting-Station.");
        }
    }

    public void ShowRecipeTooltip(Recipe recipe)
    {
        if (!recipeTooltip || recipe == null || inventory == null) return;

        string desc = $"{recipe.recipeName}\nStation: {recipe.craftingStation}\n\n";
        foreach (var ing in recipe.ingredients ?? System.Array.Empty<Recipe.Ingredient>())
        {
            if (ing?.item == null) continue;

            int owned = inventory.GetAmountOf(ing.item);
            string color = (owned >= ing.amount) ? "#00FF00" : "#FF5555";
            desc += $"<color={color}>({owned} / {ing.amount}) {ing.item.itemName}</color>\n";
        }

        recipeTooltip.ShowCustom(desc, "");
    }

    public void HideRecipeTooltip()
    {
        recipeTooltip?.HideTooltip();
    }

    private void ApplyStation()
    {
        craftingManager?.SetCraftingStation(craftingStation);
    }

    private void DetectStationFromName()
    {
        if (!autoDetectStationFromName)
            return;

        string lowerName = gameObject.name.ToLowerInvariant();
        if (lowerName.Contains("workbench")) craftingStation = CraftingStation.Workbench;
        else if (lowerName.Contains("furnace")) craftingStation = CraftingStation.Furnace;
        else if (lowerName.Contains("campfire")) craftingStation = CraftingStation.Campfire;
        else if (lowerName.Contains("anvil")) craftingStation = CraftingStation.Anvil;
        else if (lowerName.Contains("inventory") || lowerName.Contains("crafting")) craftingStation = CraftingStation.Inventory;
    }
}
