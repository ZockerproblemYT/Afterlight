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
    if (animator != null)
    {
        // Werkzeug-Schlag
        if (animator.GetBool("isGathering"))
        {
            ResourceNode node = other.GetComponent<ResourceNode>();
            if (node != null)
                node.Interact(equipment, inventory);
        }

        // Hand-Sammeln (z. B. Busch)
        else if (animator.GetBool("isPickingUp"))
        {
            ResourceNode node = other.GetComponent<ResourceNode>();
            if (node != null && (node.requiredTool == ResourceToolType.Hand || node.requiredTool == ResourceToolType.Any))
                node.InteractByPlayer(inventory);
        }
    }
}

}
