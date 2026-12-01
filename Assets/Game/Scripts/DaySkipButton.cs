using UnityEngine;
using UnityEngine.UI;

/// "Skip Day" button: instantly turns on the night.
/// Only active while the day is actually running and not frozen by the tutorial.
/// Has a hotkey (N by default).
public class DaySkipButton : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button _button;

    [Header("Settings")]
    [SerializeField] private KeyCode _skipHotkey = KeyCode.N;
    [Tooltip("Optional: button label; the hotkey is appended to it")]
    [SerializeField] private Text _label;

    private void Awake()
    {
        if (_button != null)
            _button.onClick.AddListener(HandleClicked);

        if (_label != null)
            _label.text = $"Пропустить день ({_skipHotkey})"; // player-facing, will be localized later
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
