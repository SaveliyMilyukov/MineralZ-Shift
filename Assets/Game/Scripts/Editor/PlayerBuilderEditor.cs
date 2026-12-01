using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PlayerBuilder))]
public class PlayerBuilderEditor : Editor
{
    private bool _showList = true;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Draw base settings
        EditorGUILayout.PropertyField(serializedObject.FindProperty("buildRadius"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("validColor"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("invalidColor"));

        // Mine limit on the map
        EditorGUILayout.PropertyField(serializedObject.FindProperty("maxMines"));

        EditorGUILayout.Space();

        SerializedProperty listProp = serializedObject.FindProperty("availableBuildings");
        _showList = EditorGUILayout.Foldout(_showList, $"Available Buildings ({listProp.arraySize})", true);

        if (_showList)
        {
            EditorGUI.indentLevel++;
            for (int i = 0; i < listProp.arraySize; i++)
            {
                SerializedProperty element = listProp.GetArrayElementAtIndex(i);
                SerializedProperty nameProp = element.FindPropertyRelative("Name");

                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.BeginHorizontal();
                element.isExpanded = EditorGUILayout.Foldout(element.isExpanded, string.IsNullOrEmpty(nameProp.stringValue) ? $"Building {i}" : nameProp.stringValue, true);
                if (GUILayout.Button("X", GUILayout.Width(24)))
                {
                    listProp.DeleteArrayElementAtIndex(i);
                    break;
                }
                EditorGUILayout.EndHorizontal();

                if (element.isExpanded)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(nameProp);
                    EditorGUILayout.PropertyField(element.FindPropertyRelative("Prefab"));
                    EditorGUILayout.PropertyField(element.FindPropertyRelative("Icon"));

                    // Is Mine checkbox
                    EditorGUILayout.PropertyField(element.FindPropertyRelative("IsMine"));

                    SerializedProperty costsProp = element.FindPropertyRelative("Costs");
                    if (costsProp != null)
                    {
                        EditorGUILayout.LabelField("Costs:", EditorStyles.miniBoldLabel);
                        for (int j = 0; j < costsProp.arraySize; j++)
                        {
                            SerializedProperty cost = costsProp.GetArrayElementAtIndex(j);
                            EditorGUILayout.BeginHorizontal();
                            EditorGUILayout.PropertyField(cost.FindPropertyRelative("Type"), GUIContent.none, GUILayout.Width(100));
                            EditorGUILayout.PropertyField(cost.FindPropertyRelative("Amount"), GUIContent.none, GUILayout.Width(50));
                            if (GUILayout.Button("-", GUILayout.Width(24)))
                            {
                                costsProp.DeleteArrayElementAtIndex(j);
                                break;
                            }
                            EditorGUILayout.EndHorizontal();
                        }
                        if (GUILayout.Button("Add Cost"))
                        {
                            costsProp.InsertArrayElementAtIndex(costsProp.arraySize);
                        }
                    }
                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.EndVertical();
            }

            if (GUILayout.Button("Add Building Entry"))
            {
                listProp.InsertArrayElementAtIndex(listProp.arraySize);
                SerializedProperty newElement = listProp.GetArrayElementAtIndex(listProp.arraySize - 1);
                newElement.FindPropertyRelative("Name").stringValue = $"Building {listProp.arraySize}";
            }

            EditorGUI.indentLevel--;
        }

        serializedObject.ApplyModifiedProperties();
    }
}
