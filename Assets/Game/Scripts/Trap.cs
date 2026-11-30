using UnityEngine;

public class Trap : Building
{
    [Header("Trap Stats")]
    [SerializeField] protected int damage = 5;
    [SerializeField] protected float cooldown = 1f;
    [SerializeField] private Animator animator; // НОВОЕ

    protected float _cooldownTimer;
    
    public override bool IsBlockingPath => false;

    protected override void Awake()
    {
        base.Awake();
        maxEnergy = 0; 
        maxShield = 0;
        isInvisible = true; 
        
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    protected override void Update()
    {
        base.Update();
        if (!IsAlive) return;

        _cooldownTimer -= Time.deltaTime;
        if (_cooldownTimer <= 0f) CheckForTargets();
    }

    protected virtual void CheckForTargets()
    {
        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);

        foreach (var e in enemies)
        {
            if (!e.IsAlive) continue;
            
            if (e.GridPosition == GridPosition)
            {
                e.TakeDamage(damage);
                _cooldownTimer = cooldown;
                
                if (animator != null) animator.SetTrigger("Trap"); // АНИМАЦИЯ
                if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyAttack();
                break; 
            }
        }
    }
    
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position, Vector3.one * 0.8f);
    }
}