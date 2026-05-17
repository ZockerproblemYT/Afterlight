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

        foreach (Recipe recipe in craftingManager.GetAllRecipes())
        {
            if (recipe == null)
                continue;

            if (filterByCraftingStation && recipe.craftingStation != shownCraftingStation)
                continue;

            CreateRecipeIcon(recipe);
        }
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
            button.interactable = unlockOnClick || learned;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => OnRecipeClicked(recipe));
        }
    }

    private void OnRecipeClicked(Recipe recipe)
    {
        if (recipe == null)
            return;

        if (!IsLearned(recipe) && unlockOnClick)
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
        string desc = $"{recipe.recipeName}\n{learnedText}\nCrafting-Station: {recipe.craftingStation}\n\n";

        foreach (var ing in recipe.ingredients ?? System.Array.Empty<Recipe.Ingredient>())
        {
            if (ing?.item == null)
                continue;

            int owned = inventory != null ? inventory.GetAmountOf(ing.item) : 0;
            string color = owned >= ing.amount ? "#00FF00" : "#FF5555";
            desc += $"<color={color}>({owned} / {ing.amount}) {ing.item.itemName}</color>\n";
        }

        recipeTooltip.ShowCustom(desc, "Klicken zum Erforschen");
    }

    private bool IsLearned(Recipe recipe)
    {
        return recipe != null && (recipe.isUnlocked || (playerBlueprints != null && playerBlueprints.HasUnlocked(recipe)));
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
