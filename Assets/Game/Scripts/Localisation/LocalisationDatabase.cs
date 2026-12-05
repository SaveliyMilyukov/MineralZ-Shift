using System;
using System.Collections.Generic;
using UnityEngine;

/// Central storage of all translations. Filled in the Editor via the importer window.
/// At runtime nothing is loaded from disk - all texts are already inside the asset.
[CreateAssetMenu(fileName = "LocalisationDatabase", menuName = "Localisation/Database")]
public class LocalisationDatabase : ScriptableObject
{
    [Serializable]
    public class KeyText { public string key; public string text; }

    [Serializable]
    public class LanguageTable
    {
        public string languageKey;
        public List<KeyText> entries = new List<KeyText>();
    }

    [Tooltip("Language tables. Order = order in the language dropdown.")]
    [SerializeField] private List<LanguageTable> _languages = new List<LanguageTable>();

    // Runtime cache: language -> key -> text
    private Dictionary<string, Dictionary<string, string>> _cache;
    private List<string> _languageKeys;

    /// Keys of all loaded languages, in table order.
    public IReadOnlyList<string> LanguageKeys
    {
        get { if (_cache == null) RebuildCache(); return _languageKeys; }
    }

    /// Number of keys in a language table (for the importer UI).
    public int EntryCount(string languageKey)
    {
        if (_cache == null) RebuildCache();
        Dictionary<string, string> map;
        return _cache.TryGetValue(languageKey, out map) ? map.Count : 0;
    }

    public void RebuildCache()
    {
        _cache = new Dictionary<string, Dictionary<string, string>>();
        _languageKeys = new List<string>();
        foreach (LanguageTable lang in _languages)
        {
            if (lang == null || string.IsNullOrEmpty(lang.languageKey)) continue;
            Dictionary<string, string> map = new Dictionary<string, string>(lang.entries.Count);
            foreach (KeyText e in lang.entries)
                if (e != null && !string.IsNullOrEmpty(e.key)) map[e.key] = e.text;
            _cache[lang.languageKey] = map;
            if (!_languageKeys.Contains(lang.languageKey)) _languageKeys.Add(lang.languageKey);
        }
    }

    public bool TryGet(string languageKey, string key, out string text)
    {
        if (_cache == null) RebuildCache();
        text = null;
        if (string.IsNullOrEmpty(languageKey)) return false;
        Dictionary<string, string> map;
        if (!_cache.TryGetValue(languageKey, out map)) return false;
        return map.TryGetValue(key, out text);
    }

    // ---------- Editor-only helpers (no UnityEditor types, safe to keep) ----------

    public List<LanguageTable> EditorLanguages { get { return _languages; } }

    /// Replaces the whole language table (or adds a new language). Keys are sorted for readability.
    public void EditorReplaceLanguage(string languageKey, List<KeyText> entries)
    {
        _languages.RemoveAll(l => l != null && l.languageKey == languageKey);
        List<KeyText> sorted = new List<KeyText>(entries);
        sorted.Sort((a, b) => string.CompareOrdinal(a.key, b.key));
        _languages.Add(new LanguageTable { languageKey = languageKey, entries = sorted });
        RebuildCache();
    }

    public bool EditorRemoveLanguage(string languageKey)
    {
        bool removed = _languages.RemoveAll(l => l != null && l.languageKey == languageKey) > 0;
        if (removed) RebuildCache();
        return removed;
    }
}
