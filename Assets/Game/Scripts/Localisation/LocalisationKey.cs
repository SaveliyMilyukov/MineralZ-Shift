
using System;
using UnityEngine;


[Serializable]
public class LocalisationKey
{
  public string wordKey;
  public WordOnLanguage[] translations;

  public string Translate(string languageKey)
  {
    string str = "#" + languageKey + " " + wordKey;
        if (translations.Length > 0) str = translations[0].word;
    for (int index = 0; index < translations.Length; ++index)
    {
      if (translations[index].languageKey == languageKey)
      {
        str = translations[index].word;
        break;
      }
    }
    return str;
  }

    /*public Sprite TranslateImage(string languageKey)
    {
        Sprite img = null;
        for (int index = 0; index < translations.Length; ++index)
        {
            if (translations[index].languageKey == languageKey)
            {
                img = translations[index].image;
                break;
            }
        }
        return img;
    }*/

    [Serializable]
  public class WordOnLanguage
  {
    public string languageKey = "russian";
    [TextArea]public string word;
    //public Sprite image;
  }
}
