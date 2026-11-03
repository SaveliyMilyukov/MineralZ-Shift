using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameOverUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject panel;

    [Header("Labels")]
    [SerializeField] private Text titleLabel;
    [SerializeField] private Text subtitleLabel;
    [SerializeField] private Text hintLabel;

    [Header("Colors")]
    [SerializeField] private Color winColor = new Color(0.30f, 0.90f, 0.40f);
    [SerializeField] private Color loseColor = new Color(0.95f, 0.30f, 0.30f);

    [Header("Text")]
    [SerializeField] private string winTitle = "VICTORY";
    [SerializeField] private string loseTitle = "DEFEAT";
    [SerializeField] private string winSubtitle = "You survived the night.";
    [SerializeField] private string loseSubtitle = "The night was too dark.";
    [SerializeField] private string restartHint = "Press R to restart";

    [Header("Restart")]
    [SerializeField] private KeyCode restartKey = KeyCode.R;

    void Start()
    {
        if (panel != null) panel.SetActive(false);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameWon += HandleWin;
            GameManager.Instance.OnGameLost += HandleLose;
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameWon -= HandleWin;
            GameManager.Instance.OnGameLost -= HandleLose;
        }
    }

    void Update()
    {
        if (panel == null) return;
        if (!panel.activeSelf) return;

        if (Input.GetKeyDown(restartKey))
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    private void HandleWin()
    {
        ShowPanel(winTitle, winColor, winSubtitle);
    }

    private void HandleLose()
    {
        ShowPanel(loseTitle, loseColor, loseSubtitle);
    }

    private void ShowPanel(string title, Color color, string subtitle)
    {
        if (panel != null) panel.SetActive(true);

        if (titleLabel != null)
        {
            titleLabel.text = title;
            titleLabel.color = color;
        }
        if (subtitleLabel != null) subtitleLabel.text = subtitle;
        if (hintLabel != null) hintLabel.text = restartHint;
    }
}