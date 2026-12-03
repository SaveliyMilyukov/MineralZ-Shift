using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class LocalisationSetter : MonoBehaviour
{
    [SerializeField] private string[] localisationLangKeys;
    [SerializeField] private Dropdown drop;

    private bool _filled = false;

    // The manager loads the translation file in its own Start(), which may run
    // after this script's Start(). So instead of a one-shot Start we poll
    // in Update and fill the dropdown as soon as the language list is ready.
    private void Update()
    {
        if (_filled) return;
        FillWhenReady();
    }

    private void FillWhenReady()
    {
        if (drop == null) return;
        if (LocalisationManager.instance == null) return;

        localisationLangKeys = LocalisationManager.instance.languageKeys;
        if (localisationLangKeys == null || localisationLangKeys.Length == 0) return;

        string[] values = LocalisationManager.instance.dropdownValues;
        if (values == null || values.Length == 0) return;

        List<Dropdown.OptionData> list = new List<Dropdown.OptionData>();
        for (int i = 0; i < values.Length; i++)
            list.Add(new Dropdown.OptionData(values[i]));

        drop.ClearOptions();
        drop.AddOptions(list);

        // Restore the saved language by KEY, not by index
        int savedIndex = System.Array.IndexOf(localisationLangKeys, LocalisationManager.instance.languageKey);
        drop.value = savedIndex >= 0 ? savedIndex : 0;
        drop.RefreshShownValue();

        _filled = true;
    }

    public void SetLangKey(int index_)
    {
        if (LocalisationManager.instance == null) return;
        if (localisationLangKeys == null || index_ < 0 || index_ >= localisationLangKeys.Length) return;
        SetLangKey(localisationLangKeys[index_]);
    }

    public void SetLangKey(string key_)
    {
        if (LocalisationManager.instance == null) return;
        LocalisationManager.instance.SetLanguageKey(key_);
        UpdateLocalisationObjects();
    }

    public void UpdateLocalisationObjects()
    {
        LocalisationObject[] objs = FindObjectsOfType<LocalisationObject>(true);
        for (int i = 0; i < objs.Length; i++)
            objs[i].Translate();
    }

    public void SaveDropState()
    {
        if (drop != null) PlayerPrefs.SetInt("MineralZLangDrop", drop.value);
    }
}
