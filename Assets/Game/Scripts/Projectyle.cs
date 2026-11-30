using UnityEngine;

public class Projectile : MonoBehaviour, IPoolable
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float hitRadius = 0.2f;
    [SerializeField] private float maxLifetime = 3f; // Защита от бесконечного полета

    [Header("Orientation")]
    [Tooltip("Поворачивать спрайт по направлению движения.")]
    [SerializeField] private bool rotateToDirection = true;
    [Tooltip("Смещение угла, если спрайт пули изначально смотрит не вправо (например, -90 для спрайта 'носом вверх').")]
    [SerializeField] private float rotationOffset = 0f;
    [Tooltip("Скорость доворота. 0 = мгновенный поворот.")]
    [SerializeField] private float rotationSpeed = 0f;

    private Transform _target;
    private int _damage;
    private float _lifeTimer;

    public void Setup(Transform target, int damage)
    {
        _target = target;
        _damage = damage;
        _lifeTimer = maxLifetime;
    }

    public void OnSpawn()
    {
        _lifeTimer = maxLifetime;
    }

    public void OnDespawn()
    {
        _target = null;
    }

    void Update()
    {
        if (_target == null) 
        { 
            PoolManager.Instance.Despawn(gameObject); 
            return; 
        }

        _lifeTimer -= Time.deltaTime;
        if (_lifeTimer <= 0)
        {
            PoolManager.Instance.Despawn(gameObject);
            return;
        }

        Vector3 dir = _target.position - transform.position;
        float dist = dir.magnitude;
        
        if (dist <= hitRadius)
        {
            var damageable = _target.GetComponent<IDamageable>();
            if (damageable != null) damageable.TakeDamage(_damage);
            
            PoolManager.Instance.Despawn(gameObject);
            return;
        }

        Vector3 moveDir = dir.normalized;
        transform.position += moveDir * speed * Time.deltaTime;

        if (rotateToDirection && moveDir.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg + rotationOffset;
            if (rotationSpeed <= 0f)
            {
                // Мгновенный поворот
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
            else
            {
                // Плавный доворот (для медленных снарядов выглядит красивее)
                Quaternion targetRot = Quaternion.Euler(0f, 0f, angle);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }
        }
    }
}
