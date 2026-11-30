using UnityEngine;
using UnityEngine.UI;

public class BossHealthUI : MonoBehaviour
{
    public static BossHealthUI Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Image healthFillImage;
    [SerializeField] private Text bossNameText;

    private Enemy _currentBoss;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (panel != null) panel.SetActive(false);
    }

    public void ShowBoss(Enemy boss)
    {
        _currentBoss = boss;
        if (bossNameText != null) bossNameText.text = boss.name.Replace("(Clone)", "").ToUpper();
        if (panel != null) panel.SetActive(true);
    }

    void Update()
    {
        // Если босс умер, ушел в пул или его нет на сцене
        if (_currentBoss == null || !_currentBoss.IsAlive)
        {
            // Пытаемся найти живого босса на карте, вдруг он просто переродился
            Boss[] bosses = FindObjectsByType<Boss>(FindObjectsSortMode.None);
            if (bosses.Length > 0)
            {
                _currentBoss = bosses[0];
                if (bossNameText != null) bossNameText.text = _currentBoss.name.Replace("(Clone)", "").ToUpper();
            }
            else
            {
                if (panel != null && panel.activeSelf) panel.SetActive(false);
                _currentBoss = null;
                return;
            }
        }

        // Обновляем полоску
        if (panel != null && !panel.activeSelf) panel.SetActive(true);

        if (healthFillImage != null && _currentBoss.MaxHealth > 0)
        {
            healthFillImage.fillAmount = (float)_currentBoss.CurrentHealth / _currentBoss.MaxHealth;
        }
    }
}