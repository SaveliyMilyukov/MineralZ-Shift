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
            _targetAlpha = GameTime.Instance.CurrentPhase == GamePhase.Night ? nightAlpha : dayAlpha;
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
        _targetAlpha = phase == GamePhase.Night ? nightAlpha : dayAlpha;
    }

    void Update()
    {
        if (overlayRenderer == null) return;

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