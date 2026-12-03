using UnityEngine;

/// <summary>
/// One-line access to translations from code:
///   Loc.T("btn_play")
///   Loc.TF("wave_started", 3)      -> "Wave 3 is coming!"
///   Loc.T("btn_play", "Play")      -> fallback if the key is missing
///   Loc.Ore(OreType.Lapis)         -> "Lapis" / "Лазурит" (ore_lapis key)
///   Loc.Cost(OreType.Lapis, 5)     -> colored "<lap>Lapis: 5</lap>"
///   Loc.HasKey("building_wall")    -> true if the key exists in translation.json
/// </summary>
public static class Loc
{
    public static string T(string key, string fallback = null)
    {
        if (LocalisationManager.instance == null) return fallback ?? key;

        LocalisationKey k = LocalisationManager.instance.FindTranslationKey(key);
        if (k == null) return fallback ?? key;

        string result = k.Translate(LocalisationManager.instance.languageKey);
        return string.IsNullOrEmpty(result) ? (fallback ?? key) : result;
    }

    public static string TF(string key, params object[] args)
    {
        return string.Format(T(key), args);
    }

    /// True if the translation key exists in the loaded file.
    public static bool HasKey(string key)
    {
        if (LocalisationManager.instance == null) return false;
        return LocalisationManager.instance.FindTranslationKey(key) != null;
    }

    /// Localized ore name via the "ore_<name>" key. Falls back to the English enum name.
    public static string Ore(OreType type)
    {
        if (type == OreType.None) return T("ore_none", "None");
        return T("ore_" + type.ToString().ToLower(), type.ToString());
    }

    /// Default OreType -> TooltipSystem color tag mapping (must match TooltipSystem Color Tags).
    public static string Tag(OreType type)
    {
        switch (type)
        {
            case OreType.Lapis: return "lap";
            case OreType.Amethyst: return "amt";
            case OreType.Malachite: return "mal";
            case OreType.Ruby: return "rub";
            case OreType.Sulfur: return "sul";
            case OreType.Calcite: return "cal";
            default: return null;
        }
    }

    /// Colored "Name: N" string for tooltips and panels.
    /// Without a tag or without TooltipSystem in the scene the text stays plain.
    public static string Cost(OreType type, int amount)
    {
        string text = $"{Ore(type)}: {amount}";
        string tag = Tag(type);
        if (tag == null || TooltipSystem.Instance == null) return text;
        return TooltipSystem.Instance.ParseTags($"<{tag}>{text}</{tag}>");
    }
}
