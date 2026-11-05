using System.Collections.Generic;
using UnityEngine;

public class EnemyMelee : Enemy
{
    [Header("Loot")]
    [SerializeField] private GameObject orePickupPrefab;
    [HideInInspector]
    [SerializeField] private List<LootEntry> lootTable = new List<LootEntry>();

    protected override void TryAttack()
    {
        if (attackTimer > 0f) return;
        attackTimer = attackCooldown;

        if (targetDamageable != null && targetDamageable.IsAlive)
            targetDamageable.TakeDamage(attackDamage);
    }

    protected override void DropLoot()
    {
        if (orePickupPrefab == null) return;
        if (lootTable == null || lootTable.Count == 0) return;

        for (int i = 0; i < lootTable.Count; i++)
        {
            LootEntry entry = lootTable[i];
            if (entry.OreType == OreType.None) continue;
            if (entry.Amount <= 0) continue;
            if (Random.value >= entry.Probability) continue;

            GameObject go = Instantiate(orePickupPrefab, transform.position, Quaternion.identity);
            OrePickup pickup = go.GetComponent<OrePickup>();
            if (pickup != null)
            {
                // Передаем множитель магнита = 2f
                pickup.Setup(entry.OreType, entry.Amount, 2f);
            }
        }
    }
}