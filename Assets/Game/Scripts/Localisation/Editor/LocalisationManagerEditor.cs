using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(LocalisationManager))]
public class LocalisationManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        var dbProp = serializedObject.FindProperty("database");
        EditorGUILayout.PropertyField(dbProp);

        var db = dbProp.objectReferenceValue as LocalisationDatabase;
        var langProp = serializedObject.FindProperty("languageKey");

        if (db != null)
        {
            var langs = new System.Collections.Generic.List<string>();
            foreach (var l in db.EditorLanguages) if (l != null) langs.Add(l.languageKey);

            if (langs.Count > 0)
            {
                int index = Mathf.Max(0, langs.IndexOf(langProp.stringValue));
                int next = EditorGUILayout.Popup(new GUIContent("Default Language",
                    "Used at start and restored from PlayerPrefs if saved earlier"), index, langs.ToArray());
                langProp.stringValue = langs[next];
            }
        }
        else EditorGUILayout.PropertyField(langProp);

        DrawPropertiesExcluding(serializedObject, "m_Script", "database", "languageKey");
        serializedObject.ApplyModifiedProperties();
    }
}
