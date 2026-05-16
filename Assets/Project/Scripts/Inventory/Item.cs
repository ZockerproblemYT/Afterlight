using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")]
public class Item : ScriptableObject
{
    [Header("📦 Item Info")]
    public string itemName;
    public Material iconMaterial;
    public ItemType itemType;
    public ResourceToolType toolType = ResourceToolType.Hand;
    [TextArea] public string description;
    public string actionHint;

    [Header("🍎 Consumable Settings")]
    public ConsumableEffect effect = ConsumableEffect.None;
    public int effectValue = 0;

    [Header("⚙️ General Settings")]
    public float value = 0f;
    public int maxStack = 1;

    [Header("🛠 Crafting Info")]
    public bool isCraftable = false;
    public CraftingCategory craftingCategory = CraftingCategory.General;

    [Header("🌍 World Drop Settings")]
    public GameObject dropPrefab;

    [Header("🏗 Building Info")]
    public StructureDefinition buildingDefinition;

    [Header("📘 Blueprint Settings")]
    public Recipe[] unlocksRecipes;
    public bool isEngram = false;
    public Rarity rarity = Rarity.Common;
    public float durabilityMultiplier = 1.0f;
    public float damageMultiplier = 1.0f;
    public float speedMultiplier = 1.0f;

    [Header("🔥 Furnace Settings")]
    [Tooltip("Ist dieses Item als Brennstoff nutzbar?")]
    public bool isFuel = false;

    [Tooltip("Brenndauer in Sekunden (wenn als Brennstoff verwendet).")]
    public float burnTime = 5f;
}

public enum ItemType
{
    Consumable,
    Resource,
    Tool,
    Weapon,
    Clothing,
    Ammunition,
    Structure,
    Blueprint
}

public enum ConsumableEffect
{
    None,
    RestoreHunger,
    RestoreThirst,
    Stamina
}

public enum CraftingCategory
{
    General,
    Weapons,
    Tools,
    Clothing,
    Survival,
    Structure
}

public enum Rarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}
