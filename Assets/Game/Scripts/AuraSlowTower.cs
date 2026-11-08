using UnityEngine;

public class AuraSlowTower : Building, IHasRadius
{
    [Header("Aura Settings")]
    [SerializeField] private float range = 4f;
    [SerializeField] private float slowMultiplier = 0.5f;
    [SerializeField] private float slowDuration = 0.5f;
    [SerializeField] private float energyCostPerSecond = 2f;

    public float Radius => range;

    protected override void Update()
    {
        base.Update();
        if (!IsAlive) return;

        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        bool didSlow = false;

        foreach (var e in enemies)
        {
            if (!e.IsAlive) continue;
            if (Vector2.Distance(transform.position, e.transform.position) <= range)
            {
                e.ApplySlow(slowMultiplier, slowDuration);
                didSlow = true;
            }
        }

        // Если кого-то замедлили, тратим энергию
        if (didSlow)
        {
            TrySpendEnergy(energyCostPerSecond * Time.deltaTime);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}