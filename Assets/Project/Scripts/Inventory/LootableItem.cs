using UnityEngine;
using UnityEngine.InputSystem;

public class LootableItem : MonoBehaviour
{
    public Item itemData; // Das zu lootende Item

    private bool isPlayerInRange = false;

    void Update()
    {
        if (isPlayerInRange && Keyboard.current.eKey.wasPressedThisFrame)
        {
            Inventory inventory = FindAnyObjectByType<Inventory>();
            if (inventory != null && itemData != null)
            {
                bool added = inventory.AddItem(itemData);
                if (added)
                {
                    Debug.Log("Item geloott: " + itemData.itemName);

                    InventoryGridUI gridUI = FindFirstObjectByType<InventoryGridUI>(FindObjectsInactive.Include);
                    if (gridUI != null)
                    {
                        Debug.Log("Inventory UI wird aktualisiert.");
                        gridUI.RefreshUI(inventory.items);
                    }
                    else
                    {
                        Debug.LogWarning("InventoryGridUI nicht gefunden!");
                    }

                    Destroy(gameObject); // Item verschwindet nach Loot
                }
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            isPlayerInRange = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            isPlayerInRange = false;
    }
}
