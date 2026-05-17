using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InventoryTabSwitcher : MonoBehaviour
{
    [Header("Root")]
    public GameObject inventoryPanel;

    [Header("Tab Content")]
    public GameObject inventoryGrid;
    public GameObject craftingPanel;

    [Header("Panels that must stay visible while the inventory is open")]
    [Tooltip("Optional: CharacterPanel, TabButtons, etc. If empty, common children are found by name automatically.")]
    public List<GameObject> alwaysVisiblePanels = new();

    [Header("Optional tab buttons")]
    public Button inventoryTabButton;
    public Button craftingTabButton;

    private InventoryToggle toggle;
    private enum ActiveTab { Inventory, Crafting }
    private ActiveTab activeTab = ActiveTab.Inventory;

    private void Awake()
    {
        toggle = GetComponent<InventoryToggle>();
        AutoAssignAlwaysVisiblePanels();
    }

    private void OnEnable()
    {
        ApplyActiveTab();
    }

    public void ShowInventory()
    {
        activeTab = ActiveTab.Inventory;
        EnsureInventoryRootOpen();
        ApplyActiveTab();

        Debug.Log("🗂 InventoryTabSwitcher → Inventory-Ansicht aktiviert.");
    }

    public void ShowCrafting()
    {
        activeTab = ActiveTab.Crafting;
        EnsureInventoryRootOpen();
        ApplyActiveTab();

        Debug.Log("🛠 InventoryTabSwitcher → Crafting-Ansicht aktiviert.");
    }

    public void RefreshCurrentTab()
    {
        EnsureInventoryRootOpen();
        ApplyActiveTab();
    }

    private void EnsureInventoryRootOpen()
    {
        if (inventoryPanel == null)
            return;

        if (!inventoryPanel.activeSelf)
        {
            inventoryPanel.SetActive(true);
            toggle?.SetOpenStateWithoutSwitching(true);
        }

        SetAlwaysVisiblePanels(true);
    }

    private void ApplyActiveTab()
    {
        SetAlwaysVisiblePanels(inventoryPanel == null || inventoryPanel.activeSelf);

        bool showInventory = activeTab == ActiveTab.Inventory;
        if (inventoryGrid != null) inventoryGrid.SetActive(showInventory);
        if (craftingPanel != null) craftingPanel.SetActive(!showInventory);

        SetTabButtonState(inventoryTabButton, showInventory);
        SetTabButtonState(craftingTabButton, !showInventory);
    }

    private void SetAlwaysVisiblePanels(bool active)
    {
        foreach (var panel in alwaysVisiblePanels)
        {
            if (panel != null)
                panel.SetActive(active);
        }
    }

    private void SetTabButtonState(Button button, bool selected)
    {
        if (button == null)
            return;

        if (selected)
            button.Select();

        button.interactable = !selected;
    }

    private void AutoAssignAlwaysVisiblePanels()
    {
        if (inventoryPanel == null)
            return;

        AddChildIfFound("CharacterPanel");
        AddChildIfFound("TabButtons");
    }

    private void AddChildIfFound(string childName)
    {
        Transform child = inventoryPanel.transform.Find(childName);
        if (child == null)
            return;

        GameObject childObject = child.gameObject;
        if (!alwaysVisiblePanels.Contains(childObject))
            alwaysVisiblePanels.Add(childObject);
    }
}
