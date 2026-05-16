using UnityEngine;

public class UICursorHandler : MonoBehaviour
{
    public static UICursorHandler Instance { get; private set; }

    private bool cursorActive = false;
    public static int OpenUIPanelCount = 0;

    public bool IsCursorActive => cursorActive;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Update()
    {
        bool anyPanelOpen = OpenUIPanelCount > 0;

        if (anyPanelOpen && !cursorActive)
        {
            EnableCursor();
        }
        else if (!anyPanelOpen && cursorActive)
        {
            DisableCursor();
        }
    }

    private void EnableCursor()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        cursorActive = true;
        Debug.Log("🖱 Cursor aktiviert – ein UI ist geöffnet.");
    }

    private void DisableCursor()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        cursorActive = false;
        Debug.Log("🖱 Cursor deaktiviert – kein UI offen.");
    }

    private static void UpdateCursorState()
    {
        if (Instance == null)
        {
            Debug.LogWarning("⚠️ Kein UICursorHandler (Instance) gefunden!");
            return;
        }

        bool shouldEnable = OpenUIPanelCount > 0;

        if (shouldEnable && !Instance.cursorActive)
        {
            Instance.CursorEnable();
        }
        else if (!shouldEnable && Instance.cursorActive)
        {
            Instance.CursorDisable();
        }
    }

    public static void RegisterUIOpen()
    {
        OpenUIPanelCount++;
        Debug.Log($"🔓 UI geöffnet – Aktive Panels: {OpenUIPanelCount}");
        if (OpenUIPanelCount > 10)
            Debug.LogWarning("⚠️ OpenUIPanelCount ungewöhnlich hoch – mögliche Doppelregistrierung.");
        UpdateCursorState();
    }

    public static void RegisterUIClose()
    {
        OpenUIPanelCount = Mathf.Max(0, OpenUIPanelCount - 1);
        Debug.Log($"🔒 UI geschlossen – Aktive Panels: {OpenUIPanelCount}");
        UpdateCursorState();
    }

    private void CursorEnable()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        cursorActive = true;
        Debug.Log("🖱 Cursor aktiviert (UpdateCursorState).");
    }

    private void CursorDisable()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        cursorActive = false;
        Debug.Log("🖱 Cursor deaktiviert (UpdateCursorState).");
    }
}
