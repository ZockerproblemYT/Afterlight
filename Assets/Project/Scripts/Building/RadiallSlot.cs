using UnityEngine;

[System.Serializable]
public class RadialSlot
{
    public StructureDefinition def;   // Welche Struktur wird platziert?
    public int count;                 // Anzahl dieser Struktur
    public Item sourceItem;           // ← NEU: Das Item, dessen Icon im Menü angezeigt wird

    public bool IsEmpty => def == null || count <= 0;

    public void Clear()
    {
        def = null;
        count = 0;
        sourceItem = null;            // ← NEU: sauber aufräumen
    }
}
