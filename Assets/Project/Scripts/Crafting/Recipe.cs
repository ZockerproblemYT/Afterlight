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

    [Header("🔓 Freischaltung & Research")]
    [FormerlySerializedAs("isUnlocked")]
    [Tooltip("Ob das Rezept beim Spielstart bereits gelernt ist (z. B. Basisrezepte).")]
    public bool learnedAtStart = false;

    [Tooltip("Ob ein nicht gelerntes Rezept im Research-Panel auftaucht und dort erforscht werden kann.")]
    public bool canBeResearched = true;

    [Tooltip("Kategorie, unter der das Rezept im Research-Panel einsortiert wird.")]
    public ResearchCategory researchCategory = ResearchCategory.Basics;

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

public enum ResearchCategory
{
    Basics,
    Tools,
    Building,
    CraftingStations,
    Resources,
    Weapons,
    Armor,
    Other
}
