using UnityEngine;
using UnityEngine.UI;

public class HUDController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerCharacter player;

    [Header("Phase UI")]
    [SerializeField] private Text phaseLabel;
    [SerializeField] private Text timerLabel;
    [SerializeField] private Image phaseBackground;
    [SerializeField] private Color dayBackgroundColor = new Color(0.95f, 0.75f, 0.20f, 0.85f);
    [SerializeField] private Color nightBackgroundColor = new Color(0.15f, 0.18f, 0.40f, 0.85f);

    [Header("HP UI")]
    [SerializeField] private Image hpFill;
    [SerializeField] private Text hpLabel;
    [SerializeField] private Color hpFullColor = new Color(0.25f, 0.90f, 0.30f);
    [SerializeField] private Color hpLowColor = new Color(0.95f, 0.20f, 0.20f);

    [Header("Nights UI")]
    [SerializeField] private Text nightsLabel;

    private int _cachedHp = -1;
    private GamePhase _lastPhase = GamePhase.Day;
    private bool _phaseInitialized = false;

    void Start()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerCharacter>();

        if (hpFill != null && hpFill.type != Image.Type.Filled)
        {
            hpFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        }

        if (GameTime.Instance != null)
        {
            GameTime.Instance.OnPhaseChanged += HandlePhaseChanged;
            if (GameTime.Instance.HasStarted)
                HandlePhaseChanged(GameTime.Instance.CurrentPhase);
        }

        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += HandleGameStateChanged;

        LocalisationManager.OnLanguageChanged += HandleLanguageChanged;

        UpdateHPUI(true);
        UpdateNightsLabel();
    }

    void OnDestroy()
    {
        if (GameTime.Instance != null)
            GameTime.Instance.OnPhaseChanged -= HandlePhaseChanged;
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= HandleGameStateChanged;
        LocalisationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    void Update()
    {
        UpdateTimer();
        UpdateHPUI(false);
        UpdateNightsLabel();
    }

    private void HandleLanguageChanged()
    {
        // Phase label updates only on the phase event - redraw it for the new language
        if (_phaseInitialized)
            RefreshPhaseLabel();
        // nightsLabel is refreshed every frame in Update() - nothing to do here
    }

    private void UpdateTimer()
    {
        if (timerLabel == null) return;
        if (GameTime.Instance == null) return;

        float t = Mathf.Max(0f, GameTime.Instance.TimeRemaining);
        int minutes = Mathf.FloorToInt(t / 60f);
        int seconds = Mathf.FloorToInt(t % 60f);
        timerLabel.text = $"{minutes:00}:{seconds:00}";
    }

    private void UpdateHPUI(bool force)
    {
        if (player == null) return;
        if (!force && player.CurrentHealth == _cachedHp) return;
        _cachedHp = player.CurrentHealth;

        float ratio = player.MaxHealth > 0
            ? Mathf.Clamp01((float)player.CurrentHealth / player.MaxHealth)
            : 0f;

        if (hpFill != null)
        {
            if (hpFill.type == Image.Type.Filled)
                hpFill.fillAmount = ratio;
            else
                hpFill.rectTransform.localScale = new Vector3(ratio, 1f, 1f);

            hpFill.color = Color.Lerp(hpLowColor, hpFullColor, ratio);
        }

        if (hpLabel != null)
            hpLabel.text = $"{player.CurrentHealth}/{player.MaxHealth}";
    }

    private void UpdateNightsLabel()
    {
        if (nightsLabel == null) return;
        if (GameManager.Instance == null) return;

        nightsLabel.text = Loc.TF("hud_nights", GameManager.Instance.NightsSurvived, GameManager.Instance.NightsToSurvive);
    }

    private void RefreshPhaseLabel()
    {
        if (phaseLabel == null || GameTime.Instance == null) return;

        if (_lastPhase == GamePhase.Day)
            phaseLabel.text = Loc.TF("hud_day", GameTime.Instance.DayNumber);
        else
            phaseLabel.text = Loc.TF("hud_night", GameTime.Instance.NightNumber);
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        _lastPhase = phase;
        _phaseInitialized = true;
        RefreshPhaseLabel();

        if (phaseBackground != null)
        {
            phaseBackground.color = phase == GamePhase.Day ? dayBackgroundColor : nightBackgroundColor;
        }
    }

    private void HandleGameStateChanged(GameState state)
    {
        // Reserved for the future: timer color changes, hiding elements, etc.
    }
}
