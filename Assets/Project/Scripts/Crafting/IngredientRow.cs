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
        icon.texture = item.iconMaterial.mainTexture;
        icon.material = item.iconMaterial;
        nameText.text = item.itemName;

        int currentAmount = FindAnyObjectByType<Inventory>().GetAmountOf(item);
        amountText.text = $"{currentAmount} / {requiredAmount}";
    }
}
