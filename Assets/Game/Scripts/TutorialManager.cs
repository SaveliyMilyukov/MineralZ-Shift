using System;
using System.Collections.Generic;
using UnityEngine;

/// Central hub of the tutorial.
/// Does not block gameplay: hints appear on top of the game and close
/// when the player performs the required action (or after a timer).
/// On steps 0-4 it freezes the day/night timer (GameTime.IsFrozen) while the world keeps running.
/// Step lines are configured in the inspector (StepLine list, in order 0-9).
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [Serializable]
    public class StepLine
    {
        [TextArea(2, 4)]
        [Tooltip("Hint text. If empty, the built-in default line is used.")]
        public string Text;
    }

    [Header("References")]
    [SerializeField] private TutorialUI _tutorialUI;

    [Header("Step lines (in order)")]
    [Tooltip("0 - greeting, 1 - movement, 2 - digging, 3 - resources, 4 - building, " +
             "5 - time flows, 6 - first night, 7 - dawn and mines, 8 - aura towers, 9 - finale. " +
             "If the list is shorter than 10 entries or a text is empty, the built-in default is used.")]
    [SerializeField] private List<StepLine> _stepTexts = new List<StepLine>
    {
        new StepLine { Text = "Смена началась, шахтёр. Пока светло — копай и строй.\nКогда стемнеет — держись." },
        new StepLine { Text = "Двигайся — WASD или стрелки." },
        new StepLine { Text = "Зажми левую кнопку мыши у породы — копай.\nРуды — твоё богатство." },
        new StepLine { Text = "Добыча копится вот здесь, на панели ресурсов." },
        new StepLine { Text = "Открой панель строительства и поставь стену.\nСнос вернёт половину ресурсов — не бойся ошибаться." },
        new StepLine { Text = "Время пошло. Успей достроить оборону —\nскоро стемнеет. (Клавиша N или кнопка внизу — пропустить день.)" },
        new StepLine { Text = "Ночь! Враги уже близко. Пушки стреляют сами —\nтвоя задача не дать им пройти к шахтам." },
        new StepLine { Text = "Рассвет! Шахты приносят доход раз в сутки.\nПоставь шахту и выбери ресурс." },
        new StepLine { Text = "Есть и особые башни — ауры: щитовая латает щиты соседей,\nбоевая усиливает пушки, замедляющая тормозит врагов.\nНаведи курсор на иконку — расскажет подробнее." },
        new StepLine { Text = "Основы освоены — дальше сам.\nКаждая ночь сильнее. Удачной смены, шахтёр!" }
    };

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

    // Built-in default lines (order matches _stepTexts).
    // Used when the inspector list is shorter or a text field is empty.
    private static readonly string[] _defaultTexts =
    {
        "Смена началась, шахтёр. Пока светло — копай и строй.\nКогда стемнеет — держись.",
        "Двигайся — WASD или стрелки.",
        "Зажми левую кнопку мыши у породы — копай.\nРуды — твоё богатство.",
        "Добыча копится вот здесь, на панели ресурсов.",
        "Открой панель строительства и поставь стену.\nСнос вернёт половину ресурсов — не бойся ошибаться.",
        "Время пошло. Успей достроить оборону —\nскоро стемнеет. (Клавиша N или кнопка внизу — пропустить день.)",
        "Ночь! Враги уже близко. Пушки стреляют сами —\nтвоя задача не дать им пройти к шахтам.",
        "Рассвет! Шахты приносят доход раз в сутки.\nПоставь шахту и выбери ресурс.",
        "Есть и особые башни — ауры: щитовая латает щиты соседей,\nбоевая усиливает пушки, замедляющая тормозит врагов.\nНаведи курсор на иконку — расскажет подробнее.",
        "Основы освоены — дальше сам.\nКаждая ночь сильнее. Удачной смены, шахтёр!"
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

    /// Step line: from the inspector, or the built-in default if missing.
    private string GetStepText(int index)
    {
        if (index < _defaultTexts.Length)
        {
            if (index < _stepTexts.Count && !string.IsNullOrWhiteSpace(_stepTexts[index].Text))
                return _stepTexts[index].Text;
            return _defaultTexts[index];
        }
        return string.Empty;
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
            AdvanceStep();
    }

    private void AdvanceStep()
    {
        int next = _currentIndex + 1;
        if (next >= _steps.Count)
        {
            FinishTutorial();
            return;
        }
        ShowStep(next);
    }

    private void OnSkipClicked()
    {
        FinishTutorial();
    }

    private void FinishTutorial()
    {
        if (_finished) return;
        _finished = true;
        _active = false;

        if (GameTime.Instance != null) GameTime.Instance.IsFrozen = false; // safety: never leave the clock frozen
        MarkDone();
    }

    private void MarkDone()
    {
        PlayerPrefs.SetInt(PrefsKey, 1);
        PlayerPrefs.Save();

        if (_tutorialUI != null) _tutorialUI.Hide();
        enabled = false;
    }

    /// Close the tutorial without setting the "completed" flag (early run end).
    private void AbortSilently()
    {
        _finished = true;
        _active = false;
        if (GameTime.Instance != null) GameTime.Instance.IsFrozen = false;
        if (_tutorialUI != null) _tutorialUI.Hide();
        enabled = false;
    }
}
