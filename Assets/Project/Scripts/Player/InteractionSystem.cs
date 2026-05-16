using System.Collections.Generic;
using UnityEngine;

public interface IInteractable
{
    void OnInteract(PlayerInteractor interactor, string actionId);
    IEnumerable<InteractionOption> GetAvailableInteractions(PlayerInteractor interactor);
}

[System.Serializable]
public struct InteractionOption
{
    public string actionId;
    public string label;
    public KeyCode key;

    public InteractionOption(string actionId, string label, KeyCode key)
    {
        this.actionId = actionId;
        this.label = label;
        this.key = key;
    }
}
