using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class RecipeButtonUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    private Recipe linkedRecipe;
    private CraftingUI craftingUI;
    private float lastClickTime;
    private const float doubleClickThreshold = 0.25f;
    private bool isHovered = false;

    [Header("UI References")]
    public TextMeshProUGUI label;
    public RawImage iconImage; // <-- das musst du im Prefab zuweisen!

    public void Setup(Recipe recipe, CraftingUI ui)
    {
        linkedRecipe = recipe;
        craftingUI = ui;
        ResetInteractionState();
        if (label != null)
            label.text = recipe != null ? recipe.recipeName : "";

        if (iconImage != null && recipe?.outputItem?.iconMaterial != null)
        {
            iconImage.texture = recipe.outputItem.iconMaterial.mainTexture;
            iconImage.material = recipe.outputItem.iconMaterial;
        }
    }

    private void OnDisable()
    {
        ResetInteractionState();
    }

    private void ResetInteractionState()
    {
        isHovered = false;
        lastClickTime = 0f;
    }

    void Update()
    {
        if (isHovered && linkedRecipe != null && craftingUI != null && craftingUI.isActiveAndEnabled && Input.GetKeyDown(KeyCode.E))
        {
            craftingUI.TryCraft(linkedRecipe);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        if (craftingUI != null && linkedRecipe != null)
            craftingUI.ShowRecipeTooltip(linkedRecipe);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        if (craftingUI != null)
            craftingUI.HideRecipeTooltip();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (craftingUI == null || linkedRecipe == null)
            return;

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            float timeSinceLastClick = Time.time - lastClickTime;
            if (timeSinceLastClick <= doubleClickThreshold)
            {
                craftingUI.TryCraft(linkedRecipe);
            }
            lastClickTime = Time.time;
        }
    }
}
