using UnityEngine;
using UnityEngine.UI;

public class MineLimitUI : MonoBehaviour
{
    [SerializeField] private Text targetText;

    [Header("Label (fallback if the translation key is missing)")]
    [SerializeField] private string _labelString = "Mines: {0}/{1}";

    void Update()
    {
        if (targetText == null) return;
        if (PlayerBuilder.Instance == null) return;

        int current = PlayerBuilder.Instance.GetCurrentMineCount();
        int max = PlayerBuilder.Instance.MaxMines;
        targetText.text = Loc.TF("ui_mines_count", current, max).Replace("{0}", current.ToString()).Replace("{1}", max.ToString());
    }
}
