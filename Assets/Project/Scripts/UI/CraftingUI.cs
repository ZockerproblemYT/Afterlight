using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CraftingUI : MonoBehaviour
{
    public CraftingManager craftingManager;
    public Transform recipeListParent;
    public GameObject recipeButtonPrefab;
    public ItemTooltip recipeTooltip;

    private Inventory inventory;

    private void Start()
    {
        inventory = FindAnyObjectByType<Inventory>();

        if (craftingManager == null || craftingManager.allRecipes == null || recipeButtonPrefab == null || recipeListParent == null)
        {
            Debug.LogWarning("⚠️ CraftingUI ist nicht vollständig konfiguriert.");
            return;
        }

        foreach (var recipe in craftingManager.allRecipes)
        {
            if (recipe == null || !recipe.isUnlocked) continue;

            GameObject btnObj = Instantiate(recipeButtonPrefab, recipeListParent);
            RecipeButtonUI btn = btnObj.GetComponent<RecipeButtonUI>();
            if (btn != null)
                btn.Setup(recipe, this);
        }
    }

    private void OnEnable()
    {
        UICursorHandler.RegisterUIOpen();
        Debug.Log("🧪 CraftingUI aktiviert – Cursor freigegeben.");
    }

    private void OnDisable()
    {
        UICursorHandler.RegisterUIClose();
        Debug.Log("🧪 CraftingUI deaktiviert – Cursor gesperrt.");
    }

    public void TryCraft(Recipe recipe)
    {
        if (craftingManager != null && craftingManager.Craft(recipe))
        {
            Debug.Log($"✅ {recipe.recipeName} wurde gecraftet.");
            ShowRecipeTooltip(recipe);
        }
        else
        {
            Debug.Log("❌ Nicht genug Zutaten.");
        }
    }

    public void ShowRecipeTooltip(Recipe recipe)
    {
        if (!recipeTooltip || recipe == null || inventory == null) return;

        string desc = $"{recipe.recipeName}\n\n";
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
}
