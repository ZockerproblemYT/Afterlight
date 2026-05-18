using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class InventoryGridUI : MonoBehaviour
{
    public enum GridType { Auto, Player, Container }

    [Header("UI Referenzen")]
    public Transform inventoryParent;
    public GameObject slotPrefab;
    public RawImage dragIcon;
    public Button sortNameAscendingButton;
    public Button sortNameDescendingButton;
    public Button sortWeightButton;

    [Header("Einstellungen")]
    public GridType gridType = GridType.Auto;

    private readonly List<SlotUI> inventorySlots = new();
    private Inventory inventory;
    private UnityAction sortNameAscendingHandler;
    private UnityAction sortNameDescendingHandler;
    private UnityAction sortWeightHandler;

    private void Awake()
    {
        AutoAssignSortButtons();
        EnsureSortButtons();
    }

    private void OnEnable()
    {
        BindSortButtons();

        if (inventory != null)
        {
            inventory.OnInventoryChanged -= RefreshUI;
            inventory.OnInventoryChanged += RefreshUI;
            RefreshUI(inventory.items);
        }
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= RefreshUI;

        UnbindSortButtons();
    }

    public void SetInventory(Inventory newInventory)
    {
        if (newInventory == null)
        {
            Debug.LogWarning("⚠️ InventoryGridUI → SetInventory() wurde mit NULL aufgerufen.");
            return;
        }

        if (inventory != null)
            inventory.OnInventoryChanged -= RefreshUI;

        inventory = newInventory;

        Debug.Log($"🔄 SetInventory → Neues Inventory gesetzt: {inventory.name} ({inventory.maxSlots} Slots)");

        ClearSlots();
        EnsureInventoryHasEnoughSlots();
        GenerateSlots();

        inventory.OnInventoryChanged += RefreshUI;
        RefreshUI(inventory.items);
    }

    private void EnsureInventoryHasEnoughSlots()
    {
        int required = UseHotbarOffset() ? 8 + inventory.maxSlots : inventory.maxSlots;

        while (inventory.items.Count < required)
            inventory.items.Add(null);
    }

    private void ClearSlots()
    {
        foreach (var slot in inventorySlots)
            Destroy(slot.gameObject);

        inventorySlots.Clear();
    }

    private void GenerateSlots()
    {
        if (slotPrefab == null || inventoryParent == null)
        {
            Debug.LogError("❌ InventoryGridUI → slotPrefab oder inventoryParent fehlt!");
            return;
        }

        bool useOffset = UseHotbarOffset();

        for (int i = 0; i < inventory.maxSlots; i++)
        {
            int slotIndex = useOffset ? i + 8 : i;
            SlotUI slot = SlotUIFactory.Create(
                slotPrefab,
                inventoryParent,
                slotIndex,
                inventory,
                dragIcon,
                inventory.items[slotIndex]);

            if (slot != null)
                inventorySlots.Add(slot);
        }

        Debug.Log($"✅ InventoryGridUI → {inventorySlots.Count} Slots generiert (Offset: {(useOffset ? 8 : 0)})");
    }

    private bool UseHotbarOffset()
    {
        return gridType == GridType.Player || (gridType == GridType.Auto && inventory.isPlayerInventory);
    }

    public void RefreshUI(List<ItemStack> inventoryItems)
    {
        if (inventoryItems == null || inventorySlots.Count == 0)
            return;

        SlotUIFactory.Refresh(inventorySlots, inventory);
    }

    public Inventory GetInventory() => inventory;

    public void SortByNameAscending()
    {
        inventory?.SortByNameAscending();
    }

    public void SortByNameDescending()
    {
        inventory?.SortByNameDescending();
    }

    public void SortByWeight()
    {
        inventory?.SortByWeight();
    }

    private void AutoAssignSortButtons()
    {
        foreach (Button button in GetComponentsInChildren<Button>(true))
        {
            string lowerName = button.name.ToLowerInvariant();
            string buttonText = GetButtonText(button).ToLowerInvariant();
            string haystack = $"{lowerName} {buttonText}";

            if (sortNameAscendingButton == null && (haystack.Contains("a-z") || haystack.Contains("az") || haystack.Contains("name asc") || haystack.Contains("alphabet")))
                sortNameAscendingButton = button;
            else if (sortNameDescendingButton == null && (haystack.Contains("z-a") || haystack.Contains("za") || haystack.Contains("name desc")))
                sortNameDescendingButton = button;
            else if (sortWeightButton == null && (haystack.Contains("weight") || haystack.Contains("gewicht")))
                sortWeightButton = button;
        }
    }

    private void EnsureSortButtons()
    {
        if (sortNameAscendingButton != null && sortNameDescendingButton != null && sortWeightButton != null)
            return;

        if (inventoryParent == null)
            return;

        Transform existing = transform.Find("InventorySortControls");
        GameObject rowObject = existing != null
            ? existing.gameObject
            : new GameObject("InventorySortControls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        rowObject.transform.SetParent(transform, false);
        rowObject.transform.SetAsLastSibling();

        RectTransform rowRect = rowObject.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0f, 1f);
        rowRect.anchorMax = new Vector2(0f, 1f);
        rowRect.pivot = new Vector2(0f, 1f);
        rowRect.anchoredPosition = new Vector2(12f, -12f);
        rowRect.sizeDelta = new Vector2(250f, 30f);

        HorizontalLayoutGroup layout = rowObject.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 6f;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        if (sortNameAscendingButton == null)
            sortNameAscendingButton = CreateSortButton(rowObject.transform, "Sort_AZ", "A-Z");

        if (sortNameDescendingButton == null)
            sortNameDescendingButton = CreateSortButton(rowObject.transform, "Sort_ZA", "Z-A");

        if (sortWeightButton == null)
            sortWeightButton = CreateSortButton(rowObject.transform, "Sort_Weight", "Weight");
    }

    private Button CreateSortButton(Transform parent, string name, string labelText)
    {
        GameObject buttonObject = new(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(74f, 30f);

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.45f);

        GameObject labelObject = new("Label", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        labelObject.transform.SetParent(buttonObject.transform, false);

        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        var label = labelObject.GetComponent<TMPro.TextMeshProUGUI>();
        label.text = labelText;
        label.fontSize = 15f;
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;

        return buttonObject.GetComponent<Button>();
    }

    private void BindSortButtons()
    {
        sortNameAscendingHandler = SortByNameAscending;
        sortNameDescendingHandler = SortByNameDescending;
        sortWeightHandler = SortByWeight;

        if (sortNameAscendingButton != null)
            sortNameAscendingButton.onClick.AddListener(sortNameAscendingHandler);

        if (sortNameDescendingButton != null)
            sortNameDescendingButton.onClick.AddListener(sortNameDescendingHandler);

        if (sortWeightButton != null)
            sortWeightButton.onClick.AddListener(sortWeightHandler);
    }

    private void UnbindSortButtons()
    {
        if (sortNameAscendingButton != null && sortNameAscendingHandler != null)
            sortNameAscendingButton.onClick.RemoveListener(sortNameAscendingHandler);

        if (sortNameDescendingButton != null && sortNameDescendingHandler != null)
            sortNameDescendingButton.onClick.RemoveListener(sortNameDescendingHandler);

        if (sortWeightButton != null && sortWeightHandler != null)
            sortWeightButton.onClick.RemoveListener(sortWeightHandler);
    }

    private string GetButtonText(Button button)
    {
        var label = button.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        return label != null ? label.text : string.Empty;
    }
}
