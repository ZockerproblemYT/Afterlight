using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "NewRecipe", menuName = "Crafting/Recipe")]
public class Recipe : ScriptableObject
{
    [Header("📘 Rezept‑Info")]
    [Tooltip("Name des Rezepts (nur für Anzeige, nicht unbedingt Itemname).")]
    public string recipeName;

    [Tooltip("Item, das durch dieses Rezept erstellt wird.")]
    public Item outputItem;

    [Tooltip("Anzahl der erstellten Items beim Crafting.")]
    public int outputAmount = 1;

    [System.Serializable]
    public class Ingredient
    {
        public Item item;
        public int amount;
    }

    [Header("🧪 Zutaten")]
    [Tooltip("Liste der Zutaten für dieses Rezept.")]
    public Ingredient[] ingredients;

    [Header("🔓 Freischaltung")]
    [FormerlySerializedAs("isUnlocked")]
    [Tooltip("Ob das Rezept beim Spielstart bereits gelernt ist (z. B. Basisrezepte). Research-Regeln liegen auf Blueprint-Items.")]
    public bool learnedAtStart = false;

    [Header("🛠 Crafting‑Bedingungen")]
    [Tooltip("Wo dieses Rezept gecraftet werden kann.")]
    public CraftingStation craftingStation = CraftingStation.Inventory;

    [Header("⏱ Verarbeitung (z. B. Schmelzen)")]
    [Tooltip("Verarbeitungsdauer in Sekunden (nur relevant bei Furnace etc.)")]
    public float processingTime = 5f;
}

public enum CraftingStation
{
    Inventory,
    Campfire,
    Workbench,
    Furnace,
    Anvil
}
