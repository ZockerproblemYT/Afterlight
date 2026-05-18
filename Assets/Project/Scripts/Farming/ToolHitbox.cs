using UnityEngine;

public class ToolHitbox : MonoBehaviour
{
    private Animator animator;
    private PlayerEquipment equipment;
    private Inventory inventory;

    private void Start()
    {
        animator = GetComponentInParent<Animator>();
        equipment = FindFirstObjectByType<PlayerEquipment>();
        inventory = FindFirstObjectByType<Inventory>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (animator == null)
            animator = GetComponentInParent<Animator>();

        if (equipment == null)
            equipment = FindFirstObjectByType<PlayerEquipment>();

        if (inventory == null)
            inventory = FindFirstObjectByType<Inventory>();

        if (animator == null)
            return;

        ResourceNode node = other.GetComponentInParent<ResourceNode>();
        if (node == null)
            return;

        if (animator.GetBool("isGathering"))
        {
            node.Interact(equipment, inventory);
            return;
        }

        if (animator.GetBool("isPickingUp") &&
            (node.requiredTool == ResourceToolType.Hand || node.requiredTool == ResourceToolType.Any))
        {
            node.InteractByPlayer(inventory);
        }
    }
}
