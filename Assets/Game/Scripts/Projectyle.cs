using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float hitRadius = 0.2f;

    private Transform _target;
    private int _damage;
    private GameObject _owner;

    public void Setup(Transform target, int damage, GameObject owner = null)
    {
        _target = target;
        _damage = damage;
        _owner = owner;
    }

    void Update()
    {
        if (_target == null) { Destroy(gameObject); return; }

        Vector3 dir = _target.position - transform.position;
        float dist = dir.magnitude;
        
        if (dist <= hitRadius)
        {
            var damageable = _target.GetComponent<IDamageable>();
            if (damageable != null) damageable.TakeDamage(_damage);
            Destroy(gameObject);
            return;
        }

        transform.position += dir.normalized * speed * Time.deltaTime;
    }
}