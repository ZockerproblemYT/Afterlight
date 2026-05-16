using System.Collections.Generic;
using UnityEngine;

public class PlayerEquipment : MonoBehaviour
{
    [System.Serializable]
    public class ToolEntry
    {
        public string itemName;
        public GameObject modelObject;
    }

    [Header("🔧 Zu aktivierende Modelle je nach Item")]
    public List<ToolEntry> tools = new();

    private void Start()
    {
        SetActiveTool(null);
    }

    private void Update()
    {
        for (int i = 0; i < 8; i++)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
            {
                TryEquipItemAtIndex(i);
                break;
            }
        }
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

        string rawName = stack.item.name;
        string cleanName = rawName.Replace("(Clone)", "").Trim();

        Debug.Log($"🛠 Aktiviere Tool: '{cleanName}' aus Hotbar Slot {index}");
        SetActiveTool(cleanName);
    }

    private void SetActiveTool(string itemName)
    {
        foreach (var tool in tools)
        {
            bool shouldBeActive = (tool.itemName == itemName);
            if (tool.modelObject != null)
            {
                tool.modelObject.SetActive(shouldBeActive);
                Debug.Log($"🔧 Tool '{tool.itemName}' → {(shouldBeActive ? "AKTIV" : "deaktiviert")}");
            }
        }
    }

    public string GetEquippedItemName()
    {
        foreach (var tool in tools)
        {
            if (tool.modelObject != null && tool.modelObject.activeSelf)
                return tool.itemName;
        }
        return "";  // kein Werkzeug aktiv → Hand
    }
}
