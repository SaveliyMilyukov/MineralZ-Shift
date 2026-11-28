using UnityEngine;

public class Storage : Building
{
    [Header("Storage Settings")]
    [Tooltip("Оставь None, чтобы склад увеличивал лимит ВСЕХ ресурсов.")]
    [SerializeField] private OreType targetOre = OreType.None;
    
    [Tooltip("На сколько этот склад увеличивает лимит ресурсов.")]
    [SerializeField] private int capacityBonus = 100; // ТОТ САМЫЙ ПАРАМЕТР

    public override void OnPlaced()
    {
        base.OnPlaced();
        if (PlayerResources.Instance == null) return;

        if (targetOre == OreType.None)
        {
            foreach (OreType t in System.Enum.GetValues(typeof(OreType)))
                if (t != OreType.None) PlayerResources.Instance.AddCapacity(t, capacityBonus);
        }
        else PlayerResources.Instance.AddCapacity(targetOre, capacityBonus);
    }

    public override void Demolish()
    {
        if (PlayerResources.Instance != null)
        {
            if (targetOre == OreType.None)
            {
                foreach (OreType t in System.Enum.GetValues(typeof(OreType)))
                    if (t != OreType.None) PlayerResources.Instance.AddCapacity(t, -capacityBonus);
            }
            else PlayerResources.Instance.AddCapacity(targetOre, -capacityBonus);
        }
        base.Demolish();
    }
}