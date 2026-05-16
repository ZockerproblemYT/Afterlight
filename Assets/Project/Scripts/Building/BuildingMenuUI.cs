using UnityEngine;
using UnityEngine.UI;

public class BuildingMenuUI : MonoBehaviour
{
    [Header("UI References")]
    public Canvas canvas;
    public RectTransform center;
    public RawImage[] slotImages;

    [Header("Settings")]
    public Color defaultColor = new Color(1, 1, 1, 0.3f);
    public Color highlightColor = new Color(1, 1, 1, 0.9f);

    public int highlightedIndex { get; private set; } = -1;
    public bool IsOpen => canvas && canvas.enabled;

    private bool wasCursorRegistered = false;

    void Start()
    {
        if (canvas) canvas.enabled = false;

        foreach (var img in slotImages)
        {
            if (img != null)
                img.color = defaultColor;
        }
    }

    // 👇 RadialInventory-kompatible Methode (öffnet/schließt Menü)
    public void Show(bool state)
    {
        if (!canvas) return;

        if (state)
            Open();
        else
            Close();
    }

    // 👇 RadialInventory-kompatible Methode (setzt Highlight direkt)
    public void HighlightSlot(int index)
    {
        Highlight(index);
    }

    public void Open()
    {
        if (!canvas) return;
        canvas.enabled = true;
        highlightedIndex = -1;
        ResetColors();

        if (!wasCursorRegistered)
        {
            UICursorHandler.RegisterUIOpen();
            wasCursorRegistered = true;
        }

        Debug.Log("📂 BuildingMenu geöffnet – Cursor aktiviert.");
    }

    public void Close()
    {
        if (!canvas) return;
        canvas.enabled = false;
        highlightedIndex = -1;
        ResetColors();

        if (wasCursorRegistered)
        {
            UICursorHandler.RegisterUIClose();
            wasCursorRegistered = false;
        }

        Debug.Log("📁 BuildingMenu geschlossen – Cursor deaktiviert.");
    }

    public void UpdateHighlight()
    {
        if (!IsOpen || center == null) return;

        Vector2 mouse = Input.mousePosition;
        Vector2 centerPos = RectTransformUtility.WorldToScreenPoint(null, center.position);
        Vector2 dir = mouse - centerPos;

        if (dir.sqrMagnitude < 400f)
        {
            Highlight(-1);
            return;
        }

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        if (angle < 0) angle += 360f;

        int index = Mathf.RoundToInt(angle / 45f) % 8;
        Highlight(index);
    }

    void Highlight(int index)
    {
        if (highlightedIndex == index) return;

        highlightedIndex = index;
        ResetColors();

        if (index >= 0 && index < slotImages.Length && slotImages[index] != null)
            slotImages[index].color = highlightColor;
    }

    void ResetColors()
    {
        foreach (var img in slotImages)
        {
            if (img != null)
                img.color = defaultColor;
        }
    }
}
