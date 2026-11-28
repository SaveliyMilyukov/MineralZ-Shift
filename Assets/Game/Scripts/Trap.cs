using UnityEngine;

public class Trap : Building
{
    [Header("Trap Stats")]
    [SerializeField] protected int damage = 5;
    [SerializeField] protected float cooldown = 1f;

    protected float _cooldownTimer;
    
    public override bool IsBlockingPath => false;

    protected override void Awake()
    {
        base.Awake();
        maxEnergy = 0; 
        maxShield = 0;
        isInvisible = true; // Ловушки по умолчанию невидимы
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
            
            // Если враг стоит на клетке с ловушкой
            if (e.GridPosition == GridPosition)
            {
                // Наносим урон
                e.TakeDamage(damage);
                
                // Запускаем кулдаун
                _cooldownTimer = cooldown;
                
                if (AudioManager.Instance != null) 
                    AudioManager.Instance.PlayEnemyAttack();
                
                // ВАЖНО: Прерываем цикл, чтобы ударить только одного врага за раз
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