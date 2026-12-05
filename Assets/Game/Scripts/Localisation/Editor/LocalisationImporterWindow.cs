using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public class LocalisationImporterWindow : EditorWindow
{
    public const string PreviewPrefsKey = "MineralZ.LocPreviewLanguage";

    private LocalisationDatabase _db;
    private DefaultAsset _folder;
    private readonly List<FoundFile> _files = new List<FoundFile>();
    private int _removeIndex;
    private Vector2 _scroll;

    // Work scheduled by button clicks runs on the NEXT OnGUI pass,
    // before any layout calls - so exceptions can never corrupt GUILayout state.
    private System.Action _pending;

    private class FoundFile
    {
        public string name;
        public bool combined;
        public string languageKey;
        public int entryCount;
        public string error;
    }

    [MenuItem("Tools/Localisation/Importer")]
    private static void Open() => GetWindow<LocalisationImporterWindow>("Localisation Importer");

    private void OnGUI()
    {
        if (_pending != null)
        {
            System.Action action = _pending;
            _pending = null;
            try { action(); }
            catch (System.Exception ex) { Debug.LogError("[Localisation] " + ex.Message); }
        }

        EditorGUILayout.Space();
        _db = (LocalisationDatabase)EditorGUILayout.ObjectField(
            new GUIContent("Database"), _db, typeof(LocalisationDatabase), false);

        if (_db == null)
        {
            if (GUILayout.Button("Create Database")) _pending = CreateDatabase;
            EditorGUILayout.HelpBox("Create a database, then find and import translation files.", MessageType.Info);
            return;
        }

        EditorGUILayout.Space();
        _folder = (DefaultAsset)EditorGUILayout.ObjectField(
            new GUIContent("Folder with JSON files"), _folder, typeof(DefaultAsset), false);

        if (GUILayout.Button("Найти переводы", GUILayout.Height(28)))
            _pending = FindFiles;

        if (_files.Count > 0)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Found files", EditorStyles.boldLabel);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (FoundFile f in _files)
            {
                EditorGUILayout.BeginHorizontal();
                if (f.error != null)
                {
                    EditorGUILayout.LabelField(f.name, f.error);
                }
                else
                {
                    string status;
                    if (f.combined) status = "combined file, " + f.entryCount + " languages";
                    else
                    {
                        int existing = _db.EntryCount(f.languageKey);
                        status = existing > 0
                            ? f.languageKey + ": " + f.entryCount + " keys (replace " + existing + ")"
                            : f.languageKey + ": " + f.entryCount + " keys (new)";
                    }
                    EditorGUILayout.LabelField(f.name, status);
                    if (GUILayout.Button(f.combined ? "Import all" : "Import", GUILayout.Width(90)))
                        _pending = () => ImportFile(f);
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Maintenance", EditorStyles.boldLabel);

        var langs = new List<string>();
        foreach (var l in _db.EditorLanguages) if (l != null) langs.Add(l.languageKey);

        if (langs.Count > 0 && GUILayout.Button("Export database to per-language files"))
            _pending = ExportAll;

        if (langs.Count > 0)
        {
            _removeIndex = EditorGUILayout.Popup("Remove language",
                Mathf.Min(_removeIndex, langs.Count - 1), langs.ToArray());
            if (GUILayout.Button("Remove selected language from database"))
            {
                string langToRemove = langs[_removeIndex];
                _pending = () => RemoveLanguage(langToRemove);
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Preview language (for key pickers)", EditorStyles.boldLabel);
        if (langs.Count > 0)
        {
            string current = EditorPrefs.GetString(PreviewPrefsKey, "english");
            int idx = Mathf.Max(0, langs.IndexOf(current));
            int next = EditorGUILayout.Popup("Preview language", idx, langs.ToArray());
            if (langs[next] != current) EditorPrefs.SetString(PreviewPrefsKey, langs[next]);
        }
        else EditorGUILayout.HelpBox("Import at least one language.", MessageType.Info);
    }

    private void CreateDatabase()
    {
        _db = CreateInstance<LocalisationDatabase>();
        if (!AssetDatabase.IsValidFolder("Assets/Translation")) AssetDatabase.CreateFolder("Assets", "Translation");
        AssetDatabase.CreateAsset(_db, "Assets/Translation/LocalisationDatabase.asset");
        AssetDatabase.SaveAssets();
        Debug.Log("[Localisation] Database created at Assets/Translation/LocalisationDatabase.asset");
    }

    private void FindFiles()
    {
        _files.Clear();
        if (_folder == null) { ShowNotification(new GUIContent("Select a folder first")); return; }

        // For a folder asset GetAssetPath returns the directory itself: "Assets/Translation"
        string path = AssetDatabase.GetAssetPath(_folder);
        if (!Directory.Exists(path)) { ShowNotification(new GUIContent("Not a folder")); return; }

        foreach (string file in Directory.GetFiles(path, "*.json"))
        {
            var f = new FoundFile { name = Path.GetFileName(file) };
            try
            {
                ParseFile(File.ReadAllText(file), out f.languageKey, out var _, out f.error, out f.entryCount, out f.combined);
            }
            catch (System.Exception ex) { f.error = ex.Message; }
            _files.Add(f);
        }
    }

    private static void ParseFile(string json, out string fileLanguage,
        out Dictionary<string, Dictionary<string, string>> langs, out string error,
        out int entryCount, out bool combined)
    {
        fileLanguage = null; error = null; combined = false; entryCount = 0;
        langs = new Dictionary<string, Dictionary<string, string>>();

        try
        {
            string trimmed = json.TrimStart();
            if (trimmed.StartsWith("["))
            {
                combined = true;
                CombinedRoot root = JsonUtility.FromJson<CombinedRoot>("{\"entries\":" + json + "}");
                if (root == null || root.entries == null || root.entries.Count == 0) { error = "empty"; return; }

                foreach (var e in root.entries)
                {
                    if (e == null || string.IsNullOrEmpty(e.wordKey)) continue;
                    foreach (var t in e.translations)
                    {
                        if (t == null || string.IsNullOrEmpty(t.languageKey)) continue;
                        if (!langs.TryGetValue(t.languageKey, out var map))
                        { map = new Dictionary<string, string>(); langs[t.languageKey] = map; }
                        map[e.wordKey] = t.word;
                    }
                }
                entryCount = langs.Count;
                fileLanguage = "(combined)";
            }
            else
            {
                SingleLanguageFile file = JsonUtility.FromJson<SingleLanguageFile>(json);
                if (file == null || string.IsNullOrEmpty(file.languageKey) || file.entries == null || file.entries.Count == 0)
                { error = "no languageKey/entries"; return; }

                var map = new Dictionary<string, string>(file.entries.Count);
                foreach (var e in file.entries)
                    if (e != null && !string.IsNullOrEmpty(e.wordKey)) map[e.wordKey] = e.word;

                langs[file.languageKey] = map;
                entryCount = map.Count;
                fileLanguage = file.languageKey;
            }
        }
        catch (System.Exception ex) { error = ex.Message; }
    }

    private void ImportFile(FoundFile f)
    {
        if (_folder == null) return;

        // For a folder asset GetAssetPath IS the directory: "Assets/Translation".
        // (GetDirectoryName here was the bug: it gave "Assets" and the file was never found.)
        string folderPath = AssetDatabase.GetAssetPath(_folder);
        string fullPath = Path.Combine(folderPath, f.name);

        if (!File.Exists(fullPath))
        {
            Debug.LogError("[Localisation] File not found: " + fullPath +
                           " (re-run 'Найти переводы' after moving files)");
            return;
        }

        ParseFile(File.ReadAllText(fullPath), out _, out var langs, out string error, out _, out _);
        if (error != null) { Debug.LogError("[Localisation] " + f.name + ": " + error); return; }

        foreach (var pair in langs)
        {
            var entries = new List<LocalisationDatabase.KeyText>(pair.Value.Count);
            foreach (var kv in pair.Value)
                entries.Add(new LocalisationDatabase.KeyText { key = kv.Key, text = kv.Value });
            _db.EditorReplaceLanguage(pair.Key, entries);
            Debug.Log("[Localisation] Imported '" + pair.Key + "': " + entries.Count + " keys (replaced existing table).");
        }

        EditorUtility.SetDirty(_db);
        AssetDatabase.SaveAssets();
    }

    private void ExportAll()
    {
        if (_folder == null) { ShowNotification(new GUIContent("Select an export folder")); return; }
        string dir = AssetDatabase.GetAssetPath(_folder);

        foreach (var lang in _db.EditorLanguages)
        {
            if (lang == null || string.IsNullOrEmpty(lang.languageKey)) continue;
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"languageKey\": \"" + lang.languageKey + "\",");
            sb.AppendLine("  \"entries\": [");
            for (int i = 0; i < lang.entries.Count; i++)
            {
                sb.Append("    { \"wordKey\": \"" + Escape(lang.entries[i].key) +
                          "\", \"word\": \"" + Escape(lang.entries[i].text ?? "") + "\" }");
                sb.AppendLine(i < lang.entries.Count - 1 ? "," : "");
            }
            sb.AppendLine("  ]");
            sb.AppendLine("}");
            File.WriteAllText(Path.Combine(dir, lang.languageKey + ".json"), sb.ToString(), Encoding.UTF8);
        }
        AssetDatabase.Refresh();
        Debug.Log("[Localisation] Exported " + _db.EditorLanguages.Count + " language files to " + dir);
    }

    private void RemoveLanguage(string languageKey)
    {
        if (_db.EditorRemoveLanguage(languageKey))
        {
            EditorUtility.SetDirty(_db);
            AssetDatabase.SaveAssets();
            Debug.Log("[Localisation] Removed language '" + languageKey + "'.");
        }
    }

    private static string Escape(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");

    [System.Serializable] private class CombinedTranslation { public string languageKey; public string word; }
    [System.Serializable] private class CombinedEntry { public string wordKey; public List<CombinedTranslation> translations; }
    [System.Serializable] private class CombinedRoot { public List<CombinedEntry> entries; }
    [System.Serializable] private class SingleEntry { public string wordKey; public string word; }
    [System.Serializable] private class SingleLanguageFile { public string languageKey; public List<SingleEntry> entries; }
}
