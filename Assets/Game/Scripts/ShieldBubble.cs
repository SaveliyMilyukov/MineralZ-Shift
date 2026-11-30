using UnityEngine;

public class ShieldBubble : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float maxHealth = 50f;
    [SerializeField] private float lifetime = 10f;

    private float _currentHealth;
    private float _lifetimeTimer;
    private Building _targetBuilding;
    private WorldStatusBar _statusBar;

    public void Setup(Building building, float health, float duration)
    {
        _targetBuilding = building;
        maxHealth = health;
        _currentHealth = maxHealth;
        lifetime = duration;
        _lifetimeTimer = lifetime;

        // Инициализация полоски
        _statusBar = GetComponentInChildren<WorldStatusBar>();
        if (_statusBar == null) _statusBar = gameObject.AddComponent<WorldStatusBar>();
        _statusBar.Initialize();
        UpdateUI();
    }

    void Update()
    {
        if (_targetBuilding == null || !_targetBuilding.IsAlive)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = _targetBuilding.transform.position;

        _lifetimeTimer -= Time.deltaTime;
        if (_lifetimeTimer <= 0) Destroy(gameObject);
    }

    public void TakeDamage(float damage)
    {
        _currentHealth -= damage;
        UpdateUI();

        if (_currentHealth <= 0) Destroy(gameObject);
    }

    private void UpdateUI()
    {
        if (_statusBar != null)
            _statusBar.UpdateBars((int)_currentHealth, (int)maxHealth, 0, 0, 0, 0);
    }
}