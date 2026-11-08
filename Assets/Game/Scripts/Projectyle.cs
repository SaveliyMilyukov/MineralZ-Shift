using UnityEngine;

public class Projectile : MonoBehaviour, IPoolable
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float hitRadius = 0.2f;
    [SerializeField] private float maxLifetime = 3f; // Защита от бесконечного полета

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

        transform.position += dir.normalized * speed * Time.deltaTime;
    }
}