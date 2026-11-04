using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TooltipSystem))]
public class TooltipSystemEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Рисуем все поля, кроме colorTags
        SerializedProperty iterator = serializedObject.GetIterator();
        bool enterChildren = true;
        while (iterator.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (iterator.name == "colorTags") continue;
            
            // Делаем поле m_Script неактивным, но видимым
            if (iterator.name == "m_Script")
            {
                GUI.enabled = false;
                EditorGUILayout.PropertyField(iterator, true);
                GUI.enabled = true;
                continue;
            }
            
            EditorGUILayout.PropertyField(iterator, true);
        }

        // Кастомная отрисовка списка тегов
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Color Tags", EditorStyles.boldLabel);

        SerializedProperty tagsProp = serializedObject.FindProperty("colorTags");

        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            SerializedProperty element = tagsProp.GetArrayElementAtIndex(i);
            SerializedProperty tagProp = element.FindPropertyRelative("Tag");
            SerializedProperty colorProp = element.FindPropertyRelative("Color");

            EditorGUILayout.BeginHorizontal("box");
            
            // Название тега
            tagProp.stringValue = EditorGUILayout.TextField(tagProp.stringValue, GUILayout.Width(100));
            
            // Сам цвет
            colorProp.colorValue = EditorGUILayout.ColorField(colorProp.colorValue, GUILayout.Width(100));

            // Превью (показывает, как это будет выглядеть в игре)
            string hex = ColorUtility.ToHtmlStringRGB(colorProp.colorValue);
            GUIStyle previewStyle = new GUIStyle(EditorStyles.label);
            previewStyle.richText = true;
            EditorGUILayout.LabelField($"<color=#{hex}>Preview</color>", previewStyle);

            // Кнопка удаления
            if (GUILayout.Button("-", GUILayout.Width(24)))
            {
                tagsProp.DeleteArrayElementAtIndex(i);
                break;
            }

            EditorGUILayout.EndHorizontal();
        }

        if (GUILayout.Button("Add Color Tag"))
        {
            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            SerializedProperty newElement = tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1);
            newElement.FindPropertyRelative("Tag").stringValue = "newtag";
            newElement.FindPropertyRelative("Color").colorValue = Color.white;
        }

        serializedObject.ApplyModifiedProperties();
    }
}