using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class ResourcesUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Text targetText;

    [Header("Colors")]
    [SerializeField] private Color lapisColor = new Color(0.20f, 0.40f, 1.00f);
    [SerializeField] private Color amethystColor = new Color(0.90f, 0.40f, 0.90f);
    [SerializeField] private Color malachiteColor = new Color(0.20f, 1.00f, 0.30f);
    [SerializeField] private Color rubyColor = new Color(1.00f, 0.20f, 0.20f);
    [SerializeField] private Color sulfurColor = new Color(1.00f, 0.90f, 0.20f);
    [SerializeField] private Color calciteColor = new Color(1.00f, 0.60f, 0.10f);

    private void Start()
    {
        if (PlayerResources.Instance != null)
            PlayerResources.Instance.OnResourceChanged += OnResourceChanged;
        UpdateUI();
    }

    private void OnDestroy()
    {
        if (PlayerResources.Instance != null)
            PlayerResources.Instance.OnResourceChanged -= OnResourceChanged;
    }

    private void OnEnable()
    {
        LocalisationManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        LocalisationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged() => UpdateUI();

    private void OnResourceChanged(OreType type, int current, int max) => UpdateUI();

    private void UpdateUI()
    {
        if (targetText == null || PlayerResources.Instance == null) return;

        StringBuilder sb = new StringBuilder();
        Append(sb, OreType.Lapis, lapisColor);
        Append(sb, OreType.Amethyst, amethystColor);
        Append(sb, OreType.Malachite, malachiteColor);
        Append(sb, OreType.Ruby, rubyColor);
        Append(sb, OreType.Sulfur, sulfurColor);
        Append(sb, OreType.Calcite, calciteColor);

        targetText.text = sb.ToString();
    }

    private void Append(StringBuilder sb, OreType type, Color color)
    {
        int cur = PlayerResources.Instance.Get(type);
        int max = PlayerResources.Instance.GetMax(type);
        if (cur <= 0 && max <= 0) return;

        string hex = ColorUtility.ToHtmlStringRGB(color);
        sb.AppendLine($"<color=#{hex}>{Loc.Ore(type)}: {cur}/{max}</color>");
    }
}
