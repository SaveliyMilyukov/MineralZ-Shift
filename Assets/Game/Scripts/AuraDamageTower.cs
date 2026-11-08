using UnityEngine;

public class AuraDamageTower : Building, IHasRadius
{
    [Header("Aura Settings")]
    [SerializeField] private float range = 4f;

    public float Radius => range;

    public static AuraDamageTower GetAuraAt(Vector3 pos)
    {
        AuraDamageTower[] auras = FindObjectsByType<AuraDamageTower>(FindObjectsSortMode.None);
        foreach (var aura in auras)
        {
            if (!aura.IsAlive) continue;
            if (Vector2.Distance(pos, aura.transform.position) <= aura.range)
                return aura;
        }
        return null;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}