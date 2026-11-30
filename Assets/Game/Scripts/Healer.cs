using System.Collections.Generic;
using UnityEngine;

public class Healer : Building, IHasRadius
{
    [Header("Healing")]
    [SerializeField] private float healAmount = 10f;
    [SerializeField] private float healInterval = 2f;
    [SerializeField] private float energyCostPerHeal = 5f;
    [SerializeField] private int maxTargets = 3;
    [SerializeField] private float healRange = 5f;

    [Header("Visuals")]
    [SerializeField] private LineRenderer healBeam; 
    [SerializeField] private ParticleSystem sparkleEffect; // НОВОЕ

    public float Radius => healRange;

    private float _healTimer;
    private float _beamTimer;

    protected override void Update()
    {
        base.Update();
        if (!IsAlive) return;

        _healTimer -= Time.deltaTime;
        if (_healTimer <= 0f)
        {
            if (HasEnergy(energyCostPerHeal))
            {
                if (TryHealTargets())
                {
                    TrySpendEnergy(energyCostPerHeal);
                    _healTimer = healInterval;
                    _beamTimer = 0.3f; // Луч горит 0.3 сек
                    
                    if (sparkleEffect != null) sparkleEffect.Play(); // ИСКРЫ
                }
            }
        }

        if (healBeam != null)
        {
            if (_beamTimer > 0) _beamTimer -= Time.deltaTime;
            else healBeam.enabled = false;
        }
    }

    private bool TryHealTargets()
    {
        Building[] allBuildings = FindObjectsByType<Building>(FindObjectsSortMode.None);
        List<Building> targets = new List<Building>();

        foreach (var b in allBuildings)
        {
            if (b == this || !b.IsAlive || b.CurrentHealth >= b.MaxHealth) continue;
            if (Vector2.Distance(transform.position, b.transform.position) <= healRange)
                targets.Add(b);
        }

        if (targets.Count == 0) return false;
        targets.Sort((a, b) => a.CurrentHealth.CompareTo(b.CurrentHealth)); 
        
        int count = Mathf.Min(targets.Count, maxTargets);
        for (int i = 0; i < count; i++)
        {
            targets[i].Heal(Mathf.RoundToInt(healAmount));
        }

        if (healBeam != null && targets.Count > 0)
        {
            healBeam.enabled = true;
            healBeam.SetPosition(0, transform.position);
            healBeam.SetPosition(1, targets[0].transform.position);
        }

        return true;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, healRange);
    }
}