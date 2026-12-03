using UnityEngine;
using UnityEngine.UI;


public class LocalisationObject : MonoBehaviour
{
    [SerializeField] private bool translateOnStart = true;
    [Space(5)]
    [SerializeField] public Text textForLocalisation;
    //[SerializeField] public Image imageForLocalisation;
    public string localisationKey;

    // Auto-wire the Text in the editor: runs on add, inspector change and scene save.
    // The assignment is serialized, so the reference persists in the scene.
    protected virtual void OnValidate()
    {
        if (textForLocalisation == null)
            textForLocalisation = GetComponent<Text>();
    }

    protected virtual void Start()
    {
        if(translateOnStart) TranslateWithDelay(0.5f);
    }

    public virtual void TranslateWithDelay(float delay_)
    {
        Invoke(nameof(TranslateD), delay_);
    }

    public virtual void TranslateD()
    {
        Translate();
    }

    public virtual void Translate(string textAdd_ = "")
    {
        if (textForLocalisation == null /*&& imageForLocalisation == null*/)
        {
            Debug.LogWarning(gameObject.name + " LocalisationObject.textForLocalisation == null!");
            if (GetComponent<Text>())
            {
                textForLocalisation = GetComponent<Text>();
            }
            else
            {
                Debug.LogError(gameObject.name + " LocalisationObject haven't text!");
                return;
            }
        }

        if (LocalisationManager.instance == null) return;

        LocalisationKey translation = LocalisationManager.instance.FindTranslationKey(localisationKey);
        if (translation == null) return;

        textForLocalisation.text = (translation.Translate(LocalisationManager.instance.languageKey) + textAdd_);
        //if (imageForLocalisation != null) imageForLocalisation.sprite = translation.TranslateImage(LocalisationManager.instance.languageKey);
    }
}
