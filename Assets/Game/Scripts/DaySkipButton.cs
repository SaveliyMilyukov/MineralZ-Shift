using UnityEngine;
using UnityEngine.UI;

/// Кнопка «Пропустить день»: немедленно включает ночь.
/// Активна только когда день реально идёт и не заморожен туториалом.
/// Есть горячая клавиша (по умолчанию N).
public class DaySkipButton : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Button _button;

    [Header("Настройки")]
    [SerializeField] private KeyCode _skipHotkey = KeyCode.N;
    [Tooltip("Необязательно: текст кнопки, в него допишется горячая клавиша")]
    [SerializeField] private Text _label;

    private void Awake()
    {
        if (_button != null)
            _button.onClick.AddListener(HandleClicked);

        if (_label != null)
            _label.text = $"Пропустить день ({_skipHotkey})";
    }

    private void OnDestroy()
    {
        if (_button != null)
            _button.onClick.RemoveListener(HandleClicked);
    }

    private void Update()
    {
        if (GameTime.Instance == null) return;

        bool canSkip = GameTime.Instance.CanSkipDay;
        if (_button != null && _button.interactable != canSkip)
            _button.interactable = canSkip;

        if (canSkip && Input.GetKeyDown(_skipHotkey))
            Skip();
    }

    private void HandleClicked()
    {
        Skip();
    }

    private void Skip()
    {
        if (GameTime.Instance != null)
            GameTime.Instance.SkipDay();
    }
}
