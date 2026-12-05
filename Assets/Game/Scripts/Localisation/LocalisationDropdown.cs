using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class LocalisationDropdown : LocalisationObject
{
    [SerializeField] protected LocalisationDropdownLangKey[] keys_;
    [SerializeField] protected Dropdown dropdown;

    public override void Translate(string textAdd_ = "")
    {
        if (!EnsureDropdown()) return;
        if (LocalisationManager.instance == null) return;

        string lang = LocalisationManager.instance.languageKey;

        LocalisationDropdownLangKey match = null;
        for (int i = 0; i < keys_.Length; i++)
        {
            if (keys_[i] != null && keys_[i].langKey == lang) { match = keys_[i]; break; }
        }
        if (match == null && keys_ != null && keys_.Length > 0) match = keys_[0]; // fallback: first entry
        if (match == null || match.options == null || match.options.Count == 0) return;

        int value = dropdown.value;

        // Copy, not a reference: dropdown owns its options list
        dropdown.options = new List<Dropdown.OptionData>(match.options);
        dropdown.value = Mathf.Clamp(value, 0, match.options.Count - 1);
        dropdown.RefreshShownValue();
    }

    private bool EnsureDropdown()
    {
        if (dropdown != null) return true;

        Debug.LogWarning(gameObject.name + " LocalisationDropdown.dropdown == null!");
        dropdown = GetComponent<Dropdown>();
        if (dropdown == null)
        {
            Debug.LogError(gameObject.name + " LocalisationDropdown haven't dropdown!");
            return false;
        }
        return true;
    }

    [System.Serializable]
    public class LocalisationDropdownLangKey
    {
        public string langKey;
        public List<Dropdown.OptionData> options;
    }
}
