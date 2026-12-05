using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(LocalisationObject))]
public class LocalisationObjectEditor : Editor
{
    private static string[] _options;
    private static string[] _values;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        var keyProp = serializedObject.FindProperty("localisationKey");
        var fallbackProp = serializedObject.FindProperty("fallbackText");

        BuildOptions(keyProp.stringValue);

        int index = System.Array.IndexOf(_values, keyProp.stringValue);
        int next = EditorGUILayout.Popup(new GUIContent("Localisation Key",
            "Pick a key from the database. The preview below shows the text it resolves to."),
            index < 0 ? 0 : index, _options);
        keyProp.stringValue = _values[next];

        DrawPreview(keyProp.stringValue);
        EditorGUILayout.PropertyField(fallbackProp);
        DrawPropertiesExcluding(serializedObject, "m_Script", "localisationKey", "fallbackText");

        serializedObject.ApplyModifiedProperties();
    }

    private static void BuildOptions(string currentValue)
    {
        var keys = new SortedSet<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:LocalisationDatabase"))
        {
            var db = AssetDatabase.LoadAssetAtPath<LocalisationDatabase>(AssetDatabase.GUIDToAssetPath(guid));
            if (db == null) continue;
            foreach (var lang in db.EditorLanguages)
                if (lang != null)
                    foreach (var e in lang.entries)
                        if (e != null && !string.IsNullOrEmpty(e.key)) keys.Add(e.key);
        }

        var options = new List<string> { "<not set>" };
        var values = new List<string> { "" };
        foreach (string k in keys) { options.Add(k); values.Add(k); }

        if (!string.IsNullOrEmpty(currentValue) && !values.Contains(currentValue))
        {
            options.Add(currentValue + " (not in database)");
            values.Add(currentValue);
        }

        _options = options.ToArray();
        _values = values.ToArray();
    }

    private static void DrawPreview(string key)
    {
        if (string.IsNullOrEmpty(key)) return;

        // Preview language switcher right in the inspector (shared via EditorPrefs)
        var db = FindDatabase();
        if (db == null)
        {
            EditorGUILayout.HelpBox("No LocalisationDatabase in the project - create one in Tools > Localisation > Importer.", MessageType.Warning);
            return;
        }

        var langs = new List<string>();
        foreach (var l in db.EditorLanguages) if (l != null) langs.Add(l.languageKey);

        string current = EditorPrefs.GetString(LocalisationImporterWindow.PreviewPrefsKey, "english");
        int idx = Mathf.Max(0, langs.IndexOf(current));
        int next = EditorGUILayout.Popup("Preview language", idx, langs.ToArray());
        if (langs[next] != current) EditorPrefs.SetString(LocalisationImporterWindow.PreviewPrefsKey, langs[next]);

        if (db.TryGet(langs[next], key, out string text))
            EditorGUILayout.HelpBox($"[{langs[next]}] {text}", MessageType.None);
        else
            EditorGUILayout.HelpBox($"No translation for '{key}' in [{langs[next]}].\nThe fallback text will be shown at runtime.", MessageType.Warning);
    }

    private static LocalisationDatabase FindDatabase()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:LocalisationDatabase"))
            return AssetDatabase.LoadAssetAtPath<LocalisationDatabase>(AssetDatabase.GUIDToAssetPath(guid));
        return null;
    }
}
