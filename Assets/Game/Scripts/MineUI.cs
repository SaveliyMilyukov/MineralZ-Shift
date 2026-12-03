using UnityEngine;
using UnityEngine.UI;

public class MineUI : MonoBehaviour
{
    public static MineUI Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Text levelText;
    [SerializeField] private Text infoText;
    [SerializeField] private Text costText;
    [SerializeField] private Button upgradeButton;
    [SerializeField] private Button closeButton;

    [Header("Selection for Level 1")]
    [SerializeField] private Button[] oreChoiceButtons; 

    public bool IsOpen => panel != null && panel.activeSelf;

    private Mine _currentMine;
    private OreType _previewOre = OreType.None;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (panel != null) panel.SetActive(false);
        if (upgradeButton != null) upgradeButton.onClick.AddListener(OnUpgradeClicked);
        if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);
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
        // Re-render the open panel in the new language
        if (IsOpen && _currentMine != null) UpdateUI();
    }

    public void OpenPanel(Mine mine)
    {
        _currentMine = mine;
        _previewOre = mine.AssignedOre;
        if (panel != null) panel.SetActive(true);
        UpdateUI();
    }

    public void ClosePanel()
    {
        _currentMine = null;
        _previewOre = OreType.None;
        if (panel != null) panel.SetActive(false);
    }

    private void UpdateUI()
    {
        if (_currentMine == null) return;

        if (levelText != null) levelText.text = Loc.TF("mine_level", _currentMine.CurrentLevel);

        MineLevelData nextLevel = _currentMine.GetNextLevelData();

        if (nextLevel == null)
        {
            if (infoText != null) 
            {
                var maxLevel = _currentMine.Levels[_currentMine.CurrentLevel - 1];
                infoText.text = Loc.TF("mine_produces_max", GetOreName(_currentMine.AssignedOre), maxLevel.ProductionAmount);
            }
            if (costText != null) costText.text = "";
            if (upgradeButton != null) upgradeButton.gameObject.SetActive(false);
            foreach (var btn in oreChoiceButtons) if (btn != null) btn.gameObject.SetActive(false);
            return;
        }

        if (_currentMine.CurrentLevel == 0)
        {
            if (infoText != null)
            {
                infoText.text = _previewOre == OreType.None
                    ? Loc.T("mine_select", "Select resource to mine:")
                    : Loc.TF("mine_selected", GetOreName(_previewOre));
            }
            
            if (costText != null)
            {
                if (_previewOre == OreType.Calcite)
                {
                    int total = nextLevel.RequiredOreAmount + nextLevel.RequiredCalciteAmount;
                    costText.text = Loc.TF("mine_cost_l1_calcite", total);
                }
                else
                {
                    costText.text = Loc.TF("mine_cost_l1", nextLevel.RequiredOreAmount, nextLevel.RequiredCalciteAmount);
                }
            }
            
            // Показываем кнопку Upgrade только если ресурс выбран
            if (upgradeButton != null) upgradeButton.gameObject.SetActive(_previewOre != OreType.None); 
            
            foreach (var btn in oreChoiceButtons) if (btn != null) btn.gameObject.SetActive(true);
        }
        else
        {
            var prevLevel = _currentMine.Levels[_currentMine.CurrentLevel - 1];
            if (infoText != null) infoText.text = Loc.TF("mine_produces", GetOreName(_currentMine.AssignedOre), prevLevel.ProductionAmount);
            
            if (costText != null)
            {
                if (_currentMine.AssignedOre == OreType.Calcite)
                {
                    int total = nextLevel.RequiredOreAmount + nextLevel.RequiredCalciteAmount;
                    costText.text = Loc.TF("mine_cost_calcite", total);
                }
                else
                {
                    costText.text = Loc.TF("mine_cost", nextLevel.RequiredOreAmount, GetOreName(_currentMine.AssignedOre), nextLevel.RequiredCalciteAmount);
                }
            }
            
            if (upgradeButton != null) upgradeButton.gameObject.SetActive(true);
            foreach (var btn in oreChoiceButtons) if (btn != null) btn.gameObject.SetActive(false);
        }
    }

    /// Ore display name: localized via the "ore_<name>" key, English enum name as fallback.
    private static string GetOreName(OreType ore)
    {
        if (ore == OreType.None) return Loc.T("ore_none", "None");
        string key = "ore_" + ore.ToString().ToLower();
        return Loc.T(key, ore.ToString());
    }

    // МЕТОДЫ ДЛЯ КНОПОК
    public void SelectLapis()     => TrySelectOre(OreType.Lapis);
    public void SelectAmethyst()  => TrySelectOre(OreType.Amethyst);
    public void SelectMalachite() => TrySelectOre(OreType.Malachite);
    public void SelectRuby()      => TrySelectOre(OreType.Ruby);
    public void SelectSulfur()    => TrySelectOre(OreType.Sulfur);
    public void SelectCalcite()   => TrySelectOre(OreType.Calcite);

    private void TrySelectOre(OreType chosenOre)
    {
        if (_currentMine == null || _currentMine.CurrentLevel > 0) return;
        
        _previewOre = chosenOre;
        UpdateUI();

        // Пытаемся улучшить (если хватает ресурсов)
        if (_currentMine.TryUpgrade(chosenOre))
        {
            UpdateUI();
        }
    }

    private void OnUpgradeClicked()
    {
        if (_currentMine == null) return;
        if (_currentMine.TryUpgrade(_previewOre))
        {
            UpdateUI();
        }
    }
}
