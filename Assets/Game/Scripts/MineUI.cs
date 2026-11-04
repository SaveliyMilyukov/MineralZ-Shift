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

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (panel != null) panel.SetActive(false);
        if (upgradeButton != null) upgradeButton.onClick.AddListener(OnUpgradeClicked);
        if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);
    }

    public void OpenPanel(Mine mine)
    {
        _currentMine = mine;
        if (panel != null) panel.SetActive(true);
        UpdateUI();
    }

    public void ClosePanel()
    {
        _currentMine = null;
        if (panel != null) panel.SetActive(false);
    }

    private void UpdateUI()
    {
        if (_currentMine == null) return;

        if (levelText != null) levelText.text = $"Уровень шахты: {_currentMine.CurrentLevel}";

        MineLevelData nextLevel = _currentMine.GetNextLevelData();

        if (nextLevel == null)
        {
            if (infoText != null) 
            {
                var maxLevel = _currentMine.Levels[_currentMine.CurrentLevel - 1];
                infoText.text = $"Добывает: {_currentMine.AssignedOre} ({maxLevel.ProductionAmount} шт. за ночь)\n(Максимум)";
            }
            if (costText != null) costText.text = "";
            
            if (upgradeButton != null) upgradeButton.gameObject.SetActive(false);
            
            foreach (var btn in oreChoiceButtons) if (btn != null) btn.gameObject.SetActive(false);
            return;
        }

        if (_currentMine.CurrentLevel == 0)
        {
            if (infoText != null) infoText.text = "Выберите ресурс для добычи:";
            if (costText != null) costText.text = $"Стоимость 1 ур: {nextLevel.RequiredOreAmount} Ресурса и {nextLevel.RequiredCalciteAmount} Кальцита";
            
            if (upgradeButton != null) upgradeButton.gameObject.SetActive(false); 
            
            foreach (var btn in oreChoiceButtons) if (btn != null) btn.gameObject.SetActive(true);
        }
        else
        {
            var prevLevel = _currentMine.Levels[_currentMine.CurrentLevel - 1];
            if (infoText != null) infoText.text = $"Добывает: {_currentMine.AssignedOre} ({prevLevel.ProductionAmount} шт. за ночь)";
            
            if (costText != null) costText.text = $"Стоимость: {nextLevel.RequiredOreAmount} {_currentMine.AssignedOre} и {nextLevel.RequiredCalciteAmount} Кальцита";
            
            if (upgradeButton != null) upgradeButton.gameObject.SetActive(true);

            foreach (var btn in oreChoiceButtons) if (btn != null) btn.gameObject.SetActive(false);
        }
    }

    // ==========================================
    // МЕТОДЫ ДЛЯ КНОПОК (без аргументов)
    // ==========================================

    public void SelectLapis()     => TrySelectOre(OreType.Lapis);
    public void SelectAmethyst()  => TrySelectOre(OreType.Amethyst);
    public void SelectMalachite() => TrySelectOre(OreType.Malachite);
    public void SelectRuby()      => TrySelectOre(OreType.Ruby);
    public void SelectSulfur()    => TrySelectOre(OreType.Sulfur);
    public void SelectCalcite()   => TrySelectOre(OreType.Calcite);

    private void TrySelectOre(OreType chosenOre)
    {
        if (_currentMine == null || _currentMine.CurrentLevel > 0) return;
        
        if (_currentMine.TryUpgrade(chosenOre))
        {
            UpdateUI();
        }
        else
        {
            Debug.LogWarning($"[MineUI] Не хватает ресурсов для улучшения на {chosenOre}!");
        }
    }

    private void OnUpgradeClicked()
    {
        if (_currentMine == null) return;
        if (_currentMine.TryUpgrade())
        {
            UpdateUI();
        }
        else
        {
            Debug.LogWarning("[MineUI] Не хватает ресурсов для улучшения!");
        }
    }
}