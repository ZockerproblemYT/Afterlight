using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HarvestUI : MonoBehaviour
{
    [Header("References")]
    public RectTransform popupParent;
    public GameObject popupPrefab;

    [Header("Settings")]
    public float floatDistance = 40f;
    public float fadeDuration = 0.4f;
    public float hideDelay = 5f; // ⏱️ jetzt 5 Sekunden statt 10
    public float popupSpacing = 10f;

    private Dictionary<string, HarvestPopup> activePopups = new();

    /// <summary>
    /// Wird von ResourceNode aufgerufen, wenn etwas gesammelt wurde.
    /// </summary>
    public void Show(Item item, int amount)
    {
        if (item == null) return;

        string key = item.name;

        // Prüfen, ob Popup schon existiert
        if (activePopups.TryGetValue(key, out HarvestPopup popup))
        {
            popup.AddAmount(amount);
        }
        else
        {
            // Neues Popup erstellen
            GameObject newPopup = Instantiate(popupPrefab, popupParent);
            newPopup.transform.localScale = Vector3.one;

            popup = newPopup.AddComponent<HarvestPopup>();
            popup.Initialize(this, item, amount, hideDelay, floatDistance, fadeDuration);

            activePopups.Add(key, popup);
            RepositionPopups();
        }
    }

    // Entfernt Popup, wenn es abläuft
    public void RemovePopup(string key)
    {
        if (activePopups.ContainsKey(key))
        {
            activePopups.Remove(key);
            RepositionPopups();
        }
    }

    // Popups vertikal neu anordnen
    private void RepositionPopups()
    {
        float y = 0f;
        foreach (var popup in activePopups.Values)
        {
            var rect = popup.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(0, -y);
            y += rect.rect.height + popupSpacing;
        }
    }
}

/// <summary>
/// Einzelnes Popup mit Stack-Mechanik und Auto-Hide.
/// </summary>
public class HarvestPopup : MonoBehaviour
{
    private TMP_Text text;
    private RawImage icon;
    private CanvasGroup canvasGroup;
    private Item item;
    private int totalAmount;
    private float hideDelay;
    private float fadeDuration;
    private float floatDistance;
    private HarvestUI ui;
    private Coroutine hideCoroutine;

    public void Initialize(HarvestUI ui, Item item, int startAmount, float hideDelay, float floatDistance, float fadeDuration)
    {
        this.ui = ui;
        this.item = item;
        this.totalAmount = startAmount;
        this.hideDelay = hideDelay;
        this.floatDistance = floatDistance;
        this.fadeDuration = fadeDuration;

        text = transform.Find("Text")?.GetComponent<TMP_Text>();
        icon = transform.Find("Icon")?.GetComponent<RawImage>();
        canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        if (text == null || icon == null)
        {
            Debug.LogWarning("⚠️ HarvestPopup benötigt Child-Objekte 'Text' und 'Icon'.");
            Destroy(gameObject);
            return;
        }

        if (item.iconMaterial != null)
        {
            icon.texture = item.iconMaterial.mainTexture;
            icon.material = item.iconMaterial;
        }

        UpdateText();
        StartCoroutine(FadeIn());
        RestartHideTimer();
    }

    public void AddAmount(int amount)
    {
        totalAmount += amount;
        UpdateText();
        RestartHideTimer(); // Reset-Timer bei erneutem Farmen
    }

    private void UpdateText()
    {
        text.text = $"+{totalAmount} {item.itemName}";
    }

    private IEnumerator FadeIn()
    {
        canvasGroup.alpha = 0f;
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, t / fadeDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }

    private IEnumerator FadeOutAndDestroy()
    {
        float t = 0f;
        Vector3 startPos = transform.localPosition;
        Vector3 endPos = startPos + Vector3.up * floatDistance;

        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            float p = t / fadeDuration;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, p);
            transform.localPosition = Vector3.Lerp(startPos, endPos, p);
            yield return null;
        }

        ui.RemovePopup(item.name);
        Destroy(gameObject);
    }

    private void RestartHideTimer()
    {
        if (hideCoroutine != null)
            StopCoroutine(hideCoroutine);

        hideCoroutine = StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(hideDelay);
        StartCoroutine(FadeOutAndDestroy());
    }
}
