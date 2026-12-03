using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class TooltipSystem : MonoBehaviour
{
    public static TooltipSystem Instance;

    [System.Serializable]
    public struct ColorTag
    {
        public string Tag;
        public Color Color;
    }

    [Header("References")]
    [SerializeField] private GameObject tooltipPanel;
    [SerializeField] private Text tooltipText;
    [SerializeField] private RectTransform canvasRect;

    [Header("Settings")]
    [SerializeField] private Vector2 offset = new Vector2(15f, -15f);

    [Header("Color Tags")]
    [SerializeField] private List<ColorTag> colorTags = new List<ColorTag>();

    private Dictionary<string, string> _colorLookup;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        
        BuildLookup();

        if (tooltipText != null)
            tooltipText.supportRichText = true;

        Hide();
    }

    private void BuildLookup()
    {
        _colorLookup = new Dictionary<string, string>();
        
        if (colorTags == null) return;

        foreach (var tag in colorTags)
        {
            if (string.IsNullOrEmpty(tag.Tag)) continue;
            
            string hex = ColorUtility.ToHtmlStringRGB(tag.Color);
            _colorLookup[tag.Tag] = hex;
        }
    }

    public static void Show(string text)
    {
        if (Instance == null) return;
        
        // If a translation key matching the raw text exists - use it, otherwise keep the text as is.
        // Color tags like <lap>/<amt> are part of the string and pass through untouched.
        string localized = Loc.T(text, text);

        Instance.tooltipText.text = Instance.ParseTags(localized);
        Instance.tooltipPanel.SetActive(true);
    }

    public static void Hide()
    {
        if (Instance == null) return;
        Instance.tooltipPanel.SetActive(false);
    }

    // СДЕЛАНО ПУБЛИЧНЫМ (для IncomeUI)
    public string ParseTags(string rawText)
    {
        if (string.IsNullOrEmpty(rawText) || _colorLookup == null) return rawText;

        string parsed = rawText;

        foreach (var kvp in _colorLookup)
        {
            string tag = kvp.Key;
            string hex = kvp.Value;

            parsed = parsed.Replace($"<{tag}>", $"<color=#{hex}>");
            parsed = parsed.Replace($"</{tag}>", "</color>");
        }

        return parsed;
    }

    void Update()
    {
        if (!tooltipPanel.activeSelf) return;

        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, Input.mousePosition, canvasRect.GetComponent<Canvas>().worldCamera, out localPoint);
        
        localPoint += offset;

        float tooltipW = tooltipPanel.GetComponent<RectTransform>().rect.width;
        float tooltipH = tooltipPanel.GetComponent<RectTransform>().rect.height;
        Vector2 canvasSize = canvasRect.rect.size;

        if (localPoint.x + tooltipW > canvasSize.x / 2f)
            localPoint.x -= (tooltipW + offset.x * 2);

        if (localPoint.y - tooltipH < -canvasSize.y / 2f)
            localPoint.y += (tooltipH + offset.y * 2);

        localPoint.x = Mathf.Max(localPoint.x, -canvasSize.x / 2f);
        localPoint.y = Mathf.Min(localPoint.y, canvasSize.y / 2f);

        tooltipPanel.GetComponent<RectTransform>().localPosition = localPoint;
    }
}
