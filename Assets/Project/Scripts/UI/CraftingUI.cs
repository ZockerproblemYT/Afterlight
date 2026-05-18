using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CraftingUI : MonoBehaviour
{
    public CraftingManager craftingManager;
    public Transform recipeListParent;
    public GameObject recipeButtonPrefab;
    public ItemTooltip recipeTooltip;
    public TMP_InputField searchInput;

    [Header("Grid")]
    public int gridColumns = 5;
    public Vector2 recipeCellSize = new(100f, 100f);
    public Vector2 recipeCellSpacing = new(8f, 8f);

    [Header("Crafting Station")]
    [Tooltip("Crafting station used for filtering recipes.")]
    public CraftingStation craftingStation = CraftingStation.Inventory;

    [Tooltip("When enabled, the station is inferred from this GameObject name.")]
    public bool autoDetectStationFromName = true;

    private Inventory inventory;

    private void Awake()
    {
        DetectStationFromName();
        EnsureSearchInput();
        ConfigureRecipeGrid();
    }

    private void Start()
    {
        inventory = Inventory.FindPlayerInventory();
        BindSearchInput();
        RefreshRecipes();
    }

    private void OnEnable()
    {
        ApplyStation();
        EnsureSearchInput();
        ConfigureRecipeGrid();
        BindSearchInput();
        RefreshRecipes();
        UICursorHandler.RegisterUIOpen();
        Debug.Log($"CraftingUI enabled ({craftingStation}).");
    }

    private void OnDisable()
    {
        if (searchInput != null)
            searchInput.onValueChanged.RemoveListener(OnSearchChanged);

        UICursorHandler.RegisterUIClose();
        Debug.Log("CraftingUI disabled.");
    }

    public void RefreshRecipes()
    {
        if (craftingManager == null || recipeButtonPrefab == null || recipeListParent == null)
        {
            Debug.LogWarning("CraftingUI is not fully configured.");
            return;
        }

        ApplyStation();

        foreach (Transform child in recipeListParent)
            Destroy(child.gameObject);

        foreach (var recipe in craftingManager.GetAvailableRecipes().Where(MatchesSearch))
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
            Debug.Log($"{recipe.recipeName} crafted.");
            ShowRecipeTooltip(recipe);
            RefreshRecipes();
        }
        else
        {
            Debug.Log("Not enough ingredients, recipe not learned, no space, or wrong crafting station.");
        }
    }

    public void ShowRecipeTooltip(Recipe recipe)
    {
        if (inventory == null)
            inventory = Inventory.FindPlayerInventory();

        if (!recipeTooltip || recipe == null || inventory == null)
            return;

        string desc = $"{recipe.recipeName}\nStation: {recipe.craftingStation}\n\n";
        foreach (var ing in recipe.ingredients ?? System.Array.Empty<Recipe.Ingredient>())
        {
            if (ing?.item == null)
                continue;

            int owned = inventory.GetAmountOf(ing.item);
            string color = owned >= ing.amount ? "#00FF00" : "#FF5555";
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

    private bool MatchesSearch(Recipe recipe)
    {
        if (recipe == null)
            return false;

        string query = searchInput != null ? searchInput.text : string.Empty;
        if (string.IsNullOrWhiteSpace(query))
            return true;

        query = query.Trim().ToLowerInvariant();
        string recipeName = recipe.recipeName ?? string.Empty;
        string outputName = recipe.outputItem != null
            ? (!string.IsNullOrWhiteSpace(recipe.outputItem.itemName) ? recipe.outputItem.itemName : recipe.outputItem.name)
            : string.Empty;

        return recipeName.ToLowerInvariant().Contains(query) ||
            outputName.ToLowerInvariant().Contains(query);
    }

    private void OnSearchChanged(string _)
    {
        RefreshRecipes();
    }

    private void BindSearchInput()
    {
        if (searchInput == null)
            return;

        searchInput.onValueChanged.RemoveListener(OnSearchChanged);
        searchInput.onValueChanged.AddListener(OnSearchChanged);
    }

    private void ConfigureRecipeGrid()
    {
        if (recipeListParent == null)
            return;

        VerticalLayoutGroup vertical = recipeListParent.GetComponent<VerticalLayoutGroup>();
        if (vertical != null)
            vertical.enabled = false;

        HorizontalLayoutGroup horizontal = recipeListParent.GetComponent<HorizontalLayoutGroup>();
        if (horizontal != null)
            horizontal.enabled = false;

        GridLayoutGroup grid = recipeListParent.GetComponent<GridLayoutGroup>();
        if (grid == null)
            grid = recipeListParent.gameObject.AddComponent<GridLayoutGroup>();

        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = Mathf.Max(1, gridColumns);
        grid.cellSize = recipeCellSize;
        grid.spacing = recipeCellSpacing;
        grid.childAlignment = TextAnchor.UpperLeft;
    }

    private void EnsureSearchInput()
    {
        if (searchInput != null || recipeListParent == null)
            return;

        searchInput = GetComponentInChildren<TMP_InputField>(true);
        if (searchInput != null)
        {
            PositionSearchInput(searchInput, "CraftingSearchField");
            return;
        }

        Transform parent = transform;
        GameObject searchObject = new("CraftingSearchField", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
        searchObject.transform.SetParent(parent, false);

        RectTransform rect = searchObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(12f, -12f);
        rect.sizeDelta = new Vector2(320f, 34f);
        searchObject.transform.SetAsLastSibling();

        Image background = searchObject.GetComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.45f);

        searchInput = searchObject.GetComponent<TMP_InputField>();
        searchInput.textViewport = rect;

        TextMeshProUGUI text = CreateSearchText(searchObject.transform, "Text", string.Empty, Color.white);
        TextMeshProUGUI placeholder = CreateSearchText(searchObject.transform, "Placeholder", "Search crafting...", new Color(1f, 1f, 1f, 0.45f));

        searchInput.textComponent = text;
        searchInput.placeholder = placeholder;
        searchInput.targetGraphic = background;
        PositionSearchInput(searchInput, "CraftingSearchField");
    }

    private void PositionSearchInput(TMP_InputField input, string autoName)
    {
        if (input == null || input.name != autoName)
            return;

        if (input.transform.parent != transform)
            input.transform.SetParent(transform, false);

        RectTransform rect = input.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(12f, -12f);
        rect.sizeDelta = new Vector2(320f, 34f);
        input.transform.SetAsLastSibling();
    }

    private TextMeshProUGUI CreateSearchText(Transform parent, string name, string textValue, Color color)
    {
        GameObject textObject = new(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(10f, 4f);
        rect.offsetMax = new Vector2(-10f, -4f);

        TextMeshProUGUI label = textObject.GetComponent<TextMeshProUGUI>();
        label.text = textValue;
        label.color = color;
        label.fontSize = 18f;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        return label;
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
