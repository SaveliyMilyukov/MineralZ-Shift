using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private GameObject pauseMenu;

    public bool IsPaused { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (pauseMenu != null) pauseMenu.SetActive(false);
    }

    void Update()
    {
        // Escape ставит на паузу, если не открыто окно шахты
        if (Input.GetKeyDown(KeyCode.Escape) && (MineUI.Instance == null || !MineUI.Instance.IsOpen))
        {
            TogglePause();
        }
    }

    public void TogglePause()
    {
        IsPaused = !IsPaused;
        
        // Единственный правильный способ остановить физику и анимации
        Time.timeScale = IsPaused ? 0f : 1f;
        
        if (pauseMenu != null) pauseMenu.SetActive(IsPaused);
        
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIClick();
    }

    public void Resume()
    {
        if (IsPaused) TogglePause();
    }

    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f; // Обязательно сбрасываем перед загрузкой
        SceneManager.LoadScene(sceneName);
    }
}