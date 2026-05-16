using UnityEngine;

/// <summary>
/// Definiert eine gemeinsame Schnittstelle für alle Container,
/// die Item‑Stacks in Slots verwalten können (z. B. Inventare, Öfen, Truhen).
/// </summary>
public interface ISlotContainer
{
    /// <summary>
    /// Gibt den ItemStack an einem bestimmten Slot zurück.
    /// </summary>
    /// <param name="index">Index des Slots</param>
    /// <returns>ItemStack oder null, falls leer/ungültig</returns>
    ItemStack GetItemStack(int index);

    /// <summary>
    /// Setzt den angegebenen ItemStack in den Slot.
    /// </summary>
    /// <param name="index">Index des Slots</param>
    /// <param name="stack">ItemStack (oder null, um Slot zu leeren)</param>
    void SetItemStack(int index, ItemStack stack);

    /// <summary>
    /// Löst ein Update aus, wenn sich der Inhalt geändert hat.
    /// </summary>
    void NotifyChange();
}
