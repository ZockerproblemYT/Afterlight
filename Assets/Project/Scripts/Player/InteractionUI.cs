using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class InteractionUI : MonoBehaviour
{
    public static InteractionUI Instance;

    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Transform container;       // Elternobjekt für alle Buttons
    [SerializeField] private GameObject entryPrefab;    // Einzelner Text+Background

    [Header("Settings")]
    [SerializeField] private float fadeSpeed = 10f;

    private readonly List<GameObject> activeEntries = new();
    private bool visible = false;

    private void Awake()
    {
        Instance = this;
        canvasGroup.alpha = 0f;
        visible = false;
    }

    private void Update()
    {
        float target = visible ? 1f : 0f;
        canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, target, Time.deltaTime * fadeSpeed);
    }

    public void Show(List<InteractionOption> options)
    {
        ClearEntries();

        if (options == null || options.Count == 0)
        {
            Hide();
            return;
        }

        foreach (var opt in options)
        {
            GameObject entry = Instantiate(entryPrefab, container);
            var text = entry.GetComponentInChildren<TextMeshProUGUI>();
            text.text = opt.label;
            activeEntries.Add(entry);
        }

        visible = true;
    }

    public void Hide()
    {
        visible = false;
        ClearEntries();
    }

    private void ClearEntries()
    {
        foreach (var go in activeEntries)
            Destroy(go);
        activeEntries.Clear();
    }
}
