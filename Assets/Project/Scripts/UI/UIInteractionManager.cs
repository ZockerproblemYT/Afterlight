using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class UIInteractionManager : MonoBehaviour
{
    public static UIInteractionManager Instance;

    [Header("References")]
    public RectTransform inventoryPanel;

    [Tooltip("Nur diese Children des InventoryPanels werden beim Öffnen aktiviert")]
    public List<RectTransform> visibleInventoryChildren = new List<RectTransform>();

    [System.Serializable]
    public class UIPanelEntry
    {
        [Tooltip("Der Name, mit dem dieses Panel geöffnet werden kann (z. B. 'Chest', 'Workbench')")]
        public string panelName;

        [Tooltip("Referenz auf das eigentliche UI‑Panel")]
        public RectTransform panel;

        [Tooltip("Andere Child‑Panels, die gleichzeitig mit geöffnet werden sollen")]
        public List<RectTransform> additionalPanelsToOpen = new List<RectTransform>();

        [Tooltip("Wenn aktiv, bleiben andere Panels beim Öffnen dieses Panels offen")]
        public bool keepOtherPanelsOpen = false;
    }

    [Header("Configurable Panels")]
    public List<UIPanelEntry> extraPanels = new List<UIPanelEntry>();

    [Header("Animation Settings")]
    public float slideDuration = 0.25f;
    public float slideDistance = 450f;
    [Range(0.5f, 1f)] public float minimizedScale = 0.85f;
    public float fadeDuration = 0.2f;

    private RectTransform currentExtraPanel;
    private Vector2 inventoryStartPos;
    private Vector3 inventoryStartScale;
    private Coroutine activeSlideCoroutine;
    private Coroutine activeFadeCoroutine;
    private bool isOpen = false;

    private PlayerController cachedPlayer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (inventoryPanel == null)
        {
            Debug.LogError("❌ InventoryPanel ist nicht zugewiesen!");
            return;
        }

        inventoryStartPos = inventoryPanel.anchoredPosition;
        inventoryStartScale = inventoryPanel.localScale;
        AutoIncludeInventoryChild("CharacterPanel");
        AutoIncludeInventoryChild("TabButtons");

        foreach (var entry in extraPanels)
        {
            if (entry.panel != null)
                entry.panel.gameObject.SetActive(false);

            foreach (var add in entry.additionalPanelsToOpen)
                if (add != null)
                    add.gameObject.SetActive(false);
        }

        SetInventoryChildrenActive(false);
        inventoryPanel.gameObject.SetActive(false);

        cachedPlayer = FindFirstObjectByType<PlayerController>(); // ✅ Neue Methode
    }

    public bool IsAnyPanelOpen()
    {
        // Prüfe Inventarhauptpanel
        if (inventoryPanel != null && inventoryPanel.gameObject.activeSelf)
            return true;

        if (isOpen)
            return true;

        return extraPanels.Any(p =>
            (p.panel != null && p.panel.gameObject.activeSelf) ||
            p.additionalPanelsToOpen.Any(add => add != null && add.gameObject.activeSelf)
        );
    }

    public void TogglePanelByName(string name)
    {
        if (isOpen && currentExtraPanel != null && currentExtraPanel.name == name)
        {
            CloseAll();
            return;
        }

        OpenPanelByName(name);
    }

    public void OpenPanelByName(string name)
    {
        var entry = extraPanels.Find(p => p.panelName == name);
        if (entry == null || entry.panel == null)
        {
            Debug.LogWarning($"❌ Kein gültiges Panel mit Namen '{name}' gefunden!");
            return;
        }

        if (!entry.keepOtherPanelsOpen)
            CloseOtherPanels(entry);

        OpenPanel(entry.panel);

        foreach (var add in entry.additionalPanelsToOpen)
        {
            if (add != null)
            {
                add.gameObject.SetActive(true);
                StartFade(add, true);
            }
        }

        if (name.ToLower().Contains("chest"))
        {
            TryBindChestInventory();
        }

        SetCursorAndCameraState(true);
    }

    public void OpenPanelByNameWithContext(string name, Furnace furnace)
    {
        var entry = extraPanels.Find(p => p.panelName == name);
        if (entry == null || entry.panel == null)
        {
            Debug.LogWarning($"❌ Kein gültiges Panel mit Namen '{name}' gefunden!");
            return;
        }

        if (!entry.keepOtherPanelsOpen)
            CloseOtherPanels(entry);

        OpenPanel(entry.panel);

        BindFurnaceUI(entry, furnace);

        foreach (var add in entry.additionalPanelsToOpen)
        {
            if (add != null)
            {
                add.gameObject.SetActive(true);
                StartFade(add, true);
            }
        }

        SetCursorAndCameraState(true);
    }

    private void CloseOtherPanels(UIPanelEntry activeEntry)
    {
        foreach (var other in extraPanels)
        {
            if (other == activeEntry)
                continue;

            if (other.panel != null)
                other.panel.gameObject.SetActive(false);

            foreach (var add in other.additionalPanelsToOpen)
                if (add != null)
                    add.gameObject.SetActive(false);
        }
    }

    private void BindFurnaceUI(UIPanelEntry entry, Furnace furnace)
    {
        if (entry == null || furnace == null)
            return;

        var furnaceUI = entry.panel != null ? entry.panel.GetComponentInChildren<FurnaceUI>(true) : null;

        if (furnaceUI == null)
        {
            foreach (var add in entry.additionalPanelsToOpen)
            {
                if (add == null)
                    continue;

                furnaceUI = add.GetComponentInChildren<FurnaceUI>(true);
                if (furnaceUI != null)
                    break;
            }
        }

        if (furnaceUI == null)
        {
            Debug.LogWarning($"⚠️ Kein FurnaceUI im Panel '{entry.panelName}' gefunden.");
            return;
        }

        furnaceUI.BindFurnace(furnace);
    }

    private void TryBindChestInventory()
    {
        var grids = Resources.FindObjectsOfTypeAll<InventoryGridUI>();
        var chestGrid = grids.FirstOrDefault(g => g.gridType == InventoryGridUI.GridType.Container);
        if (chestGrid == null) return;

        var allInventories = Resources.FindObjectsOfTypeAll<Inventory>();
        var chestInventory = allInventories.FirstOrDefault(inv => inv.name.ToLower().Contains("chest"));
        if (chestInventory == null) return;

        chestGrid.SetInventory(chestInventory);
    }

    private void OpenPanel(RectTransform panel)
    {
        if (inventoryPanel != null && !inventoryPanel.gameObject.activeSelf)
        {
            SetInventoryChildrenActive(true);
            inventoryPanel.gameObject.SetActive(true);
        }

        if (isOpen && currentExtraPanel == panel)
        {
            CloseAll();
            return;
        }

        if (isOpen && currentExtraPanel != panel)
        {
            CloseAllImmediate();
        }

        currentExtraPanel = panel;
        currentExtraPanel.gameObject.SetActive(true);
        StartFade(panel, true);
        isOpen = true;

        if (activeSlideCoroutine != null) StopCoroutine(activeSlideCoroutine);
        activeSlideCoroutine = StartCoroutine(SlideAndScaleInventory(
            inventoryStartPos,
            inventoryStartPos - new Vector2(slideDistance, 0),
            inventoryStartScale,
            Vector3.one * minimizedScale
        ));
    }

    public void CloseAll()
    {
        if (!isOpen && (inventoryPanel == null || !inventoryPanel.gameObject.activeSelf))
            return;

        isOpen = false;

        foreach (var entry in extraPanels)
        {
            if (entry.panel != null)
                entry.panel.gameObject.SetActive(false);

            foreach (var add in entry.additionalPanelsToOpen)
                if (add != null)
                    add.gameObject.SetActive(false);
        }

        if (activeSlideCoroutine != null) StopCoroutine(activeSlideCoroutine);
        activeSlideCoroutine = StartCoroutine(SlideAndScaleInventory(
            inventoryPanel.anchoredPosition,
            inventoryStartPos,
            inventoryPanel.localScale,
            inventoryStartScale,
            () =>
            {
                SetInventoryChildrenActive(false);
                inventoryPanel.gameObject.SetActive(false);
                SetCursorAndCameraState(false);
                ItemTooltip.Instance?.ForceHide();
            }
        ));
    }

    private void CloseAllImmediate()
    {
        inventoryPanel.anchoredPosition = inventoryStartPos;
        inventoryPanel.localScale = inventoryStartScale;

        foreach (var entry in extraPanels)
        {
            if (entry.panel != null)
                entry.panel.gameObject.SetActive(false);

            foreach (var add in entry.additionalPanelsToOpen)
                if (add != null)
                    add.gameObject.SetActive(false);
        }

        SetInventoryChildrenActive(false);
        inventoryPanel.gameObject.SetActive(false);
        currentExtraPanel = null;
        isOpen = false;

        SetCursorAndCameraState(false);
        ItemTooltip.Instance?.ForceHide();
    }

    private void SetInventoryChildrenActive(bool active)
    {
        foreach (Transform child in inventoryPanel)
        {
            bool shouldBeActive = active && visibleInventoryChildren.Contains(child as RectTransform);
            child.gameObject.SetActive(shouldBeActive);
        }
    }

    private void AutoIncludeInventoryChild(string childName)
    {
        if (inventoryPanel == null)
            return;

        Transform child = inventoryPanel.Find(childName);
        RectTransform rect = child as RectTransform;
        if (rect != null && !visibleInventoryChildren.Contains(rect))
            visibleInventoryChildren.Add(rect);
    }

    private IEnumerator SlideAndScaleInventory(Vector2 fromPos, Vector2 toPos, Vector3 fromScale, Vector3 toScale, System.Action onComplete = null)
    {
        float t = 0;
        while (t < slideDuration)
        {
            t += Time.deltaTime;
            float p = Mathf.SmoothStep(0, 1, t / slideDuration);
            inventoryPanel.anchoredPosition = Vector2.Lerp(fromPos, toPos, p);
            inventoryPanel.localScale = Vector3.Lerp(fromScale, toScale, p);
            yield return null;
        }

        inventoryPanel.anchoredPosition = toPos;
        inventoryPanel.localScale = toScale;
        onComplete?.Invoke();
    }

    private void StartFade(RectTransform panel, bool fadeIn)
    {
        if (activeFadeCoroutine != null)
            StopCoroutine(activeFadeCoroutine);
        activeFadeCoroutine = StartCoroutine(FadePanel(panel, fadeIn));
    }

    private IEnumerator FadePanel(RectTransform panel, bool fadeIn)
    {
        CanvasGroup cg = panel.GetComponent<CanvasGroup>();
        if (cg == null)
            cg = panel.gameObject.AddComponent<CanvasGroup>();

        float startAlpha = fadeIn ? 0f : 1f;
        float endAlpha = fadeIn ? 1f : 0f;
        float t = 0f;

        if (fadeIn)
        {
            cg.alpha = 0f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
            panel.gameObject.SetActive(true);
        }

        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.Lerp(startAlpha, endAlpha, t / fadeDuration);
            yield return null;
        }

        cg.alpha = endAlpha;

        if (!fadeIn)
        {
            cg.interactable = false;
            cg.blocksRaycasts = false;
            panel.gameObject.SetActive(false);
        }
    }

    private void SetCursorAndCameraState(bool uiOpen)
    {
        if (cachedPlayer == null)
            cachedPlayer = FindFirstObjectByType<PlayerController>(); // ✅ ebenfalls aktualisiert

        if (uiOpen)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            if (cachedPlayer != null)
                cachedPlayer.enabled = false;
        }
        else
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;

            if (cachedPlayer != null)
                cachedPlayer.enabled = true;
        }
    }

    public bool IsOpen => isOpen;
}
