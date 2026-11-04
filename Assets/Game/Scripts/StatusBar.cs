using UnityEngine;

public class StatusBar : MonoBehaviour
{
    [Header("Fill Transforms")]
    [Tooltip("Трансформ зеленой полоски здоровья")]
    [SerializeField] private Transform hpFill;
    
    [Tooltip("Трансформ голубой полоски щита")]
    [SerializeField] private Transform shieldFill;
    
    [Tooltip("Трансформ желтой полоски энергии")]
    [SerializeField] private Transform energyFill;

    [Header("Groups (Optional)")]
    [Tooltip("Объект, содержащий фон и полоску щита (чтобы скрывать их вместе)")]
    [SerializeField] private GameObject shieldGroup;
    
    [Tooltip("Объект, содержащий фон и полоску энергии")]
    [SerializeField] private GameObject energyGroup;

    public void SetValues(int hp, int maxHp, int shield, int maxShield, float energy, float maxEnergy)
    {
        // HP
        if (hpFill != null)
        {
            float pct = maxHp > 0 ? (float)hp / maxHp : 0f;
            hpFill.localScale = new Vector3(pct, 1f, 1f);
        }

        // Щит
        if (maxShield > 0)
        {
            if (shieldGroup != null) shieldGroup.SetActive(true);
            if (shieldFill != null)
            {
                float pct = Mathf.Clamp01((float)shield / maxShield);
                shieldFill.localScale = new Vector3(pct, 1f, 1f);
            }
        }
        else
        {
            if (shieldGroup != null) shieldGroup.SetActive(false);
        }

        // Энергия
        if (maxEnergy > 0)
        {
            if (energyGroup != null) energyGroup.SetActive(true);
            if (energyFill != null)
            {
                float pct = Mathf.Clamp01(energy / maxEnergy);
                energyFill.localScale = new Vector3(pct, 1f, 1f);
            }
        }
        else
        {
            if (energyGroup != null) energyGroup.SetActive(false);
        }
    }
}