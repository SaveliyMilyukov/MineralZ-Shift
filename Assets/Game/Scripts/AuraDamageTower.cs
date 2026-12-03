using System.Collections.Generic;
using UnityEngine;

public class AuraDamageTower : Building, IHasRadius
{
    [Header("Aura Settings")]
    [SerializeField] private float range = 4f;
    [Tooltip("How much cannon damage is multiplied inside the aura")]
    [SerializeField] private float damageMultiplier = 2f;

    [Header("Visuals")]
    [Tooltip("Line drawn from the aura to every buffed cannon. Positions are set from code.")]
    [SerializeField] private LineRenderer buffLine;
    [Tooltip("Particle effect played while at least one cannon is buffed (looping recommended).")]
    [SerializeField] private ParticleSystem sparkleEffect;
    [Tooltip("How often the buffed-cannon list is refreshed (seconds).")]
    [SerializeField] private float visualRefreshInterval = 0.25f;

    public float Radius => EffectiveRange;

    /// Aura range: base + upgrades
    private float EffectiveRange => range + (_upgrade != null ? _upgrade.GetTotalRangeBonus() : 0f);

    /// Aura strength: base + upgrades (DamageBonus is added to the multiplier)
    private float EffectiveMultiplier => damageMultiplier + (_upgrade != null ? _upgrade.GetTotalDamageBonus() : 0f);

    private BuildingUpgrade _upgrade;
    private float _visualTimer;
    private bool _hasTargets;

    protected override void Awake()
    {
        base.Awake();
        _upgrade = GetComponent<BuildingUpgrade>();
        if (buffLine != null) buffLine.enabled = false;
    }

    protected override void Update()
    {
        base.Update();
        if (!IsAlive)
        {
            HideVisuals();
            return;
        }

        _visualTimer -= Time.deltaTime;
        if (_visualTimer <= 0f)
        {
            _visualTimer = visualRefreshInterval;
            RefreshVisuals();
        }
    }

    private void RefreshVisuals()
    {
        // "Null Fields" mutator: auras are disabled for this night
        if (MutatorSystem.Mods.AurasDisabled)
        {
            HideVisuals();
            return;
        }

        Cannon[] cannons = FindObjectsByType<Cannon>(FindObjectsSortMode.None);
        List<Transform> targets = new List<Transform>();

        foreach (var c in cannons)
        {
            if (c == null || !c.IsAlive) continue;
            if (Vector2.Distance(transform.position, c.transform.position) <= EffectiveRange)
                targets.Add(c.transform);
        }

        _hasTargets = targets.Count > 0;

        if (buffLine != null)
        {
            if (_hasTargets)
            {
                buffLine.enabled = true;
                buffLine.positionCount = targets.Count + 1;
                buffLine.SetPosition(0, transform.position);
                for (int i = 0; i < targets.Count; i++)
                    buffLine.SetPosition(i + 1, targets[i].position);
            }
            else
            {
                buffLine.enabled = false;
            }
        }

        if (sparkleEffect != null)
        {
            if (_hasTargets) { if (!sparkleEffect.isPlaying) sparkleEffect.Play(); }
            else if (sparkleEffect.isPlaying) sparkleEffect.Stop();
        }
    }

    private void HideVisuals()
    {
        _hasTargets = false;
        if (buffLine != null) buffLine.enabled = false;
        if (sparkleEffect != null && sparkleEffect.isPlaying) sparkleEffect.Stop();
    }

    /// Cannons ask "am I buffed right now?".
    /// Returns the buff multiplier (e.g. 2.0) or 0 if there is no aura
    /// or the "Null Fields" mutator disabled it.
    public static float GetBuffMultiplierAt(Vector3 pos)
    {
        if (MutatorSystem.Mods.AurasDisabled) return 0f;

        AuraDamageTower[] auras = FindObjectsByType<AuraDamageTower>(FindObjectsSortMode.None);
        float best = 0f;
        foreach (var aura in auras)
        {
            if (!aura.IsAlive) continue;
            if (Vector2.Distance(pos, aura.transform.position) <= aura.EffectiveRange)
                best = Mathf.Max(best, aura.EffectiveMultiplier);
        }
        return best;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, EffectiveRange);
    }
}
