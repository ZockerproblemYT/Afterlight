using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class FurnaceUI : MonoBehaviour
{
    [Header("📦 Slot Prefabs & Eltern")]
    public GameObject slotUIPrefab;
    public Transform fuelParent;
    public Transform processParent;

    [Header("🔥 Ofen Referenz (runtime)")]
    public Furnace connectedFurnace;

    [Header("⚙️ Optional: Steuerung")]
    public Button processButton;

    private readonly List<SlotUI> fuelSlotUIs = new();
    private readonly List<SlotUI> processSlotUIs = new();

    private bool hasInitializedSlots = false;
    private Furnace slotOwner;

    private void Awake()
    {
        BindProcessButton();
    }

    public void BindFurnace(Furnace furnace)
    {
        if (furnace == null)
        {
            Debug.LogError("[FurnaceUI] BindFurnace called with null furnace!");
            return;
        }

        bool furnaceChanged = connectedFurnace != furnace;

        connectedFurnace = furnace;
        connectedFurnace.RegisterUI(this);

        if (!hasInitializedSlots || furnaceChanged || slotOwner != connectedFurnace)
        {
            GenerateSlots();
            hasInitializedSlots = true;
            slotOwner = connectedFurnace;
        }
        else
        {
            RebindSlots();
        }

        UpdateUI();
        StartCoroutine(AssignDragIconDelayed());
    }

    private void GenerateSlots()
    {
        if (slotUIPrefab == null || fuelParent == null || processParent == null)
        {
            Debug.LogError("[FurnaceUI] SlotUIPrefab or parent Transforms are not assigned!");
            return;
        }

        if (connectedFurnace == null)
        {
            Debug.LogError("[FurnaceUI] connectedFurnace is null in GenerateSlots!");
            return;
        }

        fuelSlotUIs.Clear();
        processSlotUIs.Clear();

        foreach (Transform child in fuelParent)
            Destroy(child.gameObject);
        foreach (Transform child in processParent)
            Destroy(child.gameObject);

        for (int i = 0; i < connectedFurnace.fuelSlots.Count; i++)
        {
            GameObject go = Instantiate(slotUIPrefab, fuelParent);
            SlotUI slotUI = go.GetComponent<SlotUI>();
            slotUI.slotIndex = i;
            slotUI.slotContainer = connectedFurnace;
            fuelSlotUIs.Add(slotUI);
            go.name = $"FuelSlot_{i}";
        }

        for (int j = 0; j < connectedFurnace.processSlots.Count; j++)
        {
            GameObject go = Instantiate(slotUIPrefab, processParent);
            SlotUI slotUI = go.GetComponent<SlotUI>();
            slotUI.slotIndex = j + connectedFurnace.fuelSlots.Count;
            slotUI.slotContainer = connectedFurnace;
            processSlotUIs.Add(slotUI);
            go.name = $"ProcessSlot_{j}";
        }

        Debug.Log($"[FurnaceUI] Slots generated successfully: Fuel={fuelSlotUIs.Count}, Process={processSlotUIs.Count}");
    }

    private void RebindSlots()
    {
        foreach (var slot in fuelSlotUIs)
            slot.slotContainer = connectedFurnace;

        foreach (var slot in processSlotUIs)
            slot.slotContainer = connectedFurnace;
    }

    private IEnumerator AssignDragIconDelayed()
    {
        yield return null;

        RawImage dragIcon = null;

        foreach (var icon in Resources.FindObjectsOfTypeAll<RawImage>())
        {
            if (icon.name == "DragIcon")
            {
                dragIcon = icon;
                break;
            }
        }

        if (dragIcon == null)
        {
            Debug.LogWarning("[FurnaceUI] ❌ DragIcon konnte nachträglich nicht gefunden werden.");
            yield break;
        }

        foreach (var slot in fuelSlotUIs)
            slot.dragIcon = dragIcon;

        foreach (var slot in processSlotUIs)
            slot.dragIcon = dragIcon;

        Debug.Log("[FurnaceUI] ✅ DragIcon erfolgreich an alle Slots zugewiesen (inkl. inaktiver Objekte).");
    }

    private void BindProcessButton()
    {
        if (processButton == null) return;

        processButton.onClick.AddListener(() =>
        {
            if (connectedFurnace != null)
            {
                connectedFurnace.ManualProcess();
            }
            else
            {
                Debug.LogWarning("[FurnaceUI] Process button clicked but connectedFurnace is null.");
            }
        });
    }

    public void UpdateUI()
    {
        if (connectedFurnace == null)
        {
            Debug.LogWarning("[FurnaceUI] UpdateUI called but connectedFurnace is null.");
            return;
        }

        foreach (var slotUI in fuelSlotUIs)
        {
            var stack = connectedFurnace.GetItemStack(slotUI.slotIndex);
            slotUI.SetStackSilently(stack);
        }

        foreach (var slotUI in processSlotUIs)
        {
            var stack = connectedFurnace.GetItemStack(slotUI.slotIndex);
            slotUI.SetStackSilently(stack);
        }
    }
}
