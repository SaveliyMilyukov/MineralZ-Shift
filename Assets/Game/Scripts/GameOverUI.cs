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

    [Header("Colors & Text (fallback if the translation key is missing)")]
    [SerializeField] private Color winColor = new Color(0.30f, 0.90f, 0.40f);
    [SerializeField] private Color loseColor = new Color(0.95f, 0.30f, 0.30f);
    [SerializeField] private string winTitle = "VICTORY";
    [SerializeField] private string loseTitle = "DEFEAT";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool _lastWin;
    private bool _shown;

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

    private void OnEnable()
    {
        LocalisationManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        LocalisationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged()
    {
        // Re-render the shown panel in the new language
        if (_shown) ShowPanel(_lastWin);
    }

    private void HandleWin() => ShowPanel(true);
    private void HandleLose() => ShowPanel(false);

    private void ShowPanel(bool isWin)
    {
        _lastWin = isWin;
        _shown = true;

        string title = isWin
            ? Loc.T("gameover_win_title", winTitle)
            : Loc.T("gameover_lose_title", loseTitle);
        Color color = isWin ? winColor : loseColor;

        if (panel != null) panel.SetActive(true);
        if (titleLabel != null) { titleLabel.text = title; titleLabel.color = color; }
        if (subtitleLabel != null)
        {
            subtitleLabel.text = isWin
                ? Loc.T("gameover_subtitle_win", "You survived the night.")
                : Loc.T("gameover_subtitle_lose", "The night was too dark.");
        }

        if (statsLabel != null && GameManager.Instance != null)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Loc.TF("gameover_stat_nights", GameManager.Instance.NightsSurvived));
            sb.AppendLine(Loc.TF("gameover_stat_kills", GameManager.Instance.EnemiesKilled));
            sb.AppendLine(Loc.TF("gameover_stat_blocks", GameManager.Instance.BlocksDug));

            sb.AppendLine();
            sb.AppendLine(Loc.T("gameover_stat_resources", "Resources Gathered:"));
            if (PlayerResources.Instance != null)
            {
                foreach (OreType type in System.Enum.GetValues(typeof(OreType)))
                {
                    if (type == OreType.None) continue;
                    int gathered = PlayerResources.Instance.GetTotalGathered(type);
                    if (gathered > 0)
                    {
                        string hex = GetColorHex(type);
                        sb.AppendLine($"  <color=#{hex}>{Loc.Ore(type)}: {gathered}</color>");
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
