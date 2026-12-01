using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Кнопка «Сбросить туториал» для меню настроек/паузы.
/// Стирает флаг «пройдено» — после перезапуска сцены туториал пойдёт заново.
/// У игроков, которые ещё не проходили туториал, кнопка спрятана (она им не нужна).
public class TutorialResetButton : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Button _button;
    [Tooltip("Необязательно: текст кнопки, в него пишется подтверждение после сброса")]
    [SerializeField] private Text _label;

    [Header("Настройки")]
    [Tooltip("Спрятать кнопку, если туториал ещё не пройден")]
    [SerializeField] private bool hideIfNotCompleted = true;
    [Tooltip("Сразу перезапустить сцену после сброса — игрок сразу увидит туториал")]
    [SerializeField] private bool reloadSceneAfterReset = false;

    [TextArea(2, 3)]
    [SerializeField] private string _defaultLabel = "Сбросить туториал";
    [TextArea(2, 3)]
    [SerializeField] private string _resetDoneLabel = "Сброшено!\nПерезапусти игру,\nчтобы пройти заново";

    private bool _resetDone;

    private void Awake()
    {
        if (_button != null)
            _button.onClick.AddListener(HandleClicked);

        // Кнопка нужна только тем, кто туториал уже прошёл (или скипнул)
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
            // Перезагрузка активной сцены: работает и под паузой (timeScale = 0 не мешает загрузке)
            Scene activeScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(activeScene.buildIndex);
        }
    }
}
