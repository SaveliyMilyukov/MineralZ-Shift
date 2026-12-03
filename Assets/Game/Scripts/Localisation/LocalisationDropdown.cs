using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class LocalisationDropdown : LocalisationObject
{
    [SerializeField] protected LocalisationDropdownLangKey[] keys_;
    [SerializeField] protected Dropdown dropdown;

    public override void Translate(string textAdd_ = "")
    { 
        if (dropdown == null)
        {
            Debug.LogWarning(gameObject.name + " LocalisationDropdown.dropdown == null!");
            if (GetComponent<Dropdown>())
            {
                dropdown = GetComponent<Dropdown>();
            }
            else
            {
                Debug.LogError(gameObject.name + " LocalisationDropdown haven't dropdown!");
                return;
            }
        }

        if (dropdown != null)
        {
            int value = dropdown.value;

            bool langFound = false;
            for(int i = 0; i < keys_.Length; i++)
            {
                if(keys_[i].langKey == LocalisationManager.instance.languageKey)
                {
                    langFound = true;
                    dropdown.ClearOptions();
                    dropdown.AddOptions(keys_[i].options);
                }
            }
            if(!langFound)
            {
                dropdown.ClearOptions();
                dropdown.AddOptions(keys_[0].options);
            }

            dropdown.value = value;
        }
    }

    [System.Serializable]
    public class LocalisationDropdownLangKey
    {
        public string langKey;
        public List<Dropdown.OptionData> options;
    }
}
