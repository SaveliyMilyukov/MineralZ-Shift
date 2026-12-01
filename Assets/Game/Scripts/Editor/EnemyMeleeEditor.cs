using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(EnemyMelee))]
public class EnemyMeleeEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Draw all fields except lootTable (it gets a custom table below).
        // Fields inherited from Enemy (including base stats) are drawn automatically.
        SerializedProperty iterator = serializedObject.GetIterator();
        bool enterChildren = true;
        while (iterator.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (iterator.name == "lootTable") continue;
            EditorGUILayout.PropertyField(iterator, true);
        }

        // Custom loot table editor
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Loot Table", EditorStyles.boldLabel);

        SerializedProperty lootTableProp = serializedObject.FindProperty("lootTable");

        float totalChance = 0f;

        for (int i = 0; i < lootTableProp.arraySize; i++)
        {
            SerializedProperty entry = lootTableProp.GetArrayElementAtIndex(i);
            SerializedProperty typeProp = entry.FindPropertyRelative("OreType");
            SerializedProperty amountProp = entry.FindPropertyRelative("Amount");
            SerializedProperty probProp = entry.FindPropertyRelative("Probability");

            EditorGUILayout.BeginHorizontal();

            // Resource type
            EditorGUILayout.PropertyField(typeProp, GUIContent.none, GUILayout.Width(100));

            // Amount
            EditorGUILayout.PropertyField(amountProp, GUIContent.none, GUILayout.Width(40));

            // Probability (manual input)
            EditorGUILayout.PropertyField(probProp, GUIContent.none);

            // Remove button
            if (GUILayout.Button("-", GUILayout.Width(24)))
            {
                lootTableProp.DeleteArrayElementAtIndex(i);
                break;
            }

            EditorGUILayout.EndHorizontal();

            if (probProp.floatValue > 0)
                totalChance += probProp.floatValue;
        }

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Add Loot Entry"))
        {
            lootTableProp.InsertArrayElementAtIndex(lootTableProp.arraySize);
            SerializedProperty newEntry = lootTableProp.GetArrayElementAtIndex(lootTableProp.arraySize - 1);
            newEntry.FindPropertyRelative("OreType").enumValueIndex = 1; // Default: Lapis
            newEntry.FindPropertyRelative("Amount").intValue = 1;
            newEntry.FindPropertyRelative("Probability").floatValue = 0.5f;
        }

        EditorGUILayout.LabelField($"Total Chance: {totalChance * 100f:F1}%", GUILayout.Width(150));

        EditorGUILayout.EndHorizontal();

        serializedObject.ApplyModifiedProperties();
    }
}
