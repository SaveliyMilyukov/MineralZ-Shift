using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(EnemyMelee))]
public class EnemyMeleeEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Рисуем все поля, кроме lootTable
        SerializedProperty iterator = serializedObject.GetIterator();
        bool enterChildren = true;
        while (iterator.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (iterator.name == "lootTable") continue;
            EditorGUILayout.PropertyField(iterator, true);
        }

        // Кастомная таблица лута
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
            
            // Тип ресурса
            EditorGUILayout.PropertyField(typeProp, GUIContent.none, GUILayout.Width(100));
            
            // Количество
            EditorGUILayout.PropertyField(amountProp, GUIContent.none, GUILayout.Width(40));

            // Вероятность в процентах
            int percent = Mathf.RoundToInt(probProp.floatValue * 100f);
            percent = EditorGUILayout.IntSlider(percent, 0, 100, GUILayout.Width(130));
            probProp.floatValue = percent / 100f;

            // Кнопка удаления
            if (GUILayout.Button("-", GUILayout.Width(24)))
            {
                lootTableProp.DeleteArrayElementAtIndex(i);
                break;
            }

            EditorGUILayout.EndHorizontal();
            totalChance += probProp.floatValue;
        }

        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Add Loot Entry"))
        {
            lootTableProp.InsertArrayElementAtIndex(lootTableProp.arraySize);
            SerializedProperty newEntry = lootTableProp.GetArrayElementAtIndex(lootTableProp.arraySize - 1);
            newEntry.FindPropertyRelative("OreType").enumValueIndex = 0; // None
            newEntry.FindPropertyRelative("Amount").intValue = 1;
            newEntry.FindPropertyRelative("Probability").floatValue = 0.5f;
        }

        EditorGUILayout.LabelField($"Total Chance: {totalChance * 100f:F1}%", GUILayout.Width(150));
        
        EditorGUILayout.EndHorizontal();

        serializedObject.ApplyModifiedProperties();
    }
}