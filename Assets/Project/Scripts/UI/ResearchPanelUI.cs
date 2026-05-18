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
    public TMP_InputField searchInput;

    [Header("Grid")]
    public int gridColumns = 5;
    public Vector2 recipeCellSize = new(112f, 122f);
    public Vector2 recipeCellSpacing = new(8f, 8f);

    [Header("Display")]
    [Tooltip("Wenn aktiv, werden nur Blueprints angezeigt, deren Rezepte zu dieser Station gehören.")]
    public bool filterByCraftingStation = false;
    public CraftingStation shownCraftingStation = CraftingStation.Inventory;

    [Tooltip("Wenn aktiv, werden nur Blueprints dieser Research-Kategorie angezeigt.")]
    public bool filterByResearchCategory = false;
    public ResearchCategory shownResearchCategory = ResearchCategory.Basics;

    [Tooltip("Wenn aktiv, blendet das Research-Panel Items aus, die keine Blueprint-Items sind oder keine Rezepte enthalten.")]
    public bool hideInvalidBlueprints = true;

    [Tooltip("Wenn aktiv, werden automatisch Überschriften zwischen den Research-Kategorien eingefügt.")]
    public bool showCategoryHeaders = false;

    [Tooltip("Farbe für bereits gelernte Blueprints.")]
    public Color learnedTint = Color.white;

    [Tooltip("Farbe für noch nicht gelernte Blueprints. Alpha < 1 macht die Icons sichtbar ausgegraut.")]
    public Color lockedTint = new Color(0.35f, 0.35f, 0.35f, 0.6f);

    [Tooltip("Noch nicht gelernte Standard-Blueprints können angeklickt werden, um sie dauerhaft freizuschalten.")]
    public bool unlockOnClick = true;

    private Inventory inventory;

    private void Awake()
    {
        if (craftingManager == null)
            craftingManager = FindAnyObjectByType<CraftingManager>();

        if (playerBlueprints == null)
            playerBlueprints = FindAnyObjectByType<PlayerBlueprints>();

        inventory = Inventory.FindPlayerInventory();
        EnsureSearchInput();
        ConfigureRecipeGrid();
    }

    private void OnEnable()
    {
        EnsureSearchInput();
        ConfigureRecipeGrid();
        BindSearchInput();
        RefreshRecipes();
        UICursorHandler.RegisterUIOpen();
    }

    private void OnDisable()
    {
        if (searchInput != null)
            searchInput.onValueChanged.RemoveListener(OnSearchChanged);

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
        foreach (Item blueprint in GetVisibleBlueprints())
        {
            if (showCategoryHeaders && (!lastCategory.HasValue || lastCategory.Value != blueprint.researchCategory))
            {
                CreateCategoryHeader(blueprint.researchCategory);
                lastCategory = blueprint.researchCategory;
            }

            CreateBlueprintIcon(blueprint);
        }
    }

    private IEnumerable<Item> GetVisibleBlueprints()
    {
        return craftingManager.GetAllBlueprints()
            .Where(blueprint => blueprint != null)
            .Where(blueprint => !hideInvalidBlueprints || IsValidBlueprint(blueprint))
            .Where(blueprint => !filterByCraftingStation || HasRecipeForStation(blueprint, shownCraftingStation))
            .Where(blueprint => !filterByResearchCategory || blueprint.researchCategory == shownResearchCategory)
            .Where(MatchesSearch)
            .OrderBy(blueprint => blueprint.researchCategory)
            .ThenBy(blueprint => blueprint.blueprintUnlockMode)
            .ThenBy(GetBlueprintDisplayName);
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

    private void CreateBlueprintIcon(Item blueprint)
    {
        GameObject entry = Instantiate(recipeIconPrefab, recipeListParent);
        bool learned = IsBlueprintLearned(blueprint);

        TextMeshProUGUI label = EnsureBlueprintLabel(entry);
        label.text = GetBlueprintDisplayName(blueprint);

        RawImage rawImage = entry.GetComponentInChildren<RawImage>(true);
        if (rawImage != null)
        {
            Material iconMaterial = GetBlueprintIconMaterial(blueprint);
            if (iconMaterial != null)
            {
                rawImage.texture = iconMaterial.mainTexture;
                rawImage.material = iconMaterial;
            }

            rawImage.color = learned ? learnedTint : lockedTint;
        }

        Image image = entry.GetComponentInChildren<Image>(true);
        if (image != null && rawImage == null)
            image.color = learned ? learnedTint : lockedTint;

        Button button = entry.GetComponent<Button>() ?? entry.GetComponentInChildren<Button>(true);
        if (button != null)
        {
            button.interactable = learned || (unlockOnClick && craftingManager.CanResearchBlueprint(blueprint));
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => OnBlueprintClicked(blueprint));
        }
    }

    private TextMeshProUGUI EnsureBlueprintLabel(GameObject entry)
    {
        TextMeshProUGUI label = entry.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
            return label;

        GameObject labelObject = new("BlueprintName", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(entry.transform, false);

        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 4f);
        rect.sizeDelta = new Vector2(0f, 34f);

        label = labelObject.GetComponent<TextMeshProUGUI>();
        label.fontSize = 13f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 9f;
        label.fontSizeMax = 13f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    private void OnBlueprintClicked(Item blueprint)
    {
        if (blueprint == null)
            return;

        if (!IsBlueprintLearned(blueprint) && unlockOnClick && craftingManager.CanResearchBlueprint(blueprint))
        {
            bool unlocked = playerBlueprints != null
                ? playerBlueprints.UnlockBlueprint(blueprint)
                : craftingManager.UnlockBlueprint(blueprint);

            if (unlocked)
            {
                Debug.Log($"🔬 ResearchPanel: {blueprint.itemName} erforscht.");
                RefreshOpenCraftingUIs();
                RefreshRecipes();
            }
        }

        ShowBlueprintTooltip(blueprint);
    }

    public void ShowBlueprintTooltip(Item blueprint)
    {
        if (recipeTooltip == null || blueprint == null)
            return;

        bool learned = IsBlueprintLearned(blueprint);
        string learnedText = learned ? "<color=#00FF00>Gelernt</color>" : "<color=#AAAAAA>Nicht gelernt</color>";
        string modeText = blueprint.blueprintUnlockMode == BlueprintUnlockMode.Learnable
            ? "Standard-Blueprint (erforschbar)"
            : "Fund-Blueprint (nur finden)";
        string desc = $"{GetBlueprintDisplayName(blueprint)}\n{learnedText}\n{modeText}\nKategorie: {FormatCategoryName(blueprint.researchCategory)}\n\n";

        foreach (var recipe in blueprint.unlocksRecipes ?? System.Array.Empty<Recipe>())
        {
            if (recipe == null)
                continue;

            desc += $"<b>{recipe.recipeName}</b> ({recipe.craftingStation})\n";
            foreach (var ing in recipe.ingredients ?? System.Array.Empty<Recipe.Ingredient>())
            {
                if (ing?.item == null)
                    continue;

                int owned = inventory != null ? inventory.GetAmountOf(ing.item) : 0;
                string color = owned >= ing.amount ? "#00FF00" : "#FF5555";
                desc += $"<color={color}>({owned} / {ing.amount}) {ing.item.itemName}</color>\n";
            }
        }

        string actionText = !learned && craftingManager != null && craftingManager.CanResearchBlueprint(blueprint)
            ? "Klicken zum Erforschen"
            : string.Empty;
        recipeTooltip.ShowCustom(desc, actionText);
    }

    private bool IsValidBlueprint(Item blueprint)
    {
        return blueprint.itemType == ItemType.Blueprint &&
            blueprint.unlocksRecipes != null &&
            blueprint.unlocksRecipes.Any(recipe => recipe != null);
    }

    private bool HasRecipeForStation(Item blueprint, CraftingStation station)
    {
        return blueprint.unlocksRecipes != null &&
            blueprint.unlocksRecipes.Any(recipe => recipe != null && recipe.craftingStation == station);
    }

    private bool IsBlueprintLearned(Item blueprint)
    {
        if (blueprint == null || blueprint.unlocksRecipes == null)
            return false;

        return blueprint.unlocksRecipes
            .Where(recipe => recipe != null)
            .All(recipe => craftingManager != null
                ? craftingManager.IsRecipeUnlocked(recipe)
                : recipe.learnedAtStart || (playerBlueprints != null && playerBlueprints.HasUnlocked(recipe)));
    }

    private Material GetBlueprintIconMaterial(Item blueprint)
    {
        if (blueprint.iconMaterial != null)
            return blueprint.iconMaterial;

        return blueprint.unlocksRecipes
            ?.Select(recipe => recipe != null && recipe.outputItem != null ? recipe.outputItem.iconMaterial : null)
            .FirstOrDefault(material => material != null);
    }

    private string GetBlueprintDisplayName(Item blueprint)
    {
        if (blueprint == null)
            return string.Empty;

        if (!string.IsNullOrWhiteSpace(blueprint.itemName))
            return blueprint.itemName;

        return blueprint.name;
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

    private bool MatchesSearch(Item blueprint)
    {
        if (blueprint == null)
            return false;

        string query = searchInput != null ? searchInput.text : string.Empty;
        if (string.IsNullOrWhiteSpace(query))
            return true;

        query = query.Trim().ToLowerInvariant();
        if (GetBlueprintDisplayName(blueprint).ToLowerInvariant().Contains(query))
            return true;

        return blueprint.unlocksRecipes != null &&
            blueprint.unlocksRecipes.Any(recipe =>
                recipe != null &&
                ((recipe.recipeName ?? string.Empty).ToLowerInvariant().Contains(query) ||
                 (recipe.outputItem != null && GetItemDisplayName(recipe.outputItem).ToLowerInvariant().Contains(query))));
    }

    private string GetItemDisplayName(Item item)
    {
        if (item == null)
            return string.Empty;

        return !string.IsNullOrWhiteSpace(item.itemName) ? item.itemName : item.name;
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
            PositionSearchInput(searchInput, "ResearchSearchField");
            return;
        }

        Transform parent = transform;
        GameObject searchObject = new("ResearchSearchField", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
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
        TextMeshProUGUI placeholder = CreateSearchText(searchObject.transform, "Placeholder", "Search research...", new Color(1f, 1f, 1f, 0.45f));

        searchInput.textComponent = text;
        searchInput.placeholder = placeholder;
        searchInput.targetGraphic = background;
        PositionSearchInput(searchInput, "ResearchSearchField");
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
}
