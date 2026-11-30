using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Text;

public class GameOverUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject panel;

    [Header("Labels")]
    [SerializeField] private Text titleLabel;
    [SerializeField] private Text statsLabel;
    [SerializeField] private Text subtitleLabel;

    [Header("Buttons")]
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Colors & Text")]
    [SerializeField] private Color winColor = new Color(0.30f, 0.90f, 0.40f);
    [SerializeField] private Color loseColor = new Color(0.95f, 0.30f, 0.30f);
    [SerializeField] private string winTitle = "VICTORY";
    [SerializeField] private string loseTitle = "DEFEAT";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    void Start()
    {
        if (panel != null) panel.SetActive(false);

        if (restartButton != null) restartButton.onClick.AddListener(RestartGame);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GoToMainMenu);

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

    private void HandleWin() => ShowPanel(winTitle, winColor, true);
    private void HandleLose() => ShowPanel(loseTitle, loseColor, false);

    private void ShowPanel(string title, Color color, bool isWin)
    {
        if (panel != null) panel.SetActive(true);
        if (titleLabel != null) { titleLabel.text = title; titleLabel.color = color; }
        if (subtitleLabel != null) subtitleLabel.text = isWin ? "You survived the night." : "The night was too dark.";

        if (statsLabel != null && GameManager.Instance != null)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Nights Survived: {GameManager.Instance.NightsSurvived}");
            sb.AppendLine($"Enemies Killed: {GameManager.Instance.EnemiesKilled}");
            sb.AppendLine($"Blocks Dug: {GameManager.Instance.BlocksDug}");
            
            sb.AppendLine("\nResources Gathered:");
            if (PlayerResources.Instance != null)
            {
                foreach (OreType type in System.Enum.GetValues(typeof(OreType)))
                {
                    if (type == OreType.None) continue;
                    int gathered = PlayerResources.Instance.GetTotalGathered(type);
                    if (gathered > 0)
                    {
                        string hex = GetColorHex(type);
                        sb.AppendLine($"  <color=#{hex}>{type}: {gathered}</color>");
                    }
                }
            }
            statsLabel.text = sb.ToString();
        }
    }

    private string GetColorHex(OreType type)
    {
        switch (type)
        {
            case OreType.Lapis: return "3366FF";
            case OreType.Amethyst: return "E666E6";
            case OreType.Malachite: return "33FF4C";
            case OreType.Ruby: return "FF3333";
            case OreType.Sulfur: return "FFE533";
            case OreType.Calcite: return "FF9933";
            default: return "FFFFFF";
        }
    }

    private void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}