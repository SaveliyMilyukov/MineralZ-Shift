using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PlayerBuilder))]
public class PlayerBuilderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        
        SerializedProperty listProp = serializedObject.FindProperty("availableBuildings");
        
        EditorGUILayout.PropertyField(serializedObject.FindProperty("buildRadius"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("validColor"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("invalidColor"));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Available Buildings", EditorStyles.boldLabel);

        for (int i = 0; i < listProp.arraySize; i++)
        {
            SerializedProperty element = listProp.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical("box");
            
            EditorGUILayout.PropertyField(element.FindPropertyRelative("Name"));
            EditorGUILayout.PropertyField(element.FindPropertyRelative("Prefab"));
            EditorGUILayout.PropertyField(element.FindPropertyRelative("Icon"));

            // Отрисовка списка ресурсов для постройки
            SerializedProperty costsProp = element.FindPropertyRelative("Costs");
            if (costsProp != null)
            {
                EditorGUILayout.LabelField("Costs:", EditorStyles.miniBoldLabel);
                
                for (int j = 0; j < costsProp.arraySize; j++)
                {
                    SerializedProperty cost = costsProp.GetArrayElementAtIndex(j);
                    EditorGUILayout.BeginHorizontal();
                    
                    SerializedProperty typeProp = cost.FindPropertyRelative("Type");
                    SerializedProperty amountProp = cost.FindPropertyRelative("Amount");
                    
                    // Защита от null на случай, если структура ResourceCost изменится
                    if (typeProp != null) 
                        EditorGUILayout.PropertyField(typeProp, GUIContent.none, GUILayout.Width(100));
                    else
                        EditorGUILayout.LabelField("Type?", GUILayout.Width(100));
                        
                    if (amountProp != null) 
                        EditorGUILayout.PropertyField(amountProp, GUIContent.none, GUILayout.Width(50));
                    else
                        EditorGUILayout.LabelField("Amt?", GUILayout.Width(50));
                    
                    if (GUILayout.Button("-", GUILayout.Width(24)))
                    {
                        costsProp.DeleteArrayElementAtIndex(j);
                        break;
                    }
                    EditorGUILayout.EndHorizontal();
                }
                
                if (GUILayout.Button("Add Cost Resource"))
                {
                    costsProp.InsertArrayElementAtIndex(costsProp.arraySize);
                }
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Remove Entry"))
            {
                listProp.DeleteArrayElementAtIndex(i);
                break;
            }
            
            EditorGUILayout.EndVertical();
        }

        if (GUILayout.Button("Add Building Entry"))
        {
            listProp.InsertArrayElementAtIndex(listProp.arraySize);
        }

        serializedObject.ApplyModifiedProperties();
    }
}