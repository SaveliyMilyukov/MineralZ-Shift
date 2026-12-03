using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System;
using System.IO;

public class LocalisationManager : MonoBehaviour
{
    public static LocalisationManager instance;

    /// <summary>Fired right after the language key changes (used by dynamic UI).</summary>
    public static event Action OnLanguageChanged;
    /// <summary>Fired once the translation file is loaded and languageKeys/dropdownValues are filled.</summary>
    public static event Action OnTranslationLoaded;

    public string languageKey = "english";
    public LocalisationKey[] words;
    [Space]
    public bool loadSomeSceneOnStart = false;
    public string sceneName = "MainMenu 1";
    [Space]
    public string[] languageKeys;
    public string[] dropdownValues;

    /// <summary>True once the translation file is loaded. Safe to read languageKeys after that.</summary>
    public bool IsReady => words != null && words.Length > 0;

    // NOTE: no OnValidate here on purpose. OnValidate runs in the editor and would
    // point the static 'instance' at the PREFAB ASSET, not a live object. Then the
    // freshly instantiated clone's Awake sees instance != null and destroys itself
    // ("duplicate check"), killing the manager before its Start ever runs.

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        // Preferred path: prefab in Resources (like AudioManager)
        GameObject prefab = Resources.Load<GameObject>("LocalisationManager");
        if (prefab != null)
        {
            Debug.Log("LocalisationManager: created from Resources prefab.");
            Instantiate(prefab);
            return;
        }

        // Fallback: no prefab in Resources - create the manager from scratch.
        Debug.LogWarning("LocalisationManager: prefab not found in Resources, created a bare manager. " +
                         "Settings like 'loadSomeSceneOnStart' will use defaults.");
        GameObject go = new GameObject("LocalisationManager");
        go.AddComponent<LocalisationManager>();
    }

    private void Awake()
    {
        // A stale (editor-only) reference like the prefab asset has no valid scene -
        // it must not count as a duplicate. Only a real, live scene object does.
        if (instance != null && instance != this && instance.gameObject.scene.IsValid())
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        words = LoadTranslation();

        if (words != null && words.Length > 0 &&
            words[0].translations != null && words[0].translations.Length > 0)
        {
            dropdownValues = new string[words[0].translations.Length];
            languageKeys = new string[words[0].translations.Length];
            for (int i = 0; i < words[0].translations.Length; i++)
            {
                languageKeys[i] = words[0].translations[i].languageKey;
                dropdownValues[i] = words[0].translations[i].word;
            }

            Debug.Log("LocalisationManager: loaded " + words.Length + " keys, " +
                      languageKeys.Length + " languages.");
            if (OnTranslationLoaded != null) OnTranslationLoaded();
        }
        else
        {
            Debug.LogError("LocalisationManager: translation file not found or empty! " +
                "Expected: Assets/StreamingAssets/Translation/translation.json. " +
                "Loc.T() will fall back to raw keys and the language dropdown stays empty.");
        }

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

    /// <summary>
    /// Looks for the translation file in StreamingAssets (works in builds),
    /// then in Assets/Translation (editor convenience), then in persistentDataPath.
    /// </summary>
    private static LocalisationKey[] LoadTranslation()
    {
        string[] folders =
        {
            Path.Combine(Application.streamingAssetsPath, "Translation"),
            Path.Combine(Application.dataPath, "Translation"),
            Application.persistentDataPath
        };

        foreach (string folder in folders)
        {
            try
            {
                string jsonPath = Path.Combine(folder, "translation.json");
                if (File.Exists(jsonPath)) return LocalisationSerializator.ReadFromJson(jsonPath);

                string xmlPath = Path.Combine(folder, "translation.xml");
                if (File.Exists(xmlPath)) return LocalisationSerializator.ReadFromXML(xmlPath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("LocalisationManager: failed to read from " + folder + " — " + e.Message);
            }
        }
        return null;
    }

    private bool IsKnownLanguage(string key_)
    {
        if (languageKeys == null) return false;
        for (int i = 0; i < languageKeys.Length; i++)
            if (languageKeys[i] == key_) return true;
        return false;
    }

    /// <summary>Sets the language and fires OnLanguageChanged. No scene reload.</summary>
    public void SetLanguageKey(string key)
    {
        languageKey = key;
        PlayerPrefs.SetString("MineralZLang", key);
        FireLanguageChanged();
    }

    public string FindTranslation(string wordKey)
    {
        if (words == null) return "";
        for (int i = 0; i < words.Length; i++)
        {
            if (words[i].wordKey == wordKey)
                return words[i].Translate(languageKey);
        }
        return "";
    }

    public LocalisationKey FindTranslationKey(string wordKey)
    {
        if (words == null) return null;
        for (int i = 0; i < words.Length; i++)
        {
            if (words[i].wordKey == wordKey)
                return words[i];
        }
        return null;
    }

    public void SetLanguageKey(Dropdown dropdown_)
    {
        if (dropdown_ != null && languageKeys != null && dropdown_.value < languageKeys.Length)
            SetLanguageKey(languageKeys[dropdown_.value]);
    }

    public void TranslateAll()
    {
        LocalisationObject[] localisationObjects = FindObjectsOfType<LocalisationObject>(true);
        for (int i = 0; i < localisationObjects.Length; i++)
            localisationObjects[i].TranslateD();
    }

    public void FireLanguageChanged()
    {
        if (OnLanguageChanged != null) OnLanguageChanged();
    }
}
