using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
[DisallowMultipleComponent]
public class ResourceNode : MonoBehaviour
{
    [System.Serializable]
    public class Drop
    {
        public Item item;
        public int minAmount = 1;
        public int maxAmount = 1;
        [Range(0f, 1f)] public float chance = 1f;
    }

    [Header("🪓 Benötigtes Werkzeug")]
    public ResourceToolType requiredTool = ResourceToolType.Any;

    [Header("🎁 Mögliche Drops")]
    public List<Drop> drops = new();

    [Header("⚙️ Einstellungen")]
    public float cooldown = 1f;

    private bool canHarvest = true;

    // --- Interaktion über ToolHitbox (z. B. Axt, Spitzhacke) ---
    public void Interact(PlayerEquipment equipment, Inventory inventory)
    {
        if (!canHarvest || equipment == null) return;

        Item item = equipment.GetEquippedItem();

        if (item == null)
        {
            Debug.LogWarning("❗ Kein Tool ausgeruestet!");
            return;
        }

        if (!IsToolAllowed(item.toolType))
        {
            Debug.Log($"🔒 Tool '{item.toolType}' ist nicht erlaubt für '{requiredTool}'");
            return;
        }

        HarvestDrops(inventory, "💎 Tool-Harvest");
    }

    // --- Interaktion per Hand (E-Taste) ---
    public void InteractByPlayer(Inventory inventory)
    {
        if (!canHarvest)
            return;

        if (requiredTool != ResourceToolType.Hand && requiredTool != ResourceToolType.Any)
        {
            Debug.Log("🖐️ Dieser Node kann nicht per Hand geerntet werden.");
            return;
        }

        HarvestDrops(inventory, "🌿 Hand-Pickup");
    }

    // --- Drop-Erzeugung (gemeinsam genutzt) ---
    private void HarvestDrops(Inventory inventory, string debugPrefix)
    {
        if (inventory == null)
        {
            Debug.LogWarning($"{debugPrefix}: Kein Inventar gefunden – Harvest abgebrochen.");
            return;
        }

        bool shouldStartCooldown = false;
        HarvestUI harvestUI = FindAnyObjectByType<HarvestUI>();

        foreach (var drop in drops)
        {
            if (drop.item == null)
            {
                Debug.Log($"{debugPrefix}: Drop ohne Item übersprungen.");
                continue;
            }

            shouldStartCooldown = true;

            if (Random.value > drop.chance)
            {
                Debug.Log($"{debugPrefix}: Kein Drop erhalten ({drop.item.name})");
                continue;
            }

            int amount = Random.Range(drop.minAmount, drop.maxAmount + 1);

            if (!inventory.AddItem(drop.item, amount))
            {
                Debug.LogWarning($"{debugPrefix}: Kein Inventarplatz für {drop.item.name} x{amount}.");
                continue;
            }

            Debug.Log($"{debugPrefix}: {drop.item.name} x{amount}");
            harvestUI?.Show(drop.item, amount);
        }

        if (!shouldStartCooldown)
            return;

        canHarvest = false;
        Invoke(nameof(ResetCooldown), cooldown);
    }

    // --- Hilfsfunktionen ---
    private void ResetCooldown() => canHarvest = true;

    private bool IsToolAllowed(ResourceToolType tool)
    {
        return requiredTool == ResourceToolType.Any || requiredTool == tool;
    }

    // --- Kollision mit ToolHitbox ---
    private void OnTriggerEnter(Collider other)
{
    if (other == null) return;

    GameObject go = other.gameObject;
    if (go == null) return;

    // --- Schutz gegen ungültige oder leere Tags ---
    string tagName = go.tag;
    if (string.IsNullOrEmpty(tagName))
        return;

    // --- Nur reagieren, wenn wirklich ToolHitbox ---
    if (!tagName.Equals("ToolHitbox", System.StringComparison.Ordinal))
        return;

    // --- Optional: Nur reagieren, wenn dieser Node im Resource-Layer ist ---
    if (gameObject.layer != LayerMask.NameToLayer("Resource") &&
        gameObject.layer != LayerMask.NameToLayer("Default"))
        return;

    if (!canHarvest)
    {
        Debug.Log("⛔ Harvest noch im Cooldown.");
        return;
    }

    Debug.Log($"🎯 ToolHitbox '{go.name}' hat ResourceNode '{name}' getroffen.");

    var player = FindAnyObjectByType<PlayerEquipment>();
    var inventory = FindAnyObjectByType<Inventory>();
    Interact(player, inventory);
}

}
