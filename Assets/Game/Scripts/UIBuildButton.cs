using UnityEngine;

public class UIBuildButton : MonoBehaviour
{
    [Tooltip("Индекс здания в списке PlayerBuilder")]
    [SerializeField] private int buildingIndex;

    public void OnClick()
    {
        if (PlayerBuilder.Instance != null)
        {
            PlayerBuilder.Instance.SelectBuildingByIndex(buildingIndex);
        }
    }
}