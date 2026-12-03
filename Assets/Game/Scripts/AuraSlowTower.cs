using UnityEngine;

public class AuraSlowTower : Building, IHasRadius
{
    [Header("Aura Settings")]
    [SerializeField] private float range = 4f;
    [Tooltip("Enemy speed multiplier inside the aura (0.5 = twice as slow)")]
    [SerializeField] private float slowMultiplier = 0.5f;
    [SerializeField] private float slowDuration = 0.5f;
    [SerializeField] private float energyCostPerSecond = 2f;

    [Header("Visuals")]
    [Tooltip("Particle effect played while at least one enemy is slowed (looping recommended).")]
    [SerializeField] private ParticleSystem sparkleEffect;

    public float Radius => EffectiveRange;

    /// Aura range: base + upgrades
    private float EffectiveRange => range + (_upgrade != null ? _upgrade.GetTotalRangeBonus() : 0f);

    /// Slow strength: upgrades (DamageBonus) are subtracted from the speed multiplier,
    /// i.e. each 0.1 of the bonus makes enemies in the aura 10% slower
    private float EffectiveSlowMultiplier => Mathf.Max(0.05f, slowMultiplier - (_upgrade != null ? _upgrade.GetTotalDamageBonus() : 0f));

    private BuildingUpgrade _upgrade;

    protected override void Awake()
    {
        base.Awake();
        _upgrade = GetComponent<BuildingUpgrade>();
    }

    protected override void Update()
    {
        base.Update();
        if (!IsAlive)
        {
            StopSparkle();
            return;
        }

        // "Null Fields" mutator: auras are disabled for this night
        if (MutatorSystem.Mods.AurasDisabled)
        {
            StopSparkle();
            return;
        }

        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        bool didSlow = false;

        foreach (var e in enemies)
        {
            if (!e.IsAlive) continue;
            if (Vector2.Distance(transform.position, e.transform.position) <= EffectiveRange)
            {
                e.ApplySlow(EffectiveSlowMultiplier, slowDuration);
                didSlow = true;
            }
        }

        // Only spend energy when something is actually slowed
        if (didSlow)
            TrySpendEnergy(energyCostPerSecond * Time.deltaTime);

        // Sparkle while enemies are inside the aura, like the Healer beam
        if (sparkleEffect != null)
        {
            if (didSlow) { if (!sparkleEffect.isPlaying) sparkleEffect.Play(); }
            else if (sparkleEffect.isPlaying) sparkleEffect.Stop();
        }
    }

    private void StopSparkle()
    {
        if (sparkleEffect != null && sparkleEffect.isPlaying) sparkleEffect.Stop();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, EffectiveRange);
    }
}
