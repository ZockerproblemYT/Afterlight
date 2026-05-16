using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class ItemTooltip : MonoBehaviour
{
    public static ItemTooltip Instance { get; private set; }

    [Header("References")]
    public GameObject tooltipPanel;
    public TextMeshProUGUI descriptionText;
    public TextMeshProUGUI actionHintText;
    public CanvasGroup canvasGroup;

    [Header("Position Offset")]
    public Vector2 offset = new Vector2(15f, -15f);

    private RectTransform rectTransform;
    private Coroutine fadeRoutine;

    [HideInInspector]
    public bool isVisible;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (tooltipPanel != null)
            rectTransform = tooltipPanel.GetComponent<RectTransform>();

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        if (tooltipPanel != null)
            tooltipPanel.SetActive(false);
    }

    void Update()
    {
        if (isVisible)
        {
            // Tooltip sichtbar, aber Panel wurde deaktiviert oder zerstört
            if (tooltipPanel == null || !tooltipPanel.activeInHierarchy)
            {
                ForceHide();
                return;
            }

            Vector2 mousePos = Input.mousePosition;
            if (rectTransform != null)
                rectTransform.position = mousePos + offset;
        }
    }

    public void ShowTooltip(Item item)
    {
        if (item == null || tooltipPanel == null || canvasGroup == null) return;

        descriptionText.text = item.description;
        actionHintText.text = item.actionHint;
        ActivateTooltip();
    }

    public void ShowText(string description, string actionHint)
    {
        if (tooltipPanel == null || canvasGroup == null) return;

        descriptionText.text = description;
        actionHintText.text = actionHint;
        ActivateTooltip();
    }

    public void ShowCustom(string description, string hint)
    {
        if (tooltipPanel == null || canvasGroup == null) return;

        descriptionText.text = description;
        actionHintText.text = hint;
        ActivateTooltip();
    }

    public void HideTooltip()
    {
        if (!isVisible || tooltipPanel == null || canvasGroup == null)
            return;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(FadeOut());
    }

    private void ActivateTooltip()
    {
        if (tooltipPanel == null || canvasGroup == null) return;

        tooltipPanel.SetActive(true);

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(FadeIn());
    }

    private IEnumerator FadeIn()
    {
        if (canvasGroup == null) yield break;

        isVisible = true;
        float duration = 0.2f;
        float time = 0f;

        while (time < duration)
        {
            if (canvasGroup == null) yield break;
            time += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, time / duration);
            yield return null;
        }

        canvasGroup.alpha = 1f;
    }

    private IEnumerator FadeOut()
    {
        if (canvasGroup == null) yield break;

        isVisible = false;
        float duration = 0.2f;
        float time = 0f;

        while (time < duration)
        {
            if (canvasGroup == null) yield break;
            time += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, time / duration);
            yield return null;
        }

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        if (tooltipPanel != null)
            tooltipPanel.SetActive(false);
    }

    public void ForceHide()
    {
        // Verhindert, dass Unity-Referenzen angefasst werden, wenn das Objekt zerstört wurde
        if (this == null || tooltipPanel == null || canvasGroup == null)
            return;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        canvasGroup.alpha = 0f;
        tooltipPanel.SetActive(false);
        isVisible = false;
    }

    private void OnDisable()
    {
        // Schutz: falls Tooltip durch Scene-Reload zerstört wird
        if (this == null || tooltipPanel == null || canvasGroup == null)
            return;

        ForceHide();
        Debug.Log("🧹 ItemTooltip automatisch deaktiviert (Panel geschlossen).");
    }
}
