using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// Вью туториала: панель с текстом, печатающийся текст, кнопка «Пропустить».
/// Висит на отдельном объекте внутри Canvas, работает и на паузе (unscaled-время).
public class TutorialUI : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private Text _stepText;
    [SerializeField] private Button _skipButton;

    [Header("Настройки")]
    [SerializeField] private float _fadeDuration = 0.35f;
    [SerializeField] private float _charDelay = 0.02f;

    public event Action SkipClicked;

    private Coroutine _fadeRoutine;
    private Coroutine _typeRoutine;

    private void Awake()
    {
        if (_skipButton != null)
            _skipButton.onClick.AddListener(() => SkipClicked?.Invoke());

        // Клик по тексту не должен перехватывать копание игрока
        if (_stepText != null)
            _stepText.raycastTarget = false;

        if (_canvasGroup != null)
            _canvasGroup.alpha = 0f;
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_skipButton != null)
            _skipButton.onClick.RemoveAllListeners();
    }

    public void Show(string text)
    {
        gameObject.SetActive(true);

        if (_typeRoutine != null) StopCoroutine(_typeRoutine);
        _typeRoutine = StartCoroutine(TypeRoutine(text));

        FadeTo(1f, null);
    }

    public void Hide()
    {
        if (_typeRoutine != null)
        {
            StopCoroutine(_typeRoutine);
            _typeRoutine = null;
        }
        FadeTo(0f, () => gameObject.SetActive(false));
    }

    private void FadeTo(float target, Action onComplete)
    {
        if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
        _fadeRoutine = StartCoroutine(FadeRoutine(target, onComplete));
    }

    private IEnumerator FadeRoutine(float target, Action onComplete)
    {
        if (_canvasGroup == null) yield break;

        float start = _canvasGroup.alpha;
        float t = 0f;
        while (t < _fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            _canvasGroup.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(t / _fadeDuration));
            yield return null;
        }
        _canvasGroup.alpha = target;
        _fadeRoutine = null;

        if (onComplete != null) onComplete();
    }

    private IEnumerator TypeRoutine(string text)
    {
        _stepText.text = "";
        for (int i = 0; i <= text.Length; i++)
        {
            // Клик или любая клавиша — мгновенно показать весь текст, не мучаем игрока
            if (Input.GetMouseButtonDown(0) || Input.anyKeyDown)
                break;

            _stepText.text = text.Substring(0, i);
            yield return new WaitForSecondsRealtime(_charDelay);
        }
        _stepText.text = text;
        _typeRoutine = null;
    }
}
