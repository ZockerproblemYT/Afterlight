using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(Item), true)]
public class ItemEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        var item = (Item)target;
        var itemType = item.itemType;

        // 📦 Basis‑Infos
        EditorGUILayout.LabelField("📦 Allgemeine Item‑Infos", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("itemName"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("iconMaterial"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("itemType"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("toolType"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("description"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("actionHint"));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("🔁 Kontextabhängige Felder", EditorStyles.boldLabel);

        // 🍎 Consumables
        if (itemType == ItemType.Consumable)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("effect"), new GUIContent("🍎 Effekt"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("effectValue"), new GUIContent("💧 Effektwert"));
        }

        // 🏗 Structures
        if (itemType == ItemType.Structure)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("buildingDefinition"), new GUIContent("🏗 Struktur‑Definition"));
        }

        // ⚒ Tools, Weapons, Clothing, Resources
        if (itemType == ItemType.Tool || itemType == ItemType.Weapon || itemType == ItemType.Clothing || itemType == ItemType.Resource)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("value"), new GUIContent("💰 Wert"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("maxStack"), new GUIContent("📦 Max Stack"));
        }

        if (itemType == ItemType.Tool || itemType == ItemType.Weapon || itemType == ItemType.Clothing)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Equipped Item", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("equippedPrefab"), new GUIContent("Equipped Prefab"));
            EditorGUILayout.HelpBox("Dieses Prefab wird automatisch am Player-Equipment-Socket gespawnt und aktiviert, wenn das Item in der Hotbar ausgewaehlt ist.", MessageType.Info);
        }

        // 📘 Blueprint
        if (itemType == ItemType.Blueprint)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("📘 Blueprint‑Einstellungen", EditorStyles.boldLabel);

            EditorGUILayout.PropertyField(serializedObject.FindProperty("unlocksRecipes"), new GUIContent("🔓 Rezepte"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("blueprintUnlockMode"), new GUIContent("📚 Blueprint-Ausführung"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("researchCategory"), new GUIContent("🔬 Research-Kategorie"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("rarity"), new GUIContent("🏅 Seltenheit"));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("📊 Stat‑Multiplikatoren", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("durabilityMultiplier"), new GUIContent("💪 Haltbarkeit ×"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("damageMultiplier"), new GUIContent("⚔️ Schaden ×"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("speedMultiplier"), new GUIContent("⚡ Geschwindigkeit ×"));
        }

        // 🔥 Furnace / Brennstoff‑Settings
        // Zeige diese wenn ItemType = Resource oder wenn isFuel true
        if (item.itemType == ItemType.Resource || item.itemType == ItemType.Tool || item.itemType == ItemType.Weapon || item.itemType == ItemType.Blueprint 
            || item.itemType == ItemType.Structure) // optional breit anzeigen
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("🔥 Brennstoff‑Einstellungen", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("isFuel"), new GUIContent("🔌 Als Brennstoff nutzbar"));
            if (item.isFuel)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("burnTime"), new GUIContent("⏱ Brenndauer (s)"));
            }
        }

        // 🛠 Crafting
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("🛠 Crafting", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("isCraftable"), new GUIContent("Craftbar"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("craftingCategory"), new GUIContent("Crafting‑Kategorie"));

        // 🌍 Welt‑Drop
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("🌍 Welt‑Drop", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("dropPrefab"), new GUIContent("Drop Prefab"));

        serializedObject.ApplyModifiedProperties();
    }
}
