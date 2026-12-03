using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// Tutorial view: panel with text, typewriter effect and a Skip button.
/// Sits on a separate object inside the Canvas, works during pause too (unscaled time).
public class TutorialUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private Text _stepText;
    [SerializeField] private Button _skipButton;

    [Header("Settings")]
    [SerializeField] private float _fadeDuration = 0.35f;
    [SerializeField] private float _charDelay = 0.02f;
    [Tooltip("Key that instantly reveals the full text. Intentionally not LMB / not WASD, because those are used for movement and building.")]
    [SerializeField] private KeyCode _skipTypeKey = KeyCode.Space;

    public event Action SkipClicked;

    private Coroutine _fadeRoutine;
    private Coroutine _typeRoutine;

    private void Awake()
    {
        if (_skipButton != null)
            _skipButton.onClick.AddListener(() => SkipClicked?.Invoke());

        // Clicking the text must not intercept player digging input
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
            // Only Space skips the typewriter. WASD/E/LMB are gameplay input -
            // letting them skip made the text unusable during the movement step.
            if (i > 0 && Input.GetKeyDown(_skipTypeKey))
                break;

            _stepText.text = text.Substring(0, i);
            yield return new WaitForSecondsRealtime(_charDelay);
        }
        _stepText.text = text;
        _typeRoutine = null;
    }
}