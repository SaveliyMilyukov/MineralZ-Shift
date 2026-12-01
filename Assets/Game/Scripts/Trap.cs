using UnityEngine;

public class Trap : Building
{
    [Header("Trap Stats")]
    [SerializeField] protected int damage = 5;
    [SerializeField] protected float cooldown = 1f;
    [SerializeField] private Animator animator;

    /// Trap damage: base + upgrades (DamageBonus)
    protected int EffectiveDamage => damage + (_upgrade != null ? Mathf.RoundToInt(_upgrade.GetTotalDamageBonus()) : 0);

    protected float _cooldownTimer;
    private BuildingUpgrade _upgrade;

    public override bool IsBlockingPath => false;

    protected override void Awake()
    {
        base.Awake();
        maxEnergy = 0;
        maxShield = 0;
        isInvisible = true;

        _upgrade = GetComponent<BuildingUpgrade>();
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
                e.TakeDamage(EffectiveDamage);
                _cooldownTimer = cooldown;

                if (animator != null) animator.SetTrigger("Trap");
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
