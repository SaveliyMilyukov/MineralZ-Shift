using System;
using UnityEngine;

public class GameTime : MonoBehaviour
{
    public static GameTime Instance { get; private set; }

    [Header("Durations (seconds)")]
    [Tooltip("First day is longer because it doubles as the tutorial phase.")]
    [SerializeField] private float firstDayDuration = 60f;
    [SerializeField] private float dayDuration = 30f;
    [SerializeField] private float nightDuration = 45f;

    [Header("Start")]
    [SerializeField] private GamePhase startPhase = GamePhase.Day;
    [SerializeField] private float startDelay = 0.5f;
    [SerializeField] private bool autoStart = true;

    [Header("Debug")]
    [SerializeField] private bool logPhaseChanges = true;

    [Header("Tutorial")]
    [Tooltip("Freezes the day/night timer (used by the tutorial). The world keeps running, but phases do not advance.")]
    public bool IsFrozen = false;

    public GamePhase CurrentPhase { get; private set; }
    public float PhaseDuration { get; private set; }
    public float TimeRemaining { get; private set; }
    public int DayNumber { get; private set; }
    public int NightNumber { get; private set; }
    public bool IsRunning { get; private set; }
    public bool HasStarted { get; private set; }

    public float NormalizedTime
    {
        get
        {
            if (PhaseDuration <= 0f) return 0f;
            return 1f - Mathf.Clamp01(TimeRemaining / PhaseDuration);
        }
    }

    // The day can only be skipped while the day phase is actually running and not frozen
    public bool CanSkipDay => HasStarted && IsRunning && !IsFrozen && CurrentPhase == GamePhase.Day;

    public event Action<GamePhase> OnPhaseChanged;
    public event Action OnDayStarted;
    public event Action OnNightStarted;
    public event Action OnDayEnded;
    public event Action OnNightEnded;

    private float _startDelayTimer;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        CurrentPhase = startPhase;
        DayNumber = startPhase == GamePhase.Day ? 1 : 0;
        NightNumber = startPhase == GamePhase.Night ? 1 : 0;

        PhaseDuration = GetDurationForPhase(CurrentPhase, DayNumber);
        TimeRemaining = PhaseDuration;
        _startDelayTimer = startDelay;
        IsRunning = false;
        HasStarted = false;
    }

    void Update()
    {
        // While the tutorial holds the freeze, the day/night timer stands still.
        // The world (movement, digging, building) keeps running.
        if (IsFrozen) return;

        if (!HasStarted)
        {
            _startDelayTimer -= Time.deltaTime;
            if (_startDelayTimer <= 0f && autoStart)
                StartRunning();
            return;
        }

        if (!IsRunning) return;

        TimeRemaining -= Time.deltaTime;
        if (TimeRemaining <= 0f)
            AdvancePhase();
    }

    public void StartRunning()
    {
        if (HasStarted) return;
        HasStarted = true;
        IsRunning = true;

        if (logPhaseChanges)
            Debug.Log($"[GameTime] Started. Phase = {CurrentPhase}, Day = {DayNumber}, Night = {NightNumber}");

        FirePhaseStartEvent(CurrentPhase);
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    public void Pause() => IsRunning = false;
    public void Resume() { if (HasStarted) IsRunning = true; }

    /// Immediately ends the current day and switches to night.
    /// Returns true if the transition happened.
    public bool SkipDay()
    {
        if (!CanSkipDay) return false;

        if (logPhaseChanges)
            Debug.Log($"[GameTime] Day skipped by player. Remaining was {TimeRemaining:F1}s.");

        AdvancePhase();
        return true;
    }

    private void AdvancePhase()
    {
        FirePhaseEndEvent(CurrentPhase);

        if (CurrentPhase == GamePhase.Day)
        {
            CurrentPhase = GamePhase.Night;
            NightNumber++;
            PhaseDuration = GetDurationForPhase(CurrentPhase, DayNumber);
        }
        else
        {
            CurrentPhase = GamePhase.Day;
            DayNumber++;
            PhaseDuration = GetDurationForPhase(CurrentPhase, DayNumber);
        }

        TimeRemaining = PhaseDuration;

        if (logPhaseChanges)
            Debug.Log($"[GameTime] -> {CurrentPhase}, Day = {DayNumber}, Night = {NightNumber}");

        OnPhaseChanged?.Invoke(CurrentPhase);
        FirePhaseStartEvent(CurrentPhase);
    }

    private float GetDurationForPhase(GamePhase phase, int dayNum)
    {
        if (phase == GamePhase.Day)
        {
            // First day gets a custom (longer) duration
            if (dayNum == 1) return firstDayDuration;
            return dayDuration;
        }
        return nightDuration;
    }

    private void FirePhaseStartEvent(GamePhase phase)
    {
        if (phase == GamePhase.Day) OnDayStarted?.Invoke();
        else OnNightStarted?.Invoke();
    }

    private void FirePhaseEndEvent(GamePhase phase)
    {
        if (phase == GamePhase.Day) OnDayEnded?.Invoke();
        else OnNightEnded?.Invoke();
    }
}
