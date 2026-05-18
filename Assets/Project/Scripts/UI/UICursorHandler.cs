using UnityEngine;

public class UICursorHandler : MonoBehaviour
{
    public static UICursorHandler Instance { get; private set; }
    public static int OpenUIPanelCount { get; private set; }

    private bool cursorActive;

    public bool IsCursorActive => cursorActive;

    private void Awake()
    {
        if (Instance == null || Instance == this)
        {
            Instance = this;
            ApplyCursorState();
            return;
        }

        Destroy(gameObject);
    }

    private void Update()
    {
        // Fallback, falls ein Panel in der Szene deaktiviert wird, ohne RegisterUIClose() aufzurufen.
        ApplyCursorState();
    }

    public static void RegisterUIOpen()
    {
        OpenUIPanelCount++;
        Debug.Log($"🔓 UI geöffnet – Aktive Panels: {OpenUIPanelCount}");

        if (OpenUIPanelCount > 10)
            Debug.LogWarning("⚠️ OpenUIPanelCount ungewöhnlich hoch – mögliche Doppelregistrierung.");

        Instance?.ApplyCursorState();
    }

    public static void RegisterUIClose()
    {
        OpenUIPanelCount = Mathf.Max(0, OpenUIPanelCount - 1);
        Debug.Log($"🔒 UI geschlossen – Aktive Panels: {OpenUIPanelCount}");
        Instance?.ApplyCursorState();
    }

    private void ApplyCursorState()
    {
        SetCursorActive(OpenUIPanelCount > 0);
    }

    private void SetCursorActive(bool active)
    {
        if (cursorActive == active)
            return;

        Cursor.visible = active;
        Cursor.lockState = active ? CursorLockMode.None : CursorLockMode.Locked;
        cursorActive = active;

        Debug.Log(active
            ? "🖱 Cursor aktiviert – ein UI ist geöffnet."
            : "🖱 Cursor deaktiviert – kein UI offen.");
    }
}
