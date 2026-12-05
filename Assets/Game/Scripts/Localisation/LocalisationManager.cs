using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System;
using System.Collections.Generic;

public class LocalisationManager : MonoBehaviour
{
    public static LocalisationManager instance;

    /// <summary>Fired right after the language key changes (used by dynamic UI).</summary>
    public static event Action OnLanguageChanged;
    /// <summary>Fired once the database is unpacked into words/languageKeys/dropdownValues.</summary>
    public static event Action OnTranslationLoaded;

    [Header("Database (filled in the Editor, nothing is loaded at runtime)")]
    public LocalisationDatabase database;

    public string languageKey = "english";
    public LocalisationKey[] words;
    [Space]
    public bool loadSomeSceneOnStart = false;
    public string sceneName = "MainMenu 1";
    [Space]
    public string[] languageKeys;
    public string[] dropdownValues;

    [Header("Optional: language dropdown (leave empty if wired via LocalisationSetter)")]
    [SerializeField] private Dropdown languageDropdown;

    /// <summary>True once the database is unpacked. Safe to read languageKeys after that.</summary>
    public bool IsReady => words != null && words.Length > 0;

    // NOTE: no OnValidate here on purpose. OnValidate runs in the editor and would
    // point the static 'instance' at the PREFAB ASSET, not a live object. Then the
    // freshly instantiated clone's Awake sees instance != null and destroys itself.

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        GameObject prefab = Resources.Load<GameObject>("LocalisationManager");
        if (prefab != null)
        {
            Debug.Log("LocalisationManager: created from Resources prefab.");
            Instantiate(prefab);
            return;
        }

        Debug.LogWarning("LocalisationManager: prefab not found in Resources, created a bare manager. " +
                         "Settings like 'loadSomeSceneOnStart' will use defaults.");
        GameObject go = new GameObject("LocalisationManager");
        go.AddComponent<LocalisationManager>();
    }

    private void Awake()
    {
        if (instance != null && instance != this && instance.gameObject.scene.IsValid())
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        LoadFromDatabase();
    }

    /// <summary>
    /// No file IO here: the database asset is already inside the build.
    /// We only unpack it into the structures the rest of the code expects
    /// (words, languageKeys, dropdownValues) - Loc / LocalisationObject keep working as before.
    /// </summary>
    private void LoadFromDatabase()
    {
        if (database == null)
        {
            Debug.LogError("LocalisationManager: database is not assigned! Assign a LocalisationDatabase asset. " +
                           "Loc.T() will fall back to raw keys.");
            return;
        }

        database.RebuildCache();

        // Language list in database order
        languageKeys = new string[database.LanguageKeys.Count];
        for (int i = 0; i < languageKeys.Length; i++)
            languageKeys[i] = database.LanguageKeys[i];

        // Self names from the language_names entry
        dropdownValues = new string[languageKeys.Length];
        for (int i = 0; i < languageKeys.Length; i++)
            dropdownValues[i] = database.TryGet(languageKeys[i], "language_names", out string name) ? name : languageKeys[i];

        // Union of all keys across all languages -> LocalisationKey[] with WordOnLanguage[] arrays
        Dictionary<string, LocalisationKey> map = new Dictionary<string, LocalisationKey>();
        foreach (var table in database.EditorLanguages)
        {
            if (table == null || string.IsNullOrEmpty(table.languageKey)) continue;
            foreach (var entry in table.entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.key)) continue;
                if (!map.TryGetValue(entry.key, out LocalisationKey k))
                {
                    k = new LocalisationKey
                    {
                        wordKey = entry.key,
                        translations = new LocalisationKey.WordOnLanguage[0]
                    };
                    map[entry.key] = k;
                }

                // Skip exact duplicates (same language already present for this key)
                bool exists = false;
                for (int i = 0; i < k.translations.Length; i++)
                    if (k.translations[i] != null && k.translations[i].languageKey == table.languageKey) { exists = true; break; }
                if (exists) continue;

                LocalisationKey.WordOnLanguage[] grown = new LocalisationKey.WordOnLanguage[k.translations.Length + 1];
                k.translations.CopyTo(grown, 0);
                grown[grown.Length - 1] = new LocalisationKey.WordOnLanguage
                {
                    languageKey = table.languageKey,
                    word = entry.text ?? ""
                };
                k.translations = grown;
            }
        }

        List<LocalisationKey> list = new List<LocalisationKey>(map.Values);
        list.Sort((a, b) => string.CompareOrdinal(a.wordKey, b.wordKey));
        words = list.ToArray();

        // Restore the saved language (keep the old prefs key so nothing resets for players)
        if (PlayerPrefs.HasKey("MineralZLang"))
        {
            string saved = PlayerPrefs.GetString("MineralZLang");
            if (IsKnownLanguage(saved)) languageKey = saved;
            else PlayerPrefs.SetString("MineralZLang", languageKey);
        }
        else
        {
            PlayerPrefs.SetString("MineralZLang", languageKey);
        }

        Debug.Log("LocalisationManager: unpacked " + words.Length + " keys, " +
                  languageKeys.Length + " languages from database.");

        if (OnTranslationLoaded != null) OnTranslationLoaded();
        if (OnLanguageChanged != null) OnLanguageChanged();

        FillDropdown();
    }

    public LocalisationKey FindTranslationKey(string key_)
    {
        if (words == null) return null;
        for (int i = 0; i < words.Length; i++)
            if (words[i] != null && words[i].wordKey == key_) return words[i];
        return null;
    }

    public void SetLanguage(string key_)
    {
        if (!IsKnownLanguage(key_) || key_ == languageKey) return;
        languageKey = key_;
        PlayerPrefs.SetString("MineralZLang", languageKey);
        PlayerPrefs.Save();
        if (OnLanguageChanged != null) OnLanguageChanged();
    }

    /// <summary>Old name kept for compatibility with existing UI code.</summary>
    public void SetLanguageKey(string key_) => SetLanguage(key_);

    private bool IsKnownLanguage(string key_)
    {
        if (languageKeys == null) return false;
        for (int i = 0; i < languageKeys.Length; i++)
            if (languageKeys[i] == key_) return true;
        return false;
    }

    private void FillDropdown()
    {
        if (languageDropdown == null || languageKeys == null) return;

        List<Dropdown.OptionData> options = new List<Dropdown.OptionData>();
        for (int i = 0; i < languageKeys.Length; i++)
            options.Add(new Dropdown.OptionData(dropdownValues[i]));

        languageDropdown.options = options;
        languageDropdown.RefreshShownValue();
        languageDropdown.SetValueWithoutNotify(Mathf.Max(0, Array.IndexOf(languageKeys, languageKey)));
    }

    private void Start()
    {
        if (loadSomeSceneOnStart)
        {
            bool autoBoot = true;
            string lastVersion = string.Empty;
            bool isFirstBoot = true;

            if (PlayerPrefs.HasKey("MineralZLastVersion")) lastVersion = PlayerPrefs.GetString("MineralZLastVersion");
            if (PlayerPrefs.HasKey("MineralZFirstBoot")) if (PlayerPrefs.GetInt("MineralZFirstBoot") > 0) isFirstBoot = false; else isFirstBoot = true;

            if (isFirstBoot || lastVersion == string.Empty || lastVersion != Application.version) autoBoot = false; else autoBoot = true;
            if (autoBoot)
            {
                PlayerPrefs.SetInt("MineralZFirstBoot", 1);
                SceneManager.LoadScene(sceneName);
            }
        }

        PlayerPrefs.SetString("MineralZLastVersion", Application.version);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Invoke(nameof(TranslateAll), 0.5f);
    }

    /// Safety net: retranslates everything alive in the new scene.
    private void TranslateAll()
    {
        LocalisationObject[] objs = FindObjectsOfType<LocalisationObject>(true);
        for (int i = 0; i < objs.Length; i++) objs[i].Translate();
    }
}
