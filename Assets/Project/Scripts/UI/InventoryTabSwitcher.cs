using UnityEngine;

public class InventoryTabSwitcher : MonoBehaviour
{
    public GameObject inventoryPanel;
    public GameObject inventoryGrid;
    public GameObject craftingPanel;

    private InventoryToggle toggle;

    private void Awake()
    {
        toggle = GetComponent<InventoryToggle>();
    }

    public void ShowInventory()
    {
        if (!inventoryPanel.activeSelf)
        {
            inventoryPanel.SetActive(true);
            toggle?.SetOpenState(true);
        }

        if (inventoryGrid != null) inventoryGrid.SetActive(true);
        if (craftingPanel != null) craftingPanel.SetActive(false);

        Debug.Log("🗂 InventoryTabSwitcher → Inventory-Ansicht aktiviert.");
    }

    public void ShowCrafting()
    {
        if (!inventoryPanel.activeSelf)
        {
            inventoryPanel.SetActive(true);
            toggle?.SetOpenState(true);
        }

        if (inventoryGrid != null) inventoryGrid.SetActive(false);
        if (craftingPanel != null) craftingPanel.SetActive(true);

        Debug.Log("🛠 InventoryTabSwitcher → Crafting-Ansicht aktiviert.");
    }
}
