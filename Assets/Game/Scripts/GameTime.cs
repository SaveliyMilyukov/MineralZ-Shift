using System;
using UnityEngine;

public class GameTime : MonoBehaviour
{
    public static GameTime Instance { get; private set; }

    [Header("Durations (seconds)")]
    [SerializeField] private float dayDuration = 30f;
    [SerializeField] private float nightDuration = 45f;

    [Header("Start")]
    [SerializeField] private GamePhase startPhase = GamePhase.Day;
    [SerializeField] private float startDelay = 0.5f;
    [SerializeField] private bool autoStart = true;

    [Header("Debug")]
    [SerializeField] private bool logPhaseChanges = true;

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

    public event Action<GamePhase> OnPhaseChanged;
    public event Action OnDayStarted;
    public event Action OnNightStarted;
    public event Action OnDayEnded;
    public event Action OnNightEnded;

    private float _startDelayTimer;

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
        CurrentPhase = startPhase;
        DayNumber = startPhase == GamePhase.Day ? 1 : 0;
        NightNumber = startPhase == GamePhase.Night ? 1 : 0;
        PhaseDuration = GetDurationForPhase(CurrentPhase);
        TimeRemaining = PhaseDuration;
        _startDelayTimer = startDelay;
        IsRunning = false;
        HasStarted = false;
    }

    void Update()
    {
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

    public void Pause()
    {
        IsRunning = false;
    }

    public void Resume()
    {
        if (!HasStarted) return;
        IsRunning = true;
    }

    public void ForcePhase(GamePhase phase, float? customDuration = null)
    {
        FirePhaseEndEvent(CurrentPhase);

        CurrentPhase = phase;
        PhaseDuration = customDuration ?? GetDurationForPhase(phase);
        TimeRemaining = PhaseDuration;

        if (phase == GamePhase.Night) NightNumber++;
        else DayNumber++;

        if (!HasStarted)
        {
            HasStarted = true;
            IsRunning = true;
        }

        if (logPhaseChanges)
            Debug.Log($"[GameTime] ForcePhase → {CurrentPhase}, Day = {DayNumber}, Night = {NightNumber}");

        OnPhaseChanged?.Invoke(CurrentPhase);
        FirePhaseStartEvent(CurrentPhase);
    }

    private void AdvancePhase()
    {
        FirePhaseEndEvent(CurrentPhase);

        if (CurrentPhase == GamePhase.Day)
        {
            CurrentPhase = GamePhase.Night;
            NightNumber++;
            PhaseDuration = nightDuration;
        }
        else
        {
            CurrentPhase = GamePhase.Day;
            DayNumber++;
            PhaseDuration = dayDuration;
        }

        TimeRemaining = PhaseDuration;

        if (logPhaseChanges)
            Debug.Log($"[GameTime] → {CurrentPhase}, Day = {DayNumber}, Night = {NightNumber}");

        OnPhaseChanged?.Invoke(CurrentPhase);
        FirePhaseStartEvent(CurrentPhase);
    }

    private float GetDurationForPhase(GamePhase phase)
    {
        return phase == GamePhase.Day ? dayDuration : nightDuration;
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