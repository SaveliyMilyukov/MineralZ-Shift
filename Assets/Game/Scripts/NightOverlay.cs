using UnityEngine;

public class NightOverlay : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private SpriteRenderer overlayRenderer;
    [SerializeField] private float dayAlpha = 0f;      // Днем прозрачный
    [SerializeField] private float nightAlpha = 0.95f; // Ночью почти черный
    [SerializeField] private float transitionSpeed = 1.5f; // Скорость перехода (альфа в секунду)

    private float _targetAlpha;

    void Awake()
    {
        if (overlayRenderer == null) overlayRenderer = GetComponent<SpriteRenderer>();
        
        // Инициализация по текущей фазе
        if (GameTime.Instance != null)
            _targetAlpha = GetTargetForPhase(GameTime.Instance.CurrentPhase);
        else
            _targetAlpha = dayAlpha;

        SetAlpha(_targetAlpha);
    }

    void Start()
    {
        if (GameTime.Instance != null)
            GameTime.Instance.OnPhaseChanged += HandlePhaseChanged;
    }

    void OnDestroy()
    {
        if (GameTime.Instance != null)
            GameTime.Instance.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        _targetAlpha = GetTargetForPhase(phase);
    }

    /// Целевая альфа для фазы. Ночь: база + мутатор «Блэкаут» (сверху до 1).
    private float GetTargetForPhase(GamePhase phase)
    {
        if (phase == GamePhase.Night)
            return Mathf.Clamp01(nightAlpha + MutatorSystem.Mods.NightDarknessAdd);
        return dayAlpha;
    }

    void Update()
    {
        if (overlayRenderer == null) return;

        // Блэкаут активируется/деактивируется на лету — цель пересчитываем каждый кадр
        float target = GetTargetForPhase(GameTime.Instance != null ? GameTime.Instance.CurrentPhase : GamePhase.Day);
        if (Mathf.Abs(target - _targetAlpha) > 0.001f) _targetAlpha = target;

        Color c = overlayRenderer.color;
        if (Mathf.Abs(c.a - _targetAlpha) > 0.01f)
        {
            c.a = Mathf.MoveTowards(c.a, _targetAlpha, transitionSpeed * Time.deltaTime);
            overlayRenderer.color = c;
        }
    }

    private void SetAlpha(float alpha)
    {
        Color c = overlayRenderer.color;
        c.a = alpha;
        overlayRenderer.color = c;
    }
}
