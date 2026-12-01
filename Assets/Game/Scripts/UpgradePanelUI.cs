using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// Upgrade panel view. Opens by UpgradeInteractor (LMB on a building),
/// shows the next level cost and bonuses, buys the upgrade on button click.
/// Resource names are colored through the existing TooltipSystem color tags.
/// The resource-to-tag mapping is configured in the inspector.
public class UpgradePanelUI : MonoBehaviour
{
    [Serializable]
    public class ResourceTagEntry
    {
        public OreType Type;
        public string Tag;
    }

    [Header("References")]
    [SerializeField] private GameObject _panel;
    [SerializeField] private Text _titleText;
    [SerializeField] private Text _levelText;
    [SerializeField] private Text _costText;
    [SerializeField] private Text _bonusText;
    [SerializeField] private Button _upgradeButton;
    [SerializeField] private Button _closeButton;

    [Header("Labels (player-facing, localized later)")]
    [SerializeField] private string _titleString = "Upgrade";
    [SerializeField] private string _upgradeButtonString = "Upgrade";
    [SerializeField] private string _maxLevelString = "Max";
    [SerializeField] private string _freeString = "Free";
    [SerializeField] private string _costPrefix = "Cost: ";

    [Header("Resource Tags (must match TooltipSystem Color Tags)")]
    [SerializeField] private List<ResourceTagEntry> _resourceTags = new List<ResourceTagEntry>
    {
        new ResourceTagEntry { Type = OreType.Lapis,      Tag = "lap" },
        new ResourceTagEntry { Type = OreType.Amethyst,   Tag = "amt" },
        new ResourceTagEntry { Type = OreType.Malachite,  Tag = "mal" },
        new ResourceTagEntry { Type = OreType.Ruby,       Tag = "rub" },
        new ResourceTagEntry { Type = OreType.Sulfur,     Tag = "sul" },
        new ResourceTagEntry { Type = OreType.Calcite,    Tag = "cal" }
    };

    private BuildingUpgrade _current;
    private Building _building;

    private void Awake()
    {
        if (_upgradeButton != null) _upgradeButton.onClick.AddListener(OnUpgradeClicked);
        if (_closeButton != null) _closeButton.onClick.AddListener(Hide);

        // Rich text is required for colored resource names
        if (_costText != null) _costText.supportRichText = true;
        if (_bonusText != null) _bonusText.supportRichText = true;

        // Panel starts hidden - the interactor opens it on click
        if (_panel != null) _panel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_upgradeButton != null) _upgradeButton.onClick.RemoveListener(OnUpgradeClicked);
        if (_closeButton != null) _closeButton.onClick.RemoveListener(Hide);
    }

    /// Called by UpgradeInteractor with the upgrade component of the clicked building
    public void Show(BuildingUpgrade upgrade)
    {
        if (upgrade == null) return;
        _current = upgrade;
        _building = upgrade.GetComponent<Building>();

        if (_panel != null) _panel.SetActive(true);
        Refresh();
    }

    public void Hide()
    {
        _current = null;
        _building = null;
        if (_panel != null) _panel.SetActive(false);
    }

    private void Update()
    {
        if (_current == null) return;

        // The building might be destroyed while the panel is open
        if (_building == null || !_building.IsAlive) { Hide(); return; }

        // Refresh every frame: resources change, the button state must follow
        Refresh();
    }

    private void Refresh()
    {
        if (_titleText != null)
            _titleText.text = _titleString;

        int levelCount = _current.LevelCount;
        int currentIndex = _current.CurrentLevelIndex;

        if (currentIndex >= levelCount)
        {
            // Max level: cost and bonuses show the "max" label, the button is disabled
            if (_levelText != null) _levelText.text = $"{_maxLevelString} ({currentIndex}/{levelCount})";
            if (_costText != null) _costText.text = _maxLevelString;
            if (_bonusText != null) _bonusText.text = string.Empty;
            if (_upgradeButton != null)
            {
                _upgradeButton.interactable = false;
                var btnLabel = _upgradeButton.GetComponentInChildren<Text>();
                if (btnLabel != null) btnLabel.text = _maxLevelString;
            }
            return;
        }

        if (_levelText != null) _levelText.text = $"Level {currentIndex} / {levelCount}";

        BuildingUpgradeLevel next = _current.GetNextLevel();
        if (next == null) return;

        // "Greed" mutator: display and charge the scaled price
        List<ResourceCost> scaledCosts = MutatorSystem.ApplyCostMult(next.Cost);

        if (_costText != null) _costText.text = BuildCostText(scaledCosts);
        if (_bonusText != null) _bonusText.text = BuildBonusText(next);

        if (_upgradeButton != null)
        {
            _upgradeButton.interactable = PlayerResources.Instance != null && PlayerResources.Instance.CanAfford(scaledCosts);
            var btnLabel = _upgradeButton.GetComponentInChildren<Text>();
            if (btnLabel != null) btnLabel.text = _upgradeButtonString;
        }
    }

    private void OnUpgradeClicked()
    {
        if (_current == null) return;
        if (_current.TryUpgrade())
            Refresh();
    }

    private string BuildCostText(List<ResourceCost> costs)
    {
        if (costs == null || costs.Count == 0) return _freeString;

        StringBuilder sb = new StringBuilder(_costPrefix);
        bool first = true;
        foreach (var c in costs)
        {
            if (c.Amount <= 0) continue;
            if (!first) sb.Append(", ");
            sb.Append($"{ColoredResource(c.Type)} {c.Amount}");
            first = false;
        }
        return sb.ToString();
    }

    /// Wraps the resource name in its TooltipSystem color tag (lap, amt, ...).
    /// ParseTags turns the tag into <color=#hex>. Without a tag or without
    /// TooltipSystem in the scene the name stays plain text - no raw tags ever.
    private string ColoredResource(OreType type)
    {
        string name = type.ToString();

        string tag = null;
        if (_resourceTags != null)
        {
            foreach (var entry in _resourceTags)
            {
                if (entry.Type == type && !string.IsNullOrEmpty(entry.Tag))
                {
                    tag = entry.Tag;
                    break;
                }
            }
        }

        if (tag == null || TooltipSystem.Instance == null) return name;
        return TooltipSystem.Instance.ParseTags($"<{tag}>{name}</{tag}>");
    }

    private string BuildBonusText(BuildingUpgradeLevel level)
    {
        List<string> parts = new List<string>();

        if (level.DamageBonus != 0) parts.Add($"+damage: {level.DamageBonus}");
        if (level.HpBonus != 0) parts.Add($"+HP: {level.HpBonus}");
        if (level.ShieldBonus != 0) parts.Add($"+shield: {level.ShieldBonus}");
        if (level.EnergyBonus != 0) parts.Add($"+energy: {level.EnergyBonus}");
        if (!Mathf.Approximately(level.FireRateMult, 1f)) parts.Add($"attack speed: x{level.FireRateMult:0.00}");
        if (level.RangeBonus != 0) parts.Add($"+range: {level.RangeBonus:0.0}");

        return parts.Count > 0 ? string.Join("\n", parts) : "-";
    }
}
