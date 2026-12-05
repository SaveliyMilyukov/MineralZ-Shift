using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;

public class LocalisationSetter : MonoBehaviour
{
    [SerializeField] private string[] localisationLangKeys;
    [SerializeField] private Dropdown drop;

    private bool _filled = false;

    private void OnEnable()
    {
        LocalisationManager.OnTranslationLoaded += FillWhenReady;
        LocalisationManager.OnLanguageChanged += RefreshValue;
        FillWhenReady();
    }

    private void OnDisable()
    {
        LocalisationManager.OnTranslationLoaded -= FillWhenReady;
        LocalisationManager.OnLanguageChanged -= RefreshValue;
    }

    /// Fills the dropdown options as soon as the manager is ready.
    private void FillWhenReady()
    {
        if (_filled || drop == null) return;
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

        // Restore the current language by KEY, not by index.
        // SetValueWithoutNotify: no onValueChanged event -> no feedback loop.
        int savedIndex = Array.IndexOf(localisationLangKeys, LocalisationManager.instance.languageKey);
        drop.SetValueWithoutNotify(savedIndex >= 0 ? savedIndex : 0);
        drop.RefreshShownValue();

        _filled = true;
    }

    /// Keeps the selected option in sync if the language changes elsewhere.
    private void RefreshValue()
    {
        if (!_filled || drop == null) return;
        if (localisationLangKeys == null) return;

        int idx = Array.IndexOf(localisationLangKeys, LocalisationManager.instance.languageKey);
        drop.SetValueWithoutNotify(idx >= 0 ? idx : 0);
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
        // Objects translate themselves via OnLanguageChanged;
        // UpdateLocalisationObjects() below is just a safety net.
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
