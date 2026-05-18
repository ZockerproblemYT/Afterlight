using System.Collections;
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

    [Header("Required Tool")]
    public ResourceToolType requiredTool = ResourceToolType.Any;

    [Header("Possible Drops")]
    public List<Drop> drops = new();

    [Header("Settings")]
    public float cooldown = 1f;
    public int maxHealth = 5;
    public float respawnTime = 45f;
    public float depletionAnimationTime = 1.2f;

    private bool canHarvest = true;
    private HarvestUI harvestUI;
    private Collider interactionCollider;
    private readonly List<Collider> resourceColliders = new();
    private Renderer[] renderers;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Vector3 startScale;
    private int currentHealth;

    private void Awake()
    {
        EnsureUsableCollider();
        CacheInitialState();
    }

    private void EnsureUsableCollider()
    {
        Collider existingCollider = GetComponent<Collider>();
        bool needsGeneratedCollider = existingCollider == null ||
                                      (existingCollider is MeshCollider emptyMeshCollider && emptyMeshCollider.sharedMesh == null);

        if (!needsGeneratedCollider)
        {
            existingCollider.isTrigger = requiredTool == ResourceToolType.Hand;
            interactionCollider = existingCollider;
            return;
        }

        // Avoid assigning/cooking visual meshes at runtime. Large imported tree/rock meshes can
        // make the editor unstable when Unity has to build physics data during scene load.
        if (existingCollider != null)
            existingCollider.enabled = false;

        if (requiredTool == ResourceToolType.Axe)
        {
            CapsuleCollider trunkCollider = gameObject.AddComponent<CapsuleCollider>();
            trunkCollider.isTrigger = false;
            trunkCollider.center = new Vector3(0f, 0.9f, 0f);
            trunkCollider.radius = 0.12f;
            trunkCollider.height = 1.8f;
            trunkCollider.direction = 1;
            interactionCollider = trunkCollider;
        }
        else if (requiredTool == ResourceToolType.Hand)
        {
            SphereCollider pickupCollider = gameObject.AddComponent<SphereCollider>();
            pickupCollider.isTrigger = true;
            pickupCollider.center = new Vector3(0f, 0.75f, 0f);
            pickupCollider.radius = 1f;
            interactionCollider = pickupCollider;
        }
        else
        {
            SphereCollider rockCollider = gameObject.AddComponent<SphereCollider>();
            rockCollider.isTrigger = false;
            rockCollider.center = new Vector3(0f, 1f, 0f);
            rockCollider.radius = 0.55f;
            interactionCollider = rockCollider;
        }
    }

    private void CacheInitialState()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        startScale = transform.localScale;
        currentHealth = GetMaxHealth();
        renderers = GetComponentsInChildren<Renderer>(true);

        resourceColliders.Clear();
        foreach (Collider resourceCollider in GetComponentsInChildren<Collider>())
        {
            if (resourceCollider.enabled)
                resourceColliders.Add(resourceCollider);
        }
    }

    private int GetMaxHealth()
    {
        return requiredTool == ResourceToolType.Hand ? 1 : Mathf.Max(1, maxHealth);
    }

    public bool IsInHarvestRange(Vector3 playerPosition, float maxRange, Vector3 hitPoint)
    {
        Vector3 flatHitPoint = hitPoint;
        flatHitPoint.y = playerPosition.y;
        return (flatHitPoint - playerPosition).sqrMagnitude <= maxRange * maxRange;
    }

    public bool TryHarvest(PlayerEquipment equipment, Inventory inventory, Vector3 playerPosition, float maxRange, Vector3 hitPoint, Vector3 hitDirection)
    {
        if (!IsInHarvestRange(playerPosition, maxRange, hitPoint))
            return false;

        return Interact(equipment, inventory, hitDirection);
    }

    // --- Interaction through ToolHitbox (for example axe or pickaxe) ---
    public bool Interact(PlayerEquipment equipment, Inventory inventory)
    {
        Vector3 hitDirection = equipment != null
            ? (transform.position - equipment.transform.position).normalized
            : transform.forward;

        return Interact(equipment, inventory, hitDirection);
    }

    public bool Interact(PlayerEquipment equipment, Inventory inventory, Vector3 hitDirection)
    {
        if (!canHarvest || equipment == null)
            return false;

        Item item = equipment.GetEquippedItem();

        if (item == null)
        {
            Debug.LogWarning("No tool equipped.");
            return false;
        }

        if (!IsToolAllowed(item.toolType))
        {
            Debug.Log($"Tool '{item.toolType}' is not allowed for '{requiredTool}'.");
            return false;
        }

        if (!HarvestDrops(inventory, "Tool Harvest", item.harvestYieldMultiplier))
            return false;

        ApplyHarvestDamage(Mathf.Max(1, Mathf.RoundToInt(item.damageMultiplier)), hitDirection);
        return true;
    }

    // --- Hand pickup interaction ---
    public bool InteractByPlayer(Inventory inventory)
    {
        if (!canHarvest)
            return false;

        if (requiredTool != ResourceToolType.Hand && requiredTool != ResourceToolType.Any)
        {
            Debug.Log("This node cannot be harvested by hand.");
            return false;
        }

        if (!HarvestDrops(inventory, "Hand Pickup", 1f))
            return false;

        ApplyHarvestDamage(1, Vector3.forward);
        return true;
    }

    // --- Shared drop handling ---
    private bool HarvestDrops(Inventory inventory, string debugPrefix, float yieldMultiplier)
    {
        if (inventory == null)
        {
            Debug.LogWarning($"{debugPrefix}: No inventory found. Harvest cancelled.");
            return false;
        }

        bool shouldStartCooldown = false;
        if (harvestUI == null)
            harvestUI = FindAnyObjectByType<HarvestUI>();

        foreach (var drop in drops)
        {
            if (drop.item == null)
                continue;

            shouldStartCooldown = true;

            if (Random.value > drop.chance)
                continue;

            int baseAmount = Random.Range(drop.minAmount, drop.maxAmount + 1);
            int amount = Mathf.Max(1, Mathf.RoundToInt(baseAmount * Mathf.Max(0f, yieldMultiplier)));

            if (!inventory.AddItem(drop.item, amount))
            {
                Debug.LogWarning($"{debugPrefix}: No inventory space for {drop.item.name} x{amount}.");
                continue;
            }

            harvestUI?.Show(drop.item, amount);
        }

        if (!shouldStartCooldown)
            return false;

        canHarvest = false;
        Invoke(nameof(ResetCooldown), cooldown);
        return true;
    }

    private void ApplyHarvestDamage(int damage, Vector3 hitDirection)
    {
        currentHealth -= damage;
        if (currentHealth > 0)
            return;

        CancelInvoke(nameof(ResetCooldown));
        StartCoroutine(DepleteAndRespawn(hitDirection));
    }

    private IEnumerator DepleteAndRespawn(Vector3 hitDirection)
    {
        canHarvest = false;
        SetCollidersEnabled(false);

        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        Vector3 startLocalScale = transform.localScale;
        Vector3 fallDirection = Vector3.ProjectOnPlane(hitDirection, Vector3.up).normalized;
        if (fallDirection.sqrMagnitude < 0.01f)
            fallDirection = transform.forward;

        Quaternion targetTreeRotation = Quaternion.AngleAxis(82f, Vector3.Cross(Vector3.up, fallDirection).normalized) * startRot;

        float elapsed = 0f;
        while (elapsed < depletionAnimationTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / depletionAnimationTime);

            if (requiredTool == ResourceToolType.Axe)
            {
                transform.rotation = Quaternion.Slerp(startRot, targetTreeRotation, t);
                transform.position = startPos + fallDirection * (t * 0.5f);
            }
            else
            {
                transform.localScale = Vector3.Lerp(startLocalScale, Vector3.zero, t);
            }

            yield return null;
        }

        SetRenderersEnabled(false);
        yield return new WaitForSeconds(respawnTime);

        transform.position = startPosition;
        transform.rotation = startRotation;
        transform.localScale = startScale;
        SetRenderersEnabled(true);
        SetCollidersEnabled(true);
        currentHealth = GetMaxHealth();
        canHarvest = true;
    }

    private void SetCollidersEnabled(bool enabled)
    {
        foreach (Collider resourceCollider in resourceColliders)
        {
            if (resourceCollider != null)
                resourceCollider.enabled = enabled;
        }
    }

    private void SetRenderersEnabled(bool enabled)
    {
        foreach (Renderer resourceRenderer in renderers)
        {
            if (resourceRenderer != null)
                resourceRenderer.enabled = enabled;
        }
    }

    // --- Helpers ---
    private void ResetCooldown() => canHarvest = true;

    private bool IsToolAllowed(ResourceToolType tool)
    {
        return requiredTool == ResourceToolType.Any || requiredTool == tool;
    }

    // --- Kollision mit ToolHitbox ---
    private void OnTriggerEnter(Collider other)
    {
        if (other == null)
            return;

        ToolHitbox hitbox = other.GetComponentInParent<ToolHitbox>();
        string tagName = other.gameObject.tag;
        bool hasToolTag = tagName == "ToolHitbox" || tagName == "ToolHitBox";

        if (hitbox == null && !hasToolTag)
            return;

        if (gameObject.layer != LayerMask.NameToLayer("Resource") &&
            gameObject.layer != LayerMask.NameToLayer("Default"))
            return;

        if (!canHarvest)
            return;

        var player = hitbox != null ? hitbox.GetComponentInParent<PlayerEquipment>() : null;
        if (player == null)
            player = FindAnyObjectByType<PlayerEquipment>();

        var inventory = Inventory.FindPlayerInventory();
        Interact(player, inventory);
    }
}
