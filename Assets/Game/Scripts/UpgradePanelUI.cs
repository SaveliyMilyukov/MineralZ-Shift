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

    [Header("Labels (fallback if the translation key is missing)")]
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

    private void OnEnable()
    {
        LocalisationManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        LocalisationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged()
    {
        // Refresh() runs every frame while the panel is open,
        // so the button label and texts pick up the new language automatically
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
            _titleText.text = Loc.T("ui_upgrade_title", _titleString);

        int levelCount = _current.LevelCount;
        int currentIndex = _current.CurrentLevelIndex;

        if (currentIndex >= levelCount)
        {
            // Max level: cost and bonuses show the "max" label, the button is disabled
            if (_levelText != null) _levelText.text = $"{Loc.T("ui_max", _maxLevelString)} ({currentIndex}/{levelCount})";
            if (_costText != null) _costText.text = Loc.T("ui_max", _maxLevelString);
            if (_bonusText != null) _bonusText.text = string.Empty;
            if (_upgradeButton != null)
            {
                _upgradeButton.interactable = false;
                var btnLabel = _upgradeButton.GetComponentInChildren<Text>();
                if (btnLabel != null) btnLabel.text = Loc.T("ui_max", _maxLevelString);
            }
            return;
        }

        if (_levelText != null) _levelText.text = Loc.TF("ui_level", currentIndex, levelCount);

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
            if (btnLabel != null) btnLabel.text = Loc.T("ui_upgrade_btn", _upgradeButtonString);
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
        if (costs == null || costs.Count == 0) return Loc.T("ui_free", _freeString);

        StringBuilder sb = new StringBuilder(Loc.T("ui_cost_prefix", _costPrefix));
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
        string name = Loc.Ore(type);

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

        if (level.DamageBonus != 0) parts.Add(Loc.TF("upgrade_bonus_damage", level.DamageBonus));
        if (level.HpBonus != 0) parts.Add(Loc.TF("upgrade_bonus_hp", level.HpBonus));
        if (level.ShieldBonus != 0) parts.Add(Loc.TF("upgrade_bonus_shield", level.ShieldBonus));
        if (level.EnergyBonus != 0) parts.Add(Loc.TF("upgrade_bonus_energy", level.EnergyBonus));
        if (!Mathf.Approximately(level.FireRateMult, 1f)) parts.Add(Loc.TF("upgrade_bonus_fire_rate", level.FireRateMult.ToString("0.00")));
        if (level.RangeBonus != 0) parts.Add(Loc.TF("upgrade_bonus_range", level.RangeBonus.ToString("0.0")));

        return parts.Count > 0 ? string.Join("\n", parts) : "-";
    }
}
