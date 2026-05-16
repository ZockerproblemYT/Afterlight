using UnityEngine;

public class UIInteractionEventBridge : MonoBehaviour
{
    [Tooltip("Optional: Wenn du keinen Manager referenzierst, wird automatisch UIInteractionManager.Instance genutzt.")]
    public UIInteractionManager manager;

    public void OpenPanel(string panelName)
    {
        UIInteractionManager target = manager != null ? manager : UIInteractionManager.Instance;
        if (target != null)
            target.OpenPanelByName(panelName);
        else
            Debug.LogWarning("⚠️ Kein UIInteractionManager gefunden!");
    }
}
