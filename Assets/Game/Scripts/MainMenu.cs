using UnityEngine;
using UnityEngine.SceneManagement;


public class MainMenu : MonoBehaviour
{
    public GameObject quitGameBtn;

    public void Start()
    {
        if (Application.platform == RuntimePlatform.WebGLPlayer)
            quitGameBtn.SetActive(false);
    }

    public void QuitGame()
    {
        if (Application.platform == RuntimePlatform.WebGLPlayer) return;
        Application.Quit();
    }

    public void LoadScene(string sceneName_)
    {
        SceneManager.LoadScene(sceneName_);
    }
}
