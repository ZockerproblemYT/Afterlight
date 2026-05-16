using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public class UniversalInteractable : MonoBehaviour, IInteractable
{
    [System.Serializable]
    public class InteractAction
    {
        [Header("Action Info")]
        public string actionId = "default";
        public string label = "Press E to interact";
        public KeyCode key = KeyCode.E;

        [Header("UI / Event")]
        [Tooltip("Name des Panels, das beim Interagieren geöffnet oder geschlossen werden soll (optional).")]
        public string panelName;

        [Tooltip("Event, das zusätzlich ausgelöst werden kann.")]
        public UnityEvent onInteract = new UnityEvent();

        [Header("Optional Conditions")]
        public List<Condition> conditions = new();
    }

    [System.Serializable]
    public class Condition
    {
        public MonoBehaviour targetScript;
        public string memberName;
        public string expectedValue = "true";
        public ComparisonType comparison = ComparisonType.Equals;

        public enum ComparisonType { Equals, NotEquals, Greater, Less }

        public bool IsMet()
        {
            if (targetScript == null || string.IsNullOrEmpty(memberName))
                return true;

            System.Type type = targetScript.GetType();
            FieldInfo field = type.GetField(memberName);
            PropertyInfo prop = type.GetProperty(memberName);
            MethodInfo method = type.GetMethod(memberName);

            object value = null;
            if (field != null)
                value = field.GetValue(targetScript);
            else if (prop != null)
                value = prop.GetValue(targetScript);
            else if (method != null && method.ReturnType == typeof(bool))
                value = method.Invoke(targetScript, null);
            else
                return true;

            return Compare(value);
        }

        private bool Compare(object value)
        {
            if (value == null) return false;

            switch (value)
            {
                case bool bVal:
                    bool target = bool.TryParse(expectedValue, out bool t) && t;
                    return comparison == ComparisonType.Equals ? bVal == target :
                           comparison == ComparisonType.NotEquals ? bVal != target : bVal == target;

                case int iVal:
                    if (!int.TryParse(expectedValue, out int iT)) return false;
                    return comparison switch
                    {
                        ComparisonType.Equals => iVal == iT,
                        ComparisonType.NotEquals => iVal != iT,
                        ComparisonType.Greater => iVal > iT,
                        ComparisonType.Less => iVal < iT,
                        _ => false
                    };

                case float fVal:
                    if (!float.TryParse(expectedValue, out float fT)) return false;
                    return comparison switch
                    {
                        ComparisonType.Equals => Mathf.Approximately(fVal, fT),
                        ComparisonType.NotEquals => !Mathf.Approximately(fVal, fT),
                        ComparisonType.Greater => fVal > fT,
                        ComparisonType.Less => fVal < fT,
                        _ => false
                    };

                case string sVal:
                    return comparison == ComparisonType.Equals ? sVal == expectedValue :
                           comparison == ComparisonType.NotEquals ? sVal != expectedValue : false;

                default:
                    return false;
            }
        }
    }

    [Header("Available Actions")]
    public List<InteractAction> actions = new();

    public IEnumerable<InteractionOption> GetAvailableInteractions(PlayerInteractor interactor)
    {
        foreach (var act in actions)
        {
            if (AreConditionsMet(act))
            {
                Debug.Log($"✅ Aktion verfügbar: {act.label} (ID: {act.actionId}, Key: {act.key})");
                yield return new InteractionOption(act.actionId, act.label, act.key);
            }
        }
    }

    public void OnInteract(PlayerInteractor interactor, string actionId)
    {
        Debug.Log($"🟣 UniversalInteractable.OnInteract() → Objekt: {name}, actionId: '{actionId}'");

        foreach (var act in actions)
        {
            if (act.actionId == actionId)
            {
                Debug.Log($"   ✅ Match gefunden! PanelName = '{act.panelName}'");

                // Falls ein UI-Panel definiert ist
                if (!string.IsNullOrEmpty(act.panelName))
                {
                    if (UIInteractionManager.Instance != null)
                    {
                        UIInteractionManager.Instance.OpenPanelByName(act.panelName);
                        Debug.Log($"   📂 UI Panel '{act.panelName}' wird geöffnet.");

                        // Wenn es sich um einen Furnace handelt
                        if (act.panelName.ToLower().Contains("furnace"))
                        {
                            var furnaceUI = Object.FindFirstObjectByType<FurnaceUI>();
                            var furnace = GetComponent<Furnace>();

                            if (furnaceUI != null && furnace != null)
                            {
                                furnaceUI.BindFurnace(furnace);
                                Debug.Log("   🔥 FurnaceUI wurde erfolgreich mit dem Furnace verbunden.");
                            }
                            else
                            {
                                Debug.LogWarning("⚠️ FurnaceUI oder Furnace konnte nicht gefunden werden.");
                            }
                        }
                    }
                    else
                    {
                        Debug.LogWarning("⚠️ Kein UIInteractionManager vorhanden.");
                    }
                }

                act.onInteract?.Invoke();
                return;
            }
        }

        Debug.LogWarning($"❌ Keine passende Action für actionId '{actionId}' auf {name} gefunden.");
    }

    private bool AreConditionsMet(InteractAction action)
    {
        foreach (var cond in action.conditions)
        {
            if (!cond.IsMet()) return false;
        }
        return true;
    }
}
