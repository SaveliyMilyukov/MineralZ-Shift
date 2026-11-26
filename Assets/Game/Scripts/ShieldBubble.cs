using UnityEngine;

public class ShieldBubble : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float maxHealth = 50f;
    [SerializeField] private float lifetime = 10f;

    private float _currentHealth;
    private float _lifetimeTimer;
    private Building _targetBuilding;

    public void Setup(Building building, float health, float duration)
    {
        _targetBuilding = building;
        maxHealth = health;
        _currentHealth = maxHealth;
        lifetime = duration;
        _lifetimeTimer = lifetime;
    }

    void Update()
    {
        if (_targetBuilding == null || !_targetBuilding.IsAlive)
        {
            Destroy(gameObject);
            return;
        }

        // Следуем за зданием
        transform.position = _targetBuilding.transform.position;

        // Таймер жизни
        _lifetimeTimer -= Time.deltaTime;
        if (_lifetimeTimer <= 0)
        {
            Destroy(gameObject);
        }
    }

    public void TakeDamage(float damage)
    {
        _currentHealth -= damage;
        if (_currentHealth <= 0)
        {
            // Визуальный эффект разрушения (можно добавить партиклы)
            Destroy(gameObject);
        }
    }
}