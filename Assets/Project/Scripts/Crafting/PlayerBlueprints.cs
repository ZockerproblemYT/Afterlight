using System.Collections.Generic;
using UnityEngine;

public class PlayerBlueprints : MonoBehaviour
{
    [Header("📘 Freigeschaltete Rezepte")]
    [Tooltip("Rezepte, die der Spieler dauerhaft gelernt hat.")]
    public List<Recipe> unlockedRecipes = new();

    /// <summary>
    /// Prüft, ob ein Rezept freigeschaltet wurde.
    /// </summary>
    public bool HasUnlocked(Recipe recipe)
    {
        return unlockedRecipes.Contains(recipe);
    }

    /// <summary>
    /// Versucht ein Rezept freizuschalten, wenn noch nicht vorhanden.
    /// Gibt true zurück bei Erfolg.
    /// </summary>
    public bool UnlockRecipe(Recipe recipe)
    {
        if (recipe == null || recipe.learnedAtStart || HasUnlocked(recipe))
            return false;

        unlockedRecipes.Add(recipe);
        Debug.Log($"🔓 Rezept freigeschaltet: {recipe.recipeName}");
        return true;
    }

    /// <summary>
    /// Lernt alle Rezepte eines lernbaren Blueprint-Items dauerhaft.
    /// Fund-Blueprints werden hier bewusst nicht akzeptiert.
    /// </summary>
    public bool UnlockBlueprint(Item blueprint)
    {
        if (blueprint == null || !blueprint.IsLearnableBlueprint || blueprint.unlocksRecipes == null)
            return false;

        bool unlockedAny = false;
        foreach (var recipe in blueprint.unlocksRecipes)
            unlockedAny |= UnlockRecipe(recipe);

        if (unlockedAny)
            Debug.Log($"📘 Blueprint erforscht: {blueprint.itemName}");

        return unlockedAny;
    }
}
