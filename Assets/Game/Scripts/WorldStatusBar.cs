using UnityEngine;

public class WorldStatusBar : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Ссылка на визуальный скрипт полоски. Если пусто, найдет автоматически в детях.")]
    [SerializeField] private StatusBar statusBar;

    [Header("Settings")]
    [SerializeField] private bool alwaysShow = false;

    private bool _isVisible;

    void Awake()
    {
        Initialize();
    }

    public void Initialize()
    {
        if (statusBar == null)
            statusBar = GetComponentInChildren<StatusBar>(true);

        if (statusBar != null)
            statusBar.gameObject.SetActive(false);
    }

    public void UpdateBars(int hp, int maxHp, int shield, int maxShield, float energy, float maxEnergy)
    {
        if (statusBar == null) return;

        // Показываем полоску, если объект ранен, потратил щит или энергию
        bool needsVisible = alwaysShow || (hp < maxHp) || (shield < maxShield) || (energy < maxEnergy);
        
        if (needsVisible != _isVisible)
        {
            _isVisible = needsVisible;
            statusBar.gameObject.SetActive(_isVisible);
        }

        if (_isVisible)
        {
            statusBar.SetValues(hp, maxHp, shield, maxShield, energy, maxEnergy);
        }
    }
}