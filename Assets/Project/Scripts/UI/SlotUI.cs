using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class SlotUI : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler
{
    [Header("UI References")]
    public RawImage itemIcon;
    public TextMeshProUGUI amountText;
    [SerializeField] private GameObject highlightObject;

    [Header("Shared Drag Icon (vom UI gesetzt)")]
    [Tooltip("Wird automatisch vom übergeordneten UI (z. B. FurnaceUI, InventoryUI) gesetzt.")]
    public RawImage dragIcon;

    [Header("Runtime Data")]
    public int slotIndex;
    [HideInInspector] public ISlotContainer slotContainer;

    private static ItemStack draggedStack;
    private static SlotUI sourceSlot;
    private static bool isSplitting;
    private static Canvas canvas;

    [SerializeField] private GameObject selectedHighlight;

    private bool isHovered;
    public ItemStack Stack => slotContainer?.GetItemStack(slotIndex);

    private PlayerStats cachedPlayerStats;
    private PlayerController cachedPlayer;
    private ItemTooltip cachedTooltip;

    private void Awake()
    {
        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();

        // Kein automatisches Finden des DragIcons mehr – es wird extern gesetzt
        cachedPlayerStats = FindFirstObjectByType<PlayerStats>();
        cachedPlayer = FindFirstObjectByType<PlayerController>();
        cachedTooltip = FindFirstObjectByType<ItemTooltip>();
    }

    private void OnDestroy()
    {
        if (dragIcon != null)
        {
            dragIcon.gameObject.SetActive(false);
            dragIcon.texture = null;
            dragIcon.material = null;
        }
    }

    private void Update()
    {
        if (!isHovered || Stack?.item == null || Keyboard.current == null)
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
            ConsumeItem();

        if (Keyboard.current.oKey.wasPressedThisFrame)
            DropItem();
    }

    // 🔹 Für UI-Refreshes – nur Anzeige aktualisieren, keine Inventardaten verändern
    public void SetStackSilently(ItemStack newStack)
    {
        UpdateSlotVisuals(newStack);
    }

    // 🔹 Nur für Spieler-Aktionen (DragDrop, ItemMove)
    public void SetStack(ItemStack newStack)
    {
        if (slotContainer == null) return;

        slotContainer.SetItemStack(slotIndex, newStack);
        UpdateSlotVisuals();
        slotContainer.NotifyChange();
    }

    public void ClearSlot()
    {
        if (slotContainer == null) return;

        slotContainer.SetItemStack(slotIndex, null);
        UpdateSlotVisuals();
    }

    private void UpdateSlotVisuals()
    {
        UpdateSlotVisuals(Stack);
    }

    private void UpdateSlotVisuals(ItemStack stack)
    {
        if (stack?.item != null)
        {
            itemIcon.texture = stack.item.iconMaterial?.mainTexture;
            itemIcon.material = stack.item.iconMaterial;
            itemIcon.enabled = true;
            amountText.text = stack.amount > 1 ? stack.amount.ToString() : "";
        }
        else
        {
            itemIcon.enabled = false;
            itemIcon.texture = null;
            itemIcon.material = null;
            amountText.text = "";
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        highlightObject?.SetActive(true);
        if (Stack?.item != null)
            cachedTooltip?.ShowTooltip(Stack.item);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        highlightObject?.SetActive(false);
        cachedTooltip?.HideTooltip();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData == null || eventData.button != PointerEventData.InputButton.Left)
            return;

        if (!IsShiftPressed() || draggedStack?.item != null)
            return;

        TryQuickMoveStack();
    }

    private bool IsShiftPressed()
    {
        if (Keyboard.current == null)
            return false;

        return Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;
    }

    private void TryQuickMoveStack()
    {
        var sourceStack = Stack;
        if (sourceStack?.item == null || sourceStack.amount <= 0 || slotContainer == null)
            return;

        var targetSlots = FindQuickMoveTargetSlots(sourceStack.item);
        if (targetSlots.Count == 0)
        {
            Debug.Log("[QUICK MOVE] Kein Ziel-Container zum Verschieben gefunden.");
            return;
        }

        int remaining = sourceStack.amount;
        int originalAmount = remaining;
        int maxStack = Mathf.Max(1, sourceStack.item.maxStack);
        var changedContainers = new HashSet<ISlotContainer>();

        foreach (var targetSlot in targetSlots)
        {
            if (remaining <= 0)
                break;

            var targetStack = targetSlot.Stack;
            if (targetStack?.item == null || targetStack.item != sourceStack.item || targetStack.amount >= maxStack)
                continue;

            int toAdd = Mathf.Min(maxStack - targetStack.amount, remaining);
            targetStack.amount += toAdd;
            remaining -= toAdd;
            targetSlot.UpdateSlotVisuals();
            changedContainers.Add(targetSlot.slotContainer);
        }

        foreach (var targetSlot in targetSlots)
        {
            if (remaining <= 0)
                break;

            if (targetSlot.Stack?.item != null)
                continue;

            int toAdd = Mathf.Min(maxStack, remaining);
            targetSlot.slotContainer.SetItemStack(targetSlot.slotIndex, new ItemStack(sourceStack.item, toAdd));
            remaining -= toAdd;
            changedContainers.Add(targetSlot.slotContainer);
        }

        if (remaining == originalAmount)
        {
            Debug.Log("[QUICK MOVE] Kein freier Platz im Ziel-Container.");
            return;
        }

        if (remaining <= 0)
            slotContainer.SetItemStack(slotIndex, null);
        else
            sourceStack.amount = remaining;

        UpdateSlotVisuals();
        changedContainers.Add(slotContainer);

        foreach (var container in changedContainers)
            container?.NotifyChange();

        Debug.Log($"[QUICK MOVE] {sourceStack.item.itemName} x{originalAmount - remaining} verschoben.");
    }

    private List<SlotUI> FindQuickMoveTargetSlots(Item item)
    {
        var result = new List<SlotUI>();
        var seenSlots = new HashSet<string>();
        var allSlots = FindObjectsByType<SlotUI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        foreach (var slot in allSlots)
        {
            if (slot == null || slot == this || slot.slotContainer == null || slot.slotContainer == slotContainer)
                continue;

            if (!slot.gameObject.activeInHierarchy || !slot.IsValidQuickMoveTarget(item))
                continue;

            string key = $"{slot.slotContainer.GetHashCode()}:{slot.slotIndex}";
            if (seenSlots.Add(key))
                result.Add(slot);
        }

        result.Sort(CompareQuickMoveTargets);
        return result;
    }

    private int CompareQuickMoveTargets(SlotUI a, SlotUI b)
    {
        int containerPriority = GetTargetContainerPriority(a.slotContainer).CompareTo(GetTargetContainerPriority(b.slotContainer));
        if (containerPriority != 0)
            return containerPriority;

        int stackPriority = GetTargetStackPriority(a).CompareTo(GetTargetStackPriority(b));
        if (stackPriority != 0)
            return stackPriority;

        return GetTargetSlotPriority(a).CompareTo(GetTargetSlotPriority(b));
    }

    private int GetTargetSlotPriority(SlotUI targetSlot)
    {
        if (targetSlot.slotContainer is Inventory inventory && inventory.isPlayerInventory)
            return targetSlot.slotIndex >= 8 ? targetSlot.slotIndex - 8 : 1000 + targetSlot.slotIndex;

        return targetSlot.slotIndex;
    }

    private int GetTargetContainerPriority(ISlotContainer container)
    {
        return container is Inventory inventory && inventory.isPlayerInventory ? 1 : 0;
    }

    private int GetTargetStackPriority(SlotUI targetSlot)
    {
        var targetStack = targetSlot.Stack;
        return targetStack?.item == Stack?.item ? 0 : 1;
    }

    private bool IsValidQuickMoveTarget(Item item)
    {
        if (item == null)
            return false;

        if (slotContainer is Furnace furnace)
        {
            bool isFuelSlot = slotIndex < furnace.fuelSlots.Count;
            return item.isFuel == isFuelSlot;
        }

        return true;
    }

    private void ConsumeItem()
    {
        if (Stack?.item.itemType != ItemType.Consumable)
            return;

        cachedPlayerStats?.ApplyEffect(Stack.item.effect, Stack.item.effectValue);
        Stack.amount--;

        if (Stack.amount <= 0)
            ClearSlot();
        else
            UpdateSlotVisuals();

        slotContainer?.NotifyChange();
    }

    private void DropItem()
    {
        if (Stack?.item == null)
            return;

        var item = Stack.item;
        if (!TrySpawnWorldDrop(new ItemStack(item, 1)))
            return;

        Stack.amount--;

        if (Stack.amount <= 0)
            ClearSlot();
        else
            UpdateSlotVisuals();

        slotContainer?.NotifyChange();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        Debug.Log($"[DRAG] Begin: slotIndex={slotIndex}, container={(slotContainer != null ? slotContainer.GetType().Name : "null")}");

        if (Stack == null || Stack.item == null)
        {
            Debug.LogWarning("[DRAG] ❌ Kein gültiger Stack.");
            return;
        }

        if (dragIcon == null)
        {
            Debug.LogWarning("[DRAG] ❌ dragIcon ist null. Es wurde kein globales Icon gesetzt!");
            return;
        }

        isSplitting = Keyboard.current?.leftShiftKey.isPressed == true;
        sourceSlot = this;

        if (isSplitting && Stack.amount > 1)
        {
            int half = Stack.amount / 2;
            draggedStack = new ItemStack(Stack.item, half);
            Stack.amount -= half;
            UpdateSlotVisuals();
        }
        else
        {
            draggedStack = new ItemStack(Stack.item, Stack.amount);
            ClearSlot();
        }

        SetupDragIcon(draggedStack, eventData);
        slotContainer?.NotifyChange();
    }

    public void OnDrag(PointerEventData eventData)
    {
        UpdateDragPosition(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (dragIcon != null)
        {
            dragIcon.gameObject.SetActive(false);
            dragIcon.texture = null;
            dragIcon.material = null;
            dragIcon.raycastTarget = true;
        }

        if (draggedStack?.item != null)
        {
            Debug.Log($"[DRAG] Stack außerhalb eines Slots losgelassen: {draggedStack.item.itemName} x{draggedStack.amount}");

            if (TrySpawnWorldDrop(draggedStack))
            {
                slotContainer?.NotifyChange();
            }
            else
            {
                ReturnDraggedStackToSource();
            }
        }

        draggedStack = null;
        sourceSlot = null;
        isSplitting = false;
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (draggedStack?.item == null || sourceSlot == null || slotContainer == null)
        {
            Debug.LogWarning("[DROP] ❌ Ungültiger Drop.");
            return;
        }

        if (slotContainer != sourceSlot.slotContainer)
            HandleCrossContainerDrop();
        else
            HandleSameContainerDrop();
    }

    private void HandleCrossContainerDrop()
    {
        var targetStack = slotContainer.GetItemStack(slotIndex);

        if (targetStack == null)
        {
            slotContainer.SetItemStack(slotIndex, new ItemStack(draggedStack.item, draggedStack.amount));
            draggedStack = null;
        }
        else if (targetStack.item == draggedStack.item)
        {
            int space = targetStack.item.maxStack - targetStack.amount;
            int merge = Mathf.Min(space, draggedStack.amount);
            targetStack.amount += merge;
            draggedStack.amount -= merge;
        }

        if (draggedStack != null && draggedStack.amount > 0)
        {
            sourceSlot.slotContainer.SetItemStack(sourceSlot.slotIndex, new ItemStack(draggedStack.item, draggedStack.amount));
        }

        draggedStack = null;

        UpdateSlotVisuals();
        sourceSlot?.UpdateSlotVisuals();
        slotContainer?.NotifyChange();
        sourceSlot?.slotContainer?.NotifyChange();
    }

    private void HandleSameContainerDrop()
    {
        var targetStack = Stack;

        if (targetStack == null)
        {
            slotContainer.SetItemStack(slotIndex, new ItemStack(draggedStack.item, draggedStack.amount));
        }
        else if (targetStack.item == draggedStack.item)
        {
            int space = targetStack.item.maxStack - targetStack.amount;
            int toAdd = Mathf.Min(space, draggedStack.amount);
            targetStack.amount += toAdd;
            draggedStack.amount -= toAdd;

            if (draggedStack.amount > 0)
                sourceSlot.slotContainer.SetItemStack(sourceSlot.slotIndex, new ItemStack(draggedStack.item, draggedStack.amount));
        }
        else
        {
            var temp = Stack;
            slotContainer.SetItemStack(slotIndex, draggedStack);
            sourceSlot.slotContainer.SetItemStack(sourceSlot.slotIndex, temp);
        }

        draggedStack = null;
        UpdateSlotVisuals();
        sourceSlot?.UpdateSlotVisuals();
        slotContainer.NotifyChange();
        sourceSlot?.slotContainer?.NotifyChange();
    }


    private bool TrySpawnWorldDrop(ItemStack stack)
    {
        if (stack?.item?.dropPrefab == null || cachedPlayer == null)
        {
            Debug.LogWarning("[DROP] ❌ Item kann nicht in die Welt gedroppt werden: DropPrefab oder Player fehlt.");
            return false;
        }

        int dropAmount = Mathf.Max(1, stack.amount);
        Vector3 dropPos = GetDropPositionInFrontOfPlayer();
        var drop = Instantiate(stack.item.dropPrefab, dropPos, Quaternion.identity);

        if (!drop.TryGetComponent<LootableItem>(out var lootable))
            lootable = drop.AddComponent<LootableItem>();

        lootable.Initialize(stack.item, dropAmount);

        if (drop.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        return true;
    }

    private Vector3 GetDropPositionInFrontOfPlayer()
    {
        Transform playerTransform = cachedPlayer.transform;
        Vector3 forward = Vector3.ProjectOnPlane(playerTransform.forward, Vector3.up).normalized;

        if (forward.sqrMagnitude < 0.001f)
            forward = playerTransform.forward;

        Vector3 targetPosition = playerTransform.position + forward * 0.75f;
        Vector3 rayStart = targetPosition + Vector3.up * 1.25f;

        if (Physics.Raycast(rayStart, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point + Vector3.up * 0.2f;

        return targetPosition + Vector3.up * 0.2f;
    }

    private void ReturnDraggedStackToSource()
    {
        if (draggedStack?.item == null || sourceSlot?.slotContainer == null)
            return;

        var sourceStack = sourceSlot.slotContainer.GetItemStack(sourceSlot.slotIndex);

        if (sourceStack == null)
        {
            sourceSlot.slotContainer.SetItemStack(sourceSlot.slotIndex, new ItemStack(draggedStack.item, draggedStack.amount));
        }
        else if (sourceStack.item == draggedStack.item)
        {
            sourceStack.amount += draggedStack.amount;
        }
        else
        {
            Debug.LogWarning("[DROP] ❌ Konnte Drag-Stack nicht sauber zurücklegen, weil der Quellslot belegt ist.");
        }

        sourceSlot.UpdateSlotVisuals();
        sourceSlot.slotContainer.NotifyChange();
    }

    private void SetupDragIcon(ItemStack stack, PointerEventData eventData)
    {
        dragIcon.texture = stack.item.iconMaterial?.mainTexture;
        dragIcon.material = stack.item.iconMaterial;
        dragIcon.enabled = true;
        dragIcon.gameObject.SetActive(true);
        dragIcon.raycastTarget = false;

        var text = dragIcon.GetComponentInChildren<TextMeshProUGUI>();
        if (text != null)
            text.text = stack.amount > 1 ? stack.amount.ToString() : "";

        dragIcon.transform.SetParent(canvas.transform, false);
        dragIcon.transform.SetAsLastSibling();
        UpdateDragPosition(eventData);
    }

    private void UpdateDragPosition(PointerEventData eventData)
    {
        if (dragIcon == null || canvas == null || eventData == null)
            return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvas.transform as RectTransform,
            eventData.position,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
            out Vector2 localPos))
        {
            dragIcon.rectTransform.anchoredPosition = localPos + new Vector2(20f, -20f);
        }
    }

    public void SetSelected(bool selected)
    {
        selectedHighlight?.SetActive(selected);
    }
}
