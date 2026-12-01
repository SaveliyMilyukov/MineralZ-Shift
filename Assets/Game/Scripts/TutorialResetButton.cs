using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// "Reset Tutorial" button for the settings/pause menu.
/// Clears the "completed" flag - after a scene reload the tutorial runs again.
/// Hidden for players who have not completed the tutorial yet (they don't need it).
public class TutorialResetButton : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button _button;
    [Tooltip("Optional: button label; shows the confirmation text after reset")]
    [SerializeField] private Text _label;

    [Header("Settings")]
    [Tooltip("Hide the button if the tutorial has not been completed yet")]
    [SerializeField] private bool hideIfNotCompleted = true;
    [Tooltip("Reload the scene right after reset - the player immediately sees the tutorial")]
    [SerializeField] private bool reloadSceneAfterReset = false;

    [TextArea(2, 3)]
    [SerializeField] private string _defaultLabel = "Сбросить туториал";      // player-facing, localized later
    [TextArea(2, 3)]
    [SerializeField] private string _resetDoneLabel = "Сброшено!\nПерезапусти игру,\nчтобы пройти заново"; // player-facing, localized later

    private bool _resetDone;

    private void Awake()
    {
        if (_button != null)
            _button.onClick.AddListener(HandleClicked);

        // Only players who already completed (or skipped) the tutorial need this button
        if (hideIfNotCompleted && !TutorialManager.HasCompleted)
        {
            gameObject.SetActive(false);
            return;
        }

        if (_label != null)
            _label.text = _defaultLabel;
    }

    private void OnDestroy()
    {
        if (_button != null)
            _button.onClick.RemoveListener(HandleClicked);
    }

    private void HandleClicked()
    {
        if (_resetDone) return;

        TutorialManager.ResetTutorial();
        _resetDone = true;

        if (_label != null)
            _label.text = _resetDoneLabel;

        if (_button != null)
            _button.interactable = false;

        if (reloadSceneAfterReset)
        {
            // Reload the active scene: works during pause too (timeScale = 0 does not block loading)
            Scene activeScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(activeScene.buildIndex);
        }
    }
}
