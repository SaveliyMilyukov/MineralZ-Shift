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

    [Header("Rules")]
    [SerializeField] private bool clearEnemiesAtDawn = true;

    public GameState State { get; private set; }
    public int NightsSurvived { get; private set; }
    public int EnemiesKilled { get; private set; }
    public int BlocksDug { get; private set; } // Blocks dug statistic

    public int NightsToSurvive => nightsToSurvive;

    public event Action<GameState> OnStateChanged;
    public event Action OnGameWon;
    public event Action OnGameLost;

    private PlayerController _playerController;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (player == null) player = FindFirstObjectByType<PlayerCharacter>();
        if (enemyGenerator == null) enemyGenerator = FindFirstObjectByType<EnemyGenerator>();

        if (player != null) _playerController = player.GetComponent<PlayerController>();

        if (GameTime.Instance != null)
        {
            GameTime.Instance.OnNightStarted += HandleNightStarted;
            GameTime.Instance.OnNightEnded += HandleNightEnded;
        }

        NightsSurvived = 0;
        EnemiesKilled = 0;
        BlocksDug = 0;
        SetState(GameState.Playing);
    }

    void OnDestroy()
    {
        if (GameTime.Instance != null)
        {
            GameTime.Instance.OnNightStarted -= HandleNightStarted;
            GameTime.Instance.OnNightEnded -= HandleNightEnded;
        }
    }

    void Update()
    {
        if (State != GameState.Playing) return;
        if (player != null && !player.IsAlive) Lose();
    }

    public void AddDugBlock()
    {
        BlocksDug++;
        TutorialManager.NotifyDug();
    }

    private void HandleNightStarted()
    {
        if (State != GameState.Playing) return;
        if (enemyGenerator != null)
        {
            enemyGenerator.SpawnWave(GameTime.Instance.NightNumber);

            foreach (var e in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
                e.OnDeath += OnEnemyDied;
        }
    }

    private void OnEnemyDied(Enemy enemy)
    {
        enemy.OnDeath -= OnEnemyDied;
        EnemiesKilled++;
    }

    private void HandleNightEnded()
    {
        if (State != GameState.Playing) return;
        NightsSurvived++;

        foreach (var e in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            e.OnDeath -= OnEnemyDied;

        if (clearEnemiesAtDawn && enemyGenerator != null) enemyGenerator.ClearAll();
        TutorialManager.NotifyNightEnded();
        if (NightsSurvived >= nightsToSurvive) Win();
    }

    private void Win()
    {
        SetState(GameState.Won);
        TutorialManager.NotifyRunEnded();
        if (GameTime.Instance != null) GameTime.Instance.Pause();
        if (_playerController != null) _playerController.enabled = false;
        OnGameWon?.Invoke();
    }

    private void Lose()
    {
        SetState(GameState.Lost);
        TutorialManager.NotifyRunEnded();
        if (GameTime.Instance != null) GameTime.Instance.Pause();
        if (_playerController != null) _playerController.enabled = false;
        OnGameLost?.Invoke();
    }

    private void SetState(GameState newState)
    {
        if (State == newState) return;
        State = newState;
        OnStateChanged?.Invoke(newState);
    }
}
