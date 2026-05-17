using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class LootableItem : MonoBehaviour, IInteractable
{
    [Header("Item Data")]
    public Item itemData; // Das zu lootende Item
    [Min(1)] public int amount = 1;

    [Header("Pickup")]
    [SerializeField] private KeyCode pickupKey = KeyCode.E;

    [Header("World Label")]
    [SerializeField] private TextMeshPro nameAmountLabel;
    [SerializeField] private Vector3 labelOffset = new(0f, 1.25f, 0f);
    [SerializeField] private float labelFontSize = 3f;

    private bool isPlayerInRange = false;
    private Camera mainCamera;

    private void Awake()
    {
        mainCamera = Camera.main;
        EnsureLabel();
        RefreshLabel();
    }

    private void LateUpdate()
    {
        if (nameAmountLabel == null)
            return;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera != null)
            nameAmountLabel.transform.rotation = Quaternion.LookRotation(nameAmountLabel.transform.position - mainCamera.transform.position);
    }

    void Update()
    {
        if (isPlayerInRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            TryPickup();
    }

    public void Initialize(Item item, int stackAmount)
    {
        itemData = item;
        amount = Mathf.Max(1, stackAmount);
        EnsureLabel();
        RefreshLabel();
    }

    public void OnInteract(PlayerInteractor interactor, string actionId)
    {
        if (actionId == "Pickup" || actionId == "Open")
            TryPickup();
    }

    public IEnumerable<InteractionOption> GetAvailableInteractions(PlayerInteractor interactor)
    {
        if (itemData == null)
            yield break;

        yield return new InteractionOption("Pickup", $"{GetDisplayText()} aufheben", pickupKey);
    }

    private void TryPickup()
    {
        Inventory inventory = FindAnyObjectByType<Inventory>();
        if (inventory == null || itemData == null || amount <= 0)
            return;

        bool added = inventory.AddItem(itemData, amount);
        if (!added)
            return;

        Debug.Log($"Item geloott: {GetDisplayText()}");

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

    private void EnsureLabel()
    {
        if (nameAmountLabel != null)
            return;

        var labelObject = new GameObject("ItemNameAmountLabel");
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.localPosition = labelOffset;

        nameAmountLabel = labelObject.AddComponent<TextMeshPro>();
        nameAmountLabel.alignment = TextAlignmentOptions.Center;
        nameAmountLabel.fontSize = labelFontSize;
        nameAmountLabel.color = Color.white;
        nameAmountLabel.textWrappingMode = TextWrappingModes.NoWrap;
        nameAmountLabel.outlineWidth = 0.25f;
        nameAmountLabel.outlineColor = Color.black;
        nameAmountLabel.raycastTarget = false;
    }

    private void RefreshLabel()
    {
        if (nameAmountLabel == null)
            return;

        nameAmountLabel.text = itemData != null ? GetDisplayText() : string.Empty;
    }

    private string GetDisplayText()
    {
        string displayName = string.IsNullOrWhiteSpace(itemData.itemName) ? itemData.name : itemData.itemName;
        return amount > 1 ? $"{displayName} x{amount}" : displayName;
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
