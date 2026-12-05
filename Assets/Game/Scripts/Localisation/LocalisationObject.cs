using UnityEngine;
using UnityEngine.UI;

public class LocalisationObject : MonoBehaviour
{
    [SerializeField] private bool translateOnStart = true;
    [Space(5)]
    [SerializeField] public Text textForLocalisation;
    public string localisationKey;

    [Tooltip("Standard text if the key or translation is missing. Empty = keep the inspector text as is.")]
    [TextArea(1, 4)]
    [SerializeField] public string fallbackText;

    // Auto-wire the Text in the editor: runs on add, inspector change and scene save.
    protected virtual void OnValidate()
    {
        if (textForLocalisation == null)
            textForLocalisation = GetComponent<Text>();
    }

    // Translates even for objects inactive at startup: OnEnable always
    // applies the current language. Also reacts to language switching.
    protected virtual void OnEnable()
    {
        LocalisationManager.OnLanguageChanged += HandleLanguageChanged;
        if (LocalisationManager.instance != null && LocalisationManager.instance.IsReady)
            Translate();
    }

    protected virtual void OnDisable()
    {
        LocalisationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    protected virtual void Start()
    {
        if (translateOnStart) Translate();
    }

    private void HandleLanguageChanged() => Translate();

    /// Kept for backward compatibility: some code calls TranslateWithDelay.
    public virtual void TranslateWithDelay(float delay_) => Invoke(nameof(TranslateD), delay_);
    public virtual void TranslateD() => Translate();

    public virtual void Translate(string textAdd_ = "")
    {
        if (textForLocalisation == null)
        {
            if (GetComponent<Text>()) textForLocalisation = GetComponent<Text>();
            else { Debug.LogError(gameObject.name + " LocalisationObject haven't text!"); return; }
        }

        LocalisationKey translation = LocalisationManager.instance != null
            ? LocalisationManager.instance.FindTranslationKey(localisationKey)
            : null;

        if (translation != null)
        {
            string result = translation.Translate(LocalisationManager.instance.languageKey);
            if (!string.IsNullOrEmpty(result))
            {
                textForLocalisation.text = result + textAdd_;
                return;
            }
        }

        // Key missing or translation empty -> standard text
        if (!string.IsNullOrEmpty(fallbackText))
            textForLocalisation.text = fallbackText + textAdd_;
        // else: keep whatever the inspector has
    }
}
