using UnityEngine;
using UnityEngine.UI;

public class MineLimitUI : MonoBehaviour
{
    [SerializeField] private Text targetText;

    void Update()
    {
        if (targetText == null) return;
        if (PlayerBuilder.Instance == null) return;

        int current = PlayerBuilder.Instance.GetCurrentMineCount();
        int max = PlayerBuilder.Instance.MaxMines;
        targetText.text = $"Mines: {current}/{max}";
    }
}