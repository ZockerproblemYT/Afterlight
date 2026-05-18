using System.Collections.Generic;
using UnityEngine;

public class PlayerEquipment : MonoBehaviour
{
    [System.Serializable]
    public class ToolEntry
    {
        public Item item;
        public string itemName;
        public GameObject modelObject;
    }

    [Header("Equipped Prefab Settings")]
    [Tooltip("Parent/Sockel fuer automatisch gespawnte equippedPrefab-Objekte. Wenn leer, wird dieses GameObject verwendet.")]
    public Transform equipmentSocket;

    [Header("🔧 Zu aktivierende Modelle je nach Item")]
    [Tooltip("Legacy-Fallback fuer bereits in der Szene platzierte Tool-/Waffen-Modelle.")]
    public List<ToolEntry> tools = new();

    private readonly Dictionary<Item, GameObject> spawnedPrefabs = new();
    private HotbarUI subscribedHotbar;
    private Item equippedItem;

    private void OnEnable()
    {
        TrySubscribeToHotbar();
    }

    private void Start()
    {
        TrySubscribeToHotbar();
        RefreshCurrentSelection();
    }

    private void Update()
    {
        TrySubscribeToHotbar();
    }

    private void OnDisable()
    {
        UnsubscribeFromHotbar();
    }

    private void TrySubscribeToHotbar()
    {
        var hotbar = HotbarUI.Instance;
        if (hotbar == null || hotbar == subscribedHotbar)
            return;

        UnsubscribeFromHotbar();
        subscribedHotbar = hotbar;
        subscribedHotbar.OnSelectedSlotChanged += TryEquipItemAtIndex;
        RefreshCurrentSelection();
    }

    private void RefreshCurrentSelection()
    {
        if (subscribedHotbar != null && subscribedHotbar.SelectedIndex >= 0)
            TryEquipItemAtIndex(subscribedHotbar.SelectedIndex);
        else
            SetActiveTool(null);
    }

    private void UnsubscribeFromHotbar()
    {
        if (subscribedHotbar == null)
            return;

        subscribedHotbar.OnSelectedSlotChanged -= TryEquipItemAtIndex;
        subscribedHotbar = null;
    }

    private void TryEquipItemAtIndex(int index)
    {
        var slot = HotbarUI.Instance?.GetSlot(index);
        var stack = slot?.Stack;
        if (stack?.item == null)
        {
            Debug.Log($"🧤 Kein Item in Hotbar Slot {index} – Hand aktiv");
            SetActiveTool(null);
            return;
        }

        Debug.Log($"🛠 Aktiviere Item: '{GetItemDisplayName(stack.item)}' aus Hotbar Slot {index}");
        SetActiveTool(stack.item);
    }

    private void SetActiveTool(Item item)
    {
        equippedItem = item;

        foreach (var spawned in spawnedPrefabs.Values)
        {
            if (spawned != null)
                spawned.SetActive(false);
        }

        bool prefabActivated = TryActivateEquippedPrefab(item);

        foreach (var tool in tools)
        {
            bool shouldBeActive = !prefabActivated && DoesEntryMatchItem(tool, item);
            if (tool.modelObject != null)
            {
                tool.modelObject.SetActive(shouldBeActive);
                Debug.Log($"🔧 Tool '{tool.itemName}' → {(shouldBeActive ? "AKTIV" : "deaktiviert")}");
            }
        }
    }

    private bool TryActivateEquippedPrefab(Item item)
    {
        if (item == null || item.equippedPrefab == null)
            return false;

        if (!spawnedPrefabs.TryGetValue(item, out GameObject instance) || instance == null)
        {
            Transform parent = equipmentSocket != null ? equipmentSocket : transform;
            instance = Instantiate(item.equippedPrefab, parent);
            instance.name = item.equippedPrefab.name;
            spawnedPrefabs[item] = instance;
        }

        instance.SetActive(true);
        return true;
    }

    private bool DoesEntryMatchItem(ToolEntry tool, Item item)
    {
        if (tool == null || item == null)
            return false;

        if (tool.item == item)
            return true;

        if (string.IsNullOrWhiteSpace(tool.itemName))
            return false;

        return tool.itemName == GetItemDisplayName(item) || tool.itemName == item.name.Replace("(Clone)", "").Trim();
    }

    private string GetItemDisplayName(Item item)
    {
        if (item == null)
            return "";

        if (!string.IsNullOrWhiteSpace(item.itemName))
            return item.itemName;

        return item.name.Replace("(Clone)", "").Trim();
    }

    public Item GetEquippedItem()
    {
        return equippedItem;
    }

    public string GetEquippedItemName()
    {
        return GetItemDisplayName(equippedItem);
    }
}
