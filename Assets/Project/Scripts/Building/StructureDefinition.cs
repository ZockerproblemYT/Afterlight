using UnityEngine;

public enum StructureType
{
    Foundation,
    Wall,
    Pillar,
    Ceiling,
    Roof,
    Stairs,
    Hatch,
    Window,
    Door,
    Deployable
}

[CreateAssetMenu(fileName = "StructureDefinition", menuName = "Afterlight/Structure Definition")]
public class StructureDefinition : ScriptableObject
{
    [Header("Allgemein")]
    public string structureName = "Neue Struktur";
    public StructureType structureType = StructureType.Foundation;   // 🔹 NEU
    public GameObject prefab;
    public GameObject previewPrefab;

    [Header("Icon (für BuildingMenu)")]
    public Material iconMaterial;

    [Header("Eigenschaften")]
    public float weightPerUnit = 2f;
    public int tier = 0;
    public float replaceRefundFactor = 0.5f;
}
