using UnityEngine;
using UnityEngine.InputSystem;
using System.Linq;

public class InventoryToggle : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject inventoryPanel;
    public InventoryTabSwitcher tabSwitcher;

    private bool isOpen = false;
    private InventoryGridUI gridUI;
    private Inventory playerInventory;

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerInventory = player.GetComponent<Inventory>();
        }

        var allGrids = Resources.FindObjectsOfTypeAll<InventoryGridUI>();
        gridUI = allGrids.FirstOrDefault(grid => grid.gridType == InventoryGridUI.GridType.Player);

        if (gridUI != null && playerInventory != null)
        {
            gridUI.SetInventory(playerInventory);
        }

        inventoryPanel?.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            if (isOpen)
                CloseInventory();
            else
                OpenInventoryGrid();
        }

        if (Keyboard.current.vKey.wasPressedThisFrame)
        {
            if (!isOpen)
                OpenInventory();

            tabSwitcher?.ShowCrafting();
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            if (!isOpen)
                OpenInventory();

            tabSwitcher?.ShowResearch();
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame && isOpen)
        {
            CloseInventory();
        }
    }

    private void OpenInventory()
    {
        if (inventoryPanel != null && !inventoryPanel.activeSelf)
        {
            inventoryPanel.SetActive(true);
            UICursorHandler.RegisterUIOpen();
        }

        isOpen = true;
        tabSwitcher?.RefreshCurrentTab();
    }

    public void SetOpenStateWithoutSwitching(bool open)
    {
        isOpen = open;
    }

    private void OpenInventoryGrid()
    {
        OpenInventory();
        tabSwitcher?.ShowInventory();
    }

    public void CloseInventory()
    {
        if (inventoryPanel != null && inventoryPanel.activeSelf)
        {
            inventoryPanel.SetActive(false);
            UICursorHandler.RegisterUIClose();
        }

        // Tooltip schließen, wenn das Panel geschlossen wird
        ItemTooltip.Instance?.ForceHide();

        isOpen = false;
    }

    public void SetOpenState(bool open)
    {
        if (open)
            OpenInventoryGrid();
        else
            CloseInventory();
    }
}
