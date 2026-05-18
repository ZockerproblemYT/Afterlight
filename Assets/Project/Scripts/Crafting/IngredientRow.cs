using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class IngredientRow : MonoBehaviour
{
    public RawImage icon;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI amountText;

    public void Setup(Item item, int requiredAmount)
    {
        if (item == null)
            return;

        if (icon != null && item.iconMaterial != null)
        {
            icon.texture = item.iconMaterial.mainTexture;
            icon.material = item.iconMaterial;
        }

        if (nameText != null)
            nameText.text = item.itemName;

        Inventory inventory = Inventory.FindPlayerInventory();
        int currentAmount = inventory != null ? inventory.GetAmountOf(item) : 0;

        if (amountText != null)
            amountText.text = $"{currentAmount} / {requiredAmount}";
    }
}
