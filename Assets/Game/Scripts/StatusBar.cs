using UnityEngine;

public class StatusBar : MonoBehaviour
{
    [Header("Fill Transforms")]
    [SerializeField] private Transform hpFill;
    [SerializeField] private Transform shieldFill;
    [SerializeField] private Transform energyFill;

    [Header("Groups")]
    [SerializeField] private GameObject shieldGroup;
    [SerializeField] private GameObject energyGroup;

    public void SetValues(int hp, int maxHp, int shield, int maxShield, float energy, float maxEnergy)
    {
        if (hpFill != null) hpFill.localScale = new Vector3((float)hp / maxHp, 1f, 1f);

        if (maxShield > 0)
        {
            if (shieldGroup != null) shieldGroup.SetActive(true);
            if (shieldFill != null) shieldFill.localScale = new Vector3((float)shield / maxShield, 1f, 1f);
        }
        else if (shieldGroup != null) shieldGroup.SetActive(false);

        if (maxEnergy > 0)
        {
            if (energyGroup != null) energyGroup.SetActive(true);
            if (energyFill != null) energyFill.localScale = new Vector3(energy / maxEnergy, 1f, 1f);
        }
        else if (energyGroup != null) energyGroup.SetActive(false);
    }
}