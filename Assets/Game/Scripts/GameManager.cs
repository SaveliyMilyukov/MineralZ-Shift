using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private PlayerCharacter player;
    [SerializeField] private EnemyGenerator enemyGenerator;

    [Header("Win Condition")]
    [SerializeField] private int nightsToSurvive = 5;

    [Header("Wave Scaling")]
    [SerializeField] private int startingWaveSize = 1;
    [SerializeField] private int waveGrowthPerNight = 1;
    [SerializeField] private int maxWaveSize = 8;

    [Header("Rules")]
    [SerializeField] private bool clearEnemiesAtDawn = true;

    [Header("Debug")]
    [SerializeField] private bool logGameEvents = true;
    [SerializeField] private bool enableKillAllKey = false;
    [SerializeField] private KeyCode killAllKey = KeyCode.K;

    public GameState State { get; private set; }
    public int NightsSurvived { get; private set; }
    public int NightsToSurvive => nightsToSurvive;

    public event Action<GameState> OnStateChanged;
    public event Action OnGameWon;
    public event Action OnGameLost;

    private PlayerController _playerController;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerCharacter>();

        if (enemyGenerator == null)
            enemyGenerator = FindFirstObjectByType<EnemyGenerator>();

        if (player != null)
            _playerController = player.GetComponent<PlayerController>();

        if (enemyGenerator != null)
            enemyGenerator.AutoSpawn = false;

        if (GameTime.Instance != null)
        {
            GameTime.Instance.OnNightStarted += HandleNightStarted;
            GameTime.Instance.OnNightEnded += HandleNightEnded;
            GameTime.Instance.OnDayStarted += HandleDayStarted;
        }
        else
        {
            Debug.LogWarning("[GameManager] GameTime.Instance is null. Waves will not spawn.");
        }

        NightsSurvived = 0;
        SetState(GameState.Playing);

        if (logGameEvents)
            Debug.Log($"[GameManager] Started. Win after {nightsToSurvive} nights.");
    }

    void OnDestroy()
    {
        if (GameTime.Instance != null)
        {
            GameTime.Instance.OnNightStarted -= HandleNightStarted;
            GameTime.Instance.OnNightEnded -= HandleNightEnded;
            GameTime.Instance.OnDayStarted -= HandleDayStarted;
        }
    }

    void Update()
    {
        if (State != GameState.Playing) return;

        if (enableKillAllKey && Input.GetKeyDown(killAllKey))
        {
            Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
            foreach (var e in enemies) e.TakeDamage(9999);
            if (logGameEvents)
                Debug.Log($"[GameManager] DEBUG: killed {enemies.Length} enemies.");
        }

        if (player != null && !player.IsAlive)
            Lose();
    }

    private void HandleDayStarted()
    {
        if (logGameEvents)
            Debug.Log($"[GameManager] Day {GameTime.Instance.DayNumber} started. Nights survived: {NightsSurvived}/{nightsToSurvive}");
    }

    private void HandleNightStarted()
    {
        if (State != GameState.Playing) return;

        int nightNumber = GameTime.Instance.NightNumber;
        int waveSize = Mathf.Min(
            startingWaveSize + (nightNumber - 1) * waveGrowthPerNight,
            maxWaveSize
        );

        if (logGameEvents)
            Debug.Log($"[GameManager] Night {nightNumber} started. Spawning {waveSize} enemies.");

        if (enemyGenerator != null)
            enemyGenerator.SpawnWave(waveSize);
    }

    private void HandleNightEnded()
    {
        if (State != GameState.Playing) return;

        NightsSurvived++;

        if (logGameEvents)
            Debug.Log($"[GameManager] Night ended. Survived: {NightsSurvived}/{nightsToSurvive}");

        if (clearEnemiesAtDawn && enemyGenerator != null)
            enemyGenerator.ClearAll();

        if (NightsSurvived >= nightsToSurvive)
            Win();
    }

    private void Win()
    {
        SetState(GameState.Won);
        if (GameTime.Instance != null) GameTime.Instance.Pause();
        if (_playerController != null) _playerController.enabled = false;

        if (logGameEvents)
            Debug.Log("[GameManager] VICTORY");

        OnGameWon?.Invoke();
    }

    private void Lose()
    {
        SetState(GameState.Lost);
        if (GameTime.Instance != null) GameTime.Instance.Pause();
        if (_playerController != null) _playerController.enabled = false;

        if (logGameEvents)
            Debug.Log("[GameManager] DEFEAT");

        OnGameLost?.Invoke();
    }

    private void SetState(GameState newState)
    {
        if (State == newState) return;
        State = newState;
        OnStateChanged?.Invoke(newState);
    }
}