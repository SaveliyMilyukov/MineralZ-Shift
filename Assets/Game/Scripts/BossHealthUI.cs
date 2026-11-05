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
        if (panel != null) panel.SetActive(true);
        if (bossNameText != null) bossNameText.text = boss.name.Replace("(Clone)", "");
    }

    void Update()
    {
        if (_currentBoss == null || !_currentBoss.IsAlive)
        {
            if (panel != null && panel.activeSelf) panel.SetActive(false);
            return;
        }

        if (healthFillImage != null && _currentBoss.MaxHealth > 0)
        {
            healthFillImage.fillAmount = (float)_currentBoss.CurrentHealth / _currentBoss.MaxHealth;
        }
    }
}