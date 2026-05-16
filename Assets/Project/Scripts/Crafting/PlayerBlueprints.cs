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
        if (!HasUnlocked(recipe))
        {
            unlockedRecipes.Add(recipe);
            recipe.isUnlocked = true; // optional für Debug-Zwecke
            Debug.Log($"🔓 Rezept freigeschaltet: {recipe.recipeName}");
            return true;
        }

        return false;
    }
}
