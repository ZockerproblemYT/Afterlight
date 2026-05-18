using System.Collections.Generic;
using UnityEngine;

public class Chest : MonoBehaviour, IInteractable
{
    [Header("Kisten-Einstellungen")]
    public string chestName = "Chest";
    public int slotCount = 16;

    [HideInInspector] public Inventory chestInventory;

    private void Awake()
    {
        var existingInventory = GetComponentInChildren<Inventory>();
        if (existingInventory != null)
        {
            chestInventory = existingInventory;
            chestInventory.isPlayerInventory = false;
            chestInventory.isContainerInventory = true;
            Debug.Log($"♻️ {chestName} nutzt vorhandenes Inventory.");
            return;
        }

        GameObject invObj = new GameObject($"{chestName}_Inventory");
        invObj.transform.SetParent(transform);
        invObj.SetActive(false); // verhindert vorzeitiges Start()

        chestInventory = invObj.AddComponent<Inventory>();
        chestInventory.maxSlots = slotCount;
        chestInventory.isPlayerInventory = false;
        chestInventory.isContainerInventory = true;
        chestInventory.items = new List<ItemStack>(new ItemStack[slotCount]);

        invObj.SetActive(true);

        Debug.Log($"🧱 Neues Inventory für {chestName} erstellt ({slotCount} Slots).");
    }

    public IEnumerable<InteractionOption> GetAvailableInteractions(PlayerInteractor interactor)
    {
        yield return new InteractionOption("Open", $"Press E to open {chestName}", KeyCode.E);
    }

    public void OnInteract(PlayerInteractor interactor, string actionId)
    {
        if (actionId != "Open") return;
        Debug.Log($"📦 Öffne {chestName} über OnInteract()");
        OpenChestUI();
    }

    // ✅ Für UnityEvents nutzbare Methode – kein Parameter, kein Rückgabewert
    public void OpenChestUI()
    {
        if (UIInteractionManager.Instance == null)
        {
            Debug.LogWarning("⚠️ Kein UIInteractionManager gefunden!");
            return;
        }

        var chestPanel = UIInteractionManager.Instance.extraPanels
            .Find(p => p.panelName == "Chest")?.panel;

        if (chestPanel == null)
        {
            Debug.LogWarning("❌ Kein Panel mit Namen 'Chest' gefunden!");
            return;
        }

        // Sicherstellen, dass das Panel aktiv ist (damit Grids sichtbar sind)
        bool wasInactive = !chestPanel.gameObject.activeSelf;
        if (wasInactive)
            chestPanel.gameObject.SetActive(true);

        // Player-Inventory finden
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Inventory playerInv = player != null ? player.GetComponentInChildren<Inventory>(true) : null;
        if (playerInv == null)
        {
            Debug.LogError("❌ Kein Player-Inventory am Player oder dessen Children gefunden!");
            return;
        }

        // Grids verbinden
        var grids = chestPanel.GetComponentsInChildren<InventoryGridUI>(true);
        foreach (var grid in grids)
        {
            switch (grid.gridType)
            {
                case InventoryGridUI.GridType.Container:
                    grid.SetInventory(chestInventory);
                    Debug.Log($"🗃️ {chestName} → Grid '{grid.name}' zeigt CHEST Inventory.");
                    break;

                case InventoryGridUI.GridType.Player:
                    grid.SetInventory(playerInv);
                    Debug.Log($"🎒 PlayerInventory → Grid '{grid.name}' zeigt PLAYER Inventory.");
                    break;
            }
        }

        // Panel über den Manager öffnen (mit Animation)
        if (wasInactive)
            UIInteractionManager.Instance.OpenPanelByName("Chest");
    }
}
