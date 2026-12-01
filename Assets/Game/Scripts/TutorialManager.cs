using System;
using System.Collections.Generic;
using UnityEngine;

/// Центральный узел туториала.
/// Не блокирует игру: подсказки показываются поверх геймплея и закрываются,
/// когда игрок выполнил требуемое действие (или по таймеру).
/// На шагах 0–4 замораживает таймер суток (GameTime.IsFrozen), мир при этом живёт.
/// Реплики шагов настраиваются в инспекторе (список StepLine, по порядку 0–9).
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [Serializable]
    public class StepLine
    {
        [TextArea(2, 4)]
        [Tooltip("Текст подсказки. Пустое поле — используется встроенная реплика по умолчанию.")]
        public string Text;
    }

    [Header("Ссылки")]
    [SerializeField] private TutorialUI _tutorialUI;

    [Header("Реплики шагов (по порядку)")]
    [Tooltip("0 — приветствие, 1 — движение, 2 — копание, 3 — ресурсы, 4 — стройка, " +
             "5 — время пошло, 6 — первая ночь, 7 — рассвет и шахты, 8 — аура-башни, 9 — финал. " +
             "Если в списке меньше 10 записей или текст пуст — берётся встроенная реплика.")]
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

    [Header("Настройки")]
    [Tooltip("Сколько секунд игрок должен непрерывно двигаться, чтобы пройти шаг про перемещение")]
    [SerializeField] private float _moveHoldSeconds = 1.5f;

    private const string PrefsKey = "ShiftDig_TutorialDone";

    /// Пройден ли туториал (по флагу в PlayerPrefs).
    /// Используется кнопкой сброса и другими системами.
    public static bool HasCompleted => PlayerPrefs.GetInt(PrefsKey, 0) == 1;

    // Индекс первого шага, на котором время суток начинает идти.
    // Всё, что ниже — обучающая зона с замороженным таймером.
    private const int FirstTimedStepIndex = 5;

    // --- Счётчики действий игрока ---
    private static int _dugCount;
    private static int _builtCount;
    private static int _mineBuiltCount;
    private static int _nightsStarted;
    private static int _nightsSurvived;

    // --- Снимки счётчиков на момент показа текущего шага ---
    // Шаг закрывается только действием, совершённым УЖЕ ПОСЛЕ его показа
    private int _startDug;
    private int _startBuilt;
    private int _startMine;
    private int _startNightsStarted;
    private int _startNightsSurvived;

    // Встроенные реплики по умолчанию (порядок совпадает с _stepTexts).
    // Используются, если в инспекторе список короче или поле текста пустое.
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

    // Условия завершения шагов — логика, не текст: живёт в коде и идёт параллельно списку реплик
    private class TutorialStep
    {
        public Func<bool> CompleteCondition; // null — шаг завершается только по таймеру
        public float AutoCompleteSeconds;    // 0 — без запасного таймера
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

        // Туториал уже пройден — молча отключаемся, ничего не показываем и время не морозим
        if (PlayerPrefs.GetInt(PrefsKey, 0) == 1)
        {
            if (_tutorialUI != null) _tutorialUI.gameObject.SetActive(false);
            enabled = false;
            return;
        }

        // Подписки на события мира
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

    // ================== ПУБЛИЧНЫЕ ХУКИ ДЛЯ ДРУГИХ СИСТЕМ ==================

    /// Игрок выкопал блок породы (вызывается из GameManager.AddDugBlock).
    public static void NotifyDug()
    {
        _dugCount++;
    }

    /// Ночь закончилась, игрок дожил до рассвета.
    public static void NotifyNightEnded()
    {
        _nightsSurvived++;
    }

    /// Ран завершился (победа или поражение).
    /// Флаг «пройдено» ставим, только если игрок дошёл хотя бы до разморозки времени —
    /// тогда после смерти в обучающей зоне обучение начнётся заново, а после — нет.
    public static void NotifyRunEnded()
    {
        if (Instance == null) return;
        if (Instance._currentIndex >= FirstTimedStepIndex)
            Instance.MarkDone();
        else
            Instance.AbortSilently();
    }

    /// Сброс туториала — из настроек или для отладки.
    public static void ResetTutorial()
    {
        PlayerPrefs.DeleteKey(PrefsKey);
        PlayerPrefs.Save();
    }

    // ================== ЛОГИКА ШАГОВ ==================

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
            // 0 — ритм смены
            new TutorialStep { AutoCompleteSeconds = 3f },
            // 1 — движение
            new TutorialStep { CompleteCondition = () => _moveTimer >= _moveHoldSeconds },
            // 2 — копание
            new TutorialStep { CompleteCondition = () => _dugCount > _startDug },
            // 3 — ресурсы
            new TutorialStep { AutoCompleteSeconds = 8f },
            // 4 — стройка. Последний шаг с замороженным временем
            new TutorialStep
            {
                CompleteCondition = () => _builtCount > _startBuilt,
                AutoCompleteSeconds = 12f
            },
            // 5 — время пошло. Шаг держится до начала ночи
            new TutorialStep { CompleteCondition = () => _nightsStarted > _startNightsStarted },
            // 6 — первая ночь
            new TutorialStep { CompleteCondition = () => _nightsSurvived > _startNightsSurvived },
            // 7 — рассвет и шахты
            new TutorialStep
            {
                CompleteCondition = () => _mineBuiltCount > _startMine,
                AutoCompleteSeconds = 12f
            },
            // 8 — аура-башни, коротко
            new TutorialStep { AutoCompleteSeconds = 12f },
            // 9 — финал
            new TutorialStep { AutoCompleteSeconds = 6f }
        };
    }

    /// Реплика шага: из инспектора, а если её там нет — встроенная по умолчанию.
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

        // Снимок: шаг закроется только действиями, совершёнными после его показа
        _startDug = _dugCount;
        _startBuilt = _builtCount;
        _startMine = _mineBuiltCount;
        _startNightsStarted = _nightsStarted;
        _startNightsSurvived = _nightsSurvived;

        // На первом «временном» шаге отпускаем часы
        if (index >= FirstTimedStepIndex && GameTime.Instance != null)
            GameTime.Instance.IsFrozen = false;

        if (_tutorialUI != null)
            _tutorialUI.Show(GetStepText(index));
    }

    private void Update()
    {
        if (!_active || _finished || _tutorialUI == null || _steps == null || _currentIndex < 0)
            return;

        // Накопление времени непрерывного движения для шага про перемещение.
        // Мир на заморозке живёт, так что deltaTime тут честный.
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

        if (GameTime.Instance != null) GameTime.Instance.IsFrozen = false; // страховка: не оставляем часы стоять
        MarkDone();
    }

    private void MarkDone()
    {
        PlayerPrefs.SetInt(PrefsKey, 1);
        PlayerPrefs.Save();

        if (_tutorialUI != null) _tutorialUI.Hide();
        enabled = false;
    }

    /// Закрыть туториал без выставления флага «пройдено» (ранний конец рана).
    private void AbortSilently()
    {
        _finished = true;
        _active = false;
        if (GameTime.Instance != null) GameTime.Instance.IsFrozen = false;
        if (_tutorialUI != null) _tutorialUI.Hide();
        enabled = false;
    }
}
