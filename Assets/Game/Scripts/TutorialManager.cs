using System;
using System.Collections.Generic;
using UnityEngine;

/// Central hub of the tutorial.
/// Does not block gameplay: hints appear on top of the game and close
/// when the player performs the required action (or after a timer).
/// On steps 0-4 it freezes the day/night timer (GameTime.IsFrozen) while the world keeps running.
/// Step texts come from the localisation keys tutorial_step_0..tutorial_step_9.
/// A non-empty Text field in the inspector overrides the translation (useful for quick testing).
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [Serializable]
    public class StepLine
    {
        [TextArea(2, 4)]
        [Tooltip("Hint text override. If empty, the localized line (tutorial_step_N) is used.")]
        public string Text;
    }

    [Header("References")]
    [SerializeField] private TutorialUI _tutorialUI;

    [Header("Step line overrides (in order)")]
    [Tooltip("0 - greeting, 1 - movement, 2 - digging, 3 - resources, 4 - building, " +
             "5 - time flows, 6 - first night, 7 - dawn and mines, 8 - aura towers, 9 - finale. " +
             "Leave Text empty to use localized lines; a filled field overrides the translation.")]
    [SerializeField] private List<StepLine> _stepTexts = new List<StepLine>();

    [Header("Settings")]
    [Tooltip("How many seconds the player must move continuously to complete the movement step")]
    [SerializeField] private float _moveHoldSeconds = 1.5f;

    private const string PrefsKey = "ShiftDig_TutorialDone";

    /// Whether the tutorial has been completed (flag in PlayerPrefs).
    /// Used by the reset button and other systems.
    public static bool HasCompleted => PlayerPrefs.GetInt(PrefsKey, 0) == 1;

    // Index of the first step where the day/night timer starts running.
    // Everything below is the training zone with a frozen timer.
    private const int FirstTimedStepIndex = 5;

    // --- Player action counters ---
    private static int _dugCount;
    private static int _builtCount;
    private static int _mineBuiltCount;
    private static int _nightsStarted;
    private static int _nightsSurvived;

    // --- Counter snapshots taken when the current step is shown ---
    // A step only closes on actions performed AFTER it was shown
    private int _startDug;
    private int _startBuilt;
    private int _startMine;
    private int _startNightsStarted;
    private int _startNightsSurvived;

    // Built-in English fallbacks (used when the translation key is missing).
    // Order matches the step list 0-9.
    private static readonly string[] _defaultTexts =
    {
        "Your shift has started, miner. While it is light - dig and build.\nWhen it gets dark - hold the line.",
        "Move - WASD or arrow keys.",
        "Hold the left mouse button near rock - dig.\nOre is your wealth.",
        "Your yield piles up here, on the resource panel.",
        "Open the build panel and place a wall.\nDemolish refunds half the resources - don't be afraid to make mistakes.",
        "Time is flowing. Finish your defenses before dark.\n(Press N or the button below to skip the day.)",
        "Night! Enemies are close. Cannons fire on their own -\nyour job is not to let them reach the mines.",
        "Dawn! Mines generate income once per day.\nPlace a mine and pick a resource.",
        "There are special towers too - auras: the shield aura patches nearby shields,\nthe damage aura powers cannons, the slow aura hinders enemies.\nHover the cursor over the icon to learn more.",
        "Basics learned - the rest is up to you.\nEvery night is stronger. Good luck on your shift, miner!"
    };

    // Step completion conditions - logic, not text: lives in code, parallel to the line list
    private class TutorialStep
    {
        public Func<bool> CompleteCondition; // null - the step only completes on its timer
        public float AutoCompleteSeconds;    // 0 - no fallback timer
    }

    private List<TutorialStep> _steps;
    private int _currentIndex = -1;
    private bool _active;
    private bool _finished;
    private float _autoTimer;
    private float _moveTimer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        BuildSteps();

        if (_tutorialUI != null)
            _tutorialUI.SkipClicked += OnSkipClicked;

        // Tutorial already completed - silently disable, show nothing and do not freeze time
        if (PlayerPrefs.GetInt(PrefsKey, 0) == 1)
        {
            if (_tutorialUI != null) _tutorialUI.gameObject.SetActive(false);
            enabled = false;
            return;
        }

        // World event subscriptions
        if (GameTime.Instance != null)
        {
            GameTime.Instance.OnNightStarted += HandleNightStarted;
            GameTime.Instance.OnNightEnded += HandleNightEnded;
        }

        if (BuildingManager.Instance != null)
            BuildingManager.Instance.OnBuildingRegistered += HandleBuildingRegistered;

        LocalisationManager.OnLanguageChanged += HandleLanguageChanged;

        StartTutorial();
    }

    private void OnDestroy()
    {
        if (_tutorialUI != null) _tutorialUI.SkipClicked -= OnSkipClicked;

        if (GameTime.Instance != null)
        {
            GameTime.Instance.OnNightStarted -= HandleNightStarted;
            GameTime.Instance.OnNightEnded -= HandleNightEnded;
        }

        if (BuildingManager.Instance != null)
            BuildingManager.Instance.OnBuildingRegistered -= HandleBuildingRegistered;

        LocalisationManager.OnLanguageChanged -= HandleLanguageChanged;

        if (Instance == this) Instance = null;
    }

    // ================== PUBLIC HOOKS FOR OTHER SYSTEMS ==================

    /// The player dug a block (called from GameManager.AddDugBlock).
    public static void NotifyDug()
    {
        _dugCount++;
    }

    /// Night ended, the player survived until dawn.
    public static void NotifyNightEnded()
    {
        _nightsSurvived++;
    }

    /// The run ended (win or loss).
    /// The "completed" flag is only set if the player reached the time-unfreeze point -
    /// dying in the training zone restarts the tutorial, dying later does not.
    public static void NotifyRunEnded()
    {
        if (Instance == null) return;
        if (Instance._currentIndex >= FirstTimedStepIndex)
            Instance.MarkDone();
        else
            Instance.AbortSilently();
    }

    /// Reset the tutorial - from settings or for debugging.
    public static void ResetTutorial()
    {
        PlayerPrefs.DeleteKey(PrefsKey);
        PlayerPrefs.Save();
    }

    // ================== STEP LOGIC ==================

    private void HandleLanguageChanged()
    {
        // Re-render the current step in the new language
        if (!_active || _finished || _tutorialUI == null || _currentIndex < 0) return;
        _tutorialUI.Show(GetStepText(_currentIndex));
    }

    private void HandleNightStarted()
    {
        _nightsStarted++;
    }

    private void HandleNightEnded()
    {
        _nightsSurvived++;
    }

    private void HandleBuildingRegistered(Building building, Vector2Int pos)
    {
        if (building == null) return;
        _builtCount++;
        if (building is Mine) _mineBuiltCount++;
    }

    private void StartTutorial()
    {
        _active = true;
        if (GameTime.Instance != null) GameTime.Instance.IsFrozen = true;
        ShowStep(0);
    }

    private void BuildSteps()
    {
        _steps = new List<TutorialStep>
        {
            // 0 - phase rhythm
            new TutorialStep { AutoCompleteSeconds = 3f },
            // 1 - movement
            new TutorialStep { CompleteCondition = () => _moveTimer >= _moveHoldSeconds },
            // 2 - digging
            new TutorialStep { CompleteCondition = () => _dugCount > _startDug },
            // 3 - resources
            new TutorialStep { AutoCompleteSeconds = 8f },
            // 4 - building. Last step with frozen time
            new TutorialStep
            {
                CompleteCondition = () => _builtCount > _startBuilt,
                AutoCompleteSeconds = 12f
            },
            // 5 - time flows. Step holds until night begins
            new TutorialStep { CompleteCondition = () => _nightsStarted > _startNightsStarted },
            // 6 - first night
            new TutorialStep { CompleteCondition = () => _nightsSurvived > _startNightsSurvived },
            // 7 - dawn and mines
            new TutorialStep
            {
                CompleteCondition = () => _mineBuiltCount > _startMine,
                AutoCompleteSeconds = 12f
            },
            // 8 - aura towers, briefly
            new TutorialStep { AutoCompleteSeconds = 12f },
            // 9 - finale
            new TutorialStep { AutoCompleteSeconds = 6f }
        };
    }

    /// Step line: localized via the tutorial_step_N key (English fallback if missing),
/// or the inspector override if the Text field is not empty.
/// If the override contains a translation key (e.g. "tutorial_step_3"), it is
/// translated too - so pasting a key into the inspector works as expected.
private string GetStepText(int index)
{
    if (index < _stepTexts.Count && !string.IsNullOrWhiteSpace(_stepTexts[index].Text))
    {
        string t = _stepTexts[index].Text.Trim();
        // A key pasted into the override field: translate it instead of showing raw
        if (t.StartsWith("tutorial_step_") || Loc.HasKey(t))
            return Loc.T(t, t);
        // Otherwise it's a literal text override (quick testing)
        return t;
    }

    string fallback = index < _defaultTexts.Length ? _defaultTexts[index] : string.Empty;
    return Loc.T("tutorial_step_" + index, fallback);
}


    private void ShowStep(int index)
    {
        _currentIndex = index;
        _autoTimer = 0f;

        // Snapshot: the step only closes on actions performed after it was shown
        _startDug = _dugCount;
        _startBuilt = _builtCount;
        _startMine = _mineBuiltCount;
        _startNightsStarted = _nightsStarted;
        _startNightsSurvived = _nightsSurvived;

        // On the first "timed" step, release the clock
        if (index >= FirstTimedStepIndex && GameTime.Instance != null)
            GameTime.Instance.IsFrozen = false;

        if (_tutorialUI != null)
            _tutorialUI.Show(GetStepText(index));
    }

    private void Update()
    {
        if (!_active || _finished || _tutorialUI == null || _steps == null || _currentIndex < 0)
            return;

        // Accumulate continuous movement time for the movement step.
        // The world lives during the freeze, so deltaTime is honest here.
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        if (Mathf.Abs(horizontal) > 0.1f || Mathf.Abs(vertical) > 0.1f)
            _moveTimer += Time.deltaTime;
        else
            _moveTimer = 0f;

        TutorialStep step = _steps[_currentIndex];
        _autoTimer += Time.deltaTime;

        bool complete = false;
        if (step.CompleteCondition != null && step.CompleteCondition())
            complete = true;
        else if (step.AutoCompleteSeconds > 0f && _autoTimer >= step.AutoCompleteSeconds)
            complete = true;

        if (complete)
            Advance();
    }

    private void Advance()
    {
        if (_currentIndex >= _steps.Count - 1)
        {
            FinishTutorial();
            return;
        }
        ShowStep(_currentIndex + 1);
    }

    private void OnSkipClicked()
    {
        FinishTutorial();
    }

    private void FinishTutorial()
    {
        _finished = true;
        _active = false;
        MarkDone();

        if (GameTime.Instance != null) GameTime.Instance.IsFrozen = false;
        if (_tutorialUI != null) _tutorialUI.Hide();
        enabled = false;
    }

    private void MarkDone()
    {
        PlayerPrefs.SetInt(PrefsKey, 1);
        PlayerPrefs.Save();
    }

    /// Quiet stop: used when the run ends early in the training zone.
    /// Nothing is saved, the tutorial restarts with the next run.
    private void AbortSilently()
    {
        _finished = true;
        _active = false;
        if (GameTime.Instance != null) GameTime.Instance.IsFrozen = false;
        if (_tutorialUI != null) _tutorialUI.Hide();
        enabled = false;
    }
}
