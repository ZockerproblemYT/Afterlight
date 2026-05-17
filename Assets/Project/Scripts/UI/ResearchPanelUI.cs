using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResearchPanelUI : MonoBehaviour
{
    [Header("References")]
    public CraftingManager craftingManager;
    public PlayerBlueprints playerBlueprints;
    public Transform recipeListParent;
    public GameObject recipeIconPrefab;
    public ItemTooltip recipeTooltip;

    [Header("Display")]
    [Tooltip("Wenn aktiv, werden nur Rezepte dieser Station angezeigt.")]
    public bool filterByCraftingStation = false;
    public CraftingStation shownCraftingStation = CraftingStation.Inventory;

    [Tooltip("Wenn aktiv, werden nur Rezepte dieser Research-Kategorie angezeigt.")]
    public bool filterByResearchCategory = false;
    public ResearchCategory shownResearchCategory = ResearchCategory.Basics;

    [Tooltip("Wenn aktiv, blendet das Research-Panel Rezepte aus, die weder erforschbar noch bereits gelernt sind.")]
    public bool hideNonResearchableRecipes = true;

    [Tooltip("Wenn aktiv, werden automatisch Überschriften zwischen den Research-Kategorien eingefügt.")]
    public bool showCategoryHeaders = true;

    [Tooltip("Farbe für bereits gelernte Rezepte.")]
    public Color learnedTint = Color.white;

    [Tooltip("Farbe für noch nicht gelernte Rezepte. Alpha < 1 macht die Icons sichtbar ausgegraut.")]
    public Color lockedTint = new Color(0.35f, 0.35f, 0.35f, 0.6f);

    [Tooltip("Noch nicht gelernte Rezepte können angeklickt werden, um sie dauerhaft freizuschalten.")]
    public bool unlockOnClick = true;

    private Inventory inventory;

    private void Awake()
    {
        if (craftingManager == null)
            craftingManager = FindAnyObjectByType<CraftingManager>();

        if (playerBlueprints == null)
            playerBlueprints = FindAnyObjectByType<PlayerBlueprints>();

        inventory = FindAnyObjectByType<Inventory>();
    }

    private void OnEnable()
    {
        RefreshRecipes();
        UICursorHandler.RegisterUIOpen();
    }

    private void OnDisable()
    {
        recipeTooltip?.HideTooltip();
        UICursorHandler.RegisterUIClose();
    }

    public void RefreshRecipes()
    {
        if (craftingManager == null || recipeListParent == null || recipeIconPrefab == null)
        {
            Debug.LogWarning("⚠️ ResearchPanelUI ist nicht vollständig konfiguriert.");
            return;
        }

        foreach (Transform child in recipeListParent)
            Destroy(child.gameObject);

        ResearchCategory? lastCategory = null;
        foreach (Recipe recipe in GetVisibleRecipes())
        {
            if (showCategoryHeaders && (!lastCategory.HasValue || lastCategory.Value != recipe.researchCategory))
            {
                CreateCategoryHeader(recipe.researchCategory);
                lastCategory = recipe.researchCategory;
            }

            CreateRecipeIcon(recipe);
        }
    }

    private IEnumerable<Recipe> GetVisibleRecipes()
    {
        return craftingManager.GetAllRecipes()
            .Where(recipe => recipe != null)
            .Where(recipe => !filterByCraftingStation || recipe.craftingStation == shownCraftingStation)
            .Where(recipe => !filterByResearchCategory || recipe.researchCategory == shownResearchCategory)
            .Where(recipe => !hideNonResearchableRecipes || recipe.canBeResearched || IsLearned(recipe))
            .OrderBy(recipe => recipe.researchCategory)
            .ThenBy(recipe => recipe.craftingStation)
            .ThenBy(recipe => recipe.recipeName);
    }

    private void CreateCategoryHeader(ResearchCategory category)
    {
        GameObject header = new GameObject($"ResearchCategoryHeader_{category}", typeof(RectTransform));
        header.transform.SetParent(recipeListParent, false);

        TextMeshProUGUI label = header.AddComponent<TextMeshProUGUI>();
        label.text = FormatCategoryName(category);
        label.fontSize = 20f;
        label.fontStyle = FontStyles.Bold;
        label.color = Color.white;
        label.raycastTarget = false;
    }

    private void CreateRecipeIcon(Recipe recipe)
    {
        GameObject entry = Instantiate(recipeIconPrefab, recipeListParent);
        bool learned = IsLearned(recipe);

        TextMeshProUGUI label = entry.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
            label.text = recipe.recipeName;

        RawImage rawImage = entry.GetComponentInChildren<RawImage>(true);
        if (rawImage != null && recipe.outputItem != null && recipe.outputItem.iconMaterial != null)
        {
            rawImage.texture = recipe.outputItem.iconMaterial.mainTexture;
            rawImage.material = recipe.outputItem.iconMaterial;
            rawImage.color = learned ? learnedTint : lockedTint;
        }

        Image image = entry.GetComponentInChildren<Image>(true);
        if (image != null && rawImage == null)
            image.color = learned ? learnedTint : lockedTint;

        Button button = entry.GetComponent<Button>() ?? entry.GetComponentInChildren<Button>(true);
        if (button != null)
        {
            button.interactable = learned || (unlockOnClick && recipe.canBeResearched);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => OnRecipeClicked(recipe));
        }
    }

    private void OnRecipeClicked(Recipe recipe)
    {
        if (recipe == null)
            return;

        if (!IsLearned(recipe) && unlockOnClick && recipe.canBeResearched)
        {
            bool unlocked = false;

            if (playerBlueprints != null)
                unlocked = playerBlueprints.UnlockRecipe(recipe);
            else if (craftingManager != null)
                unlocked = craftingManager.UnlockRecipe(recipe);

            if (unlocked)
            {
                Debug.Log($"🔬 ResearchPanel: {recipe.recipeName} erforscht.");
                RefreshOpenCraftingUIs();
                RefreshRecipes();
            }
        }

        ShowRecipeTooltip(recipe);
    }

    public void ShowRecipeTooltip(Recipe recipe)
    {
        if (recipeTooltip == null || recipe == null)
            return;

        string learnedText = IsLearned(recipe) ? "<color=#00FF00>Gelernt</color>" : "<color=#AAAAAA>Nicht gelernt</color>";
        string researchText = recipe.canBeResearched ? "Erforschbar" : "Nicht erforschbar";
        string desc = $"{recipe.recipeName}\n{learnedText}\n{researchText}\nKategorie: {FormatCategoryName(recipe.researchCategory)}\nCrafting-Station: {recipe.craftingStation}\n\n";

        foreach (var ing in recipe.ingredients ?? System.Array.Empty<Recipe.Ingredient>())
        {
            if (ing?.item == null)
                continue;

            int owned = inventory != null ? inventory.GetAmountOf(ing.item) : 0;
            string color = owned >= ing.amount ? "#00FF00" : "#FF5555";
            desc += $"<color={color}>({owned} / {ing.amount}) {ing.item.itemName}</color>\n";
        }

        string actionText = !IsLearned(recipe) && recipe.canBeResearched ? "Klicken zum Erforschen" : string.Empty;
        recipeTooltip.ShowCustom(desc, actionText);
    }

    private bool IsLearned(Recipe recipe)
    {
        if (recipe == null)
            return false;

        if (craftingManager != null)
            return craftingManager.IsRecipeUnlocked(recipe);

        return recipe.learnedAtStart || (playerBlueprints != null && playerBlueprints.HasUnlocked(recipe));
    }

    private string FormatCategoryName(ResearchCategory category)
    {
        switch (category)
        {
            case ResearchCategory.CraftingStations:
                return "Crafting-Stationen";
            default:
                return category.ToString();
        }
    }

    private void RefreshOpenCraftingUIs()
    {
        foreach (var craftingUI in Resources.FindObjectsOfTypeAll<CraftingUI>())
        {
            if (craftingUI != null && craftingUI.isActiveAndEnabled)
                craftingUI.RefreshRecipes();
        }
    }
}
