using UnityEngine;

public class GameQuitter : MonoBehaviour
{
    bool quit = false;

    private void Start()
    {
        if (Application.platform == RuntimePlatform.WebGLPlayer)
            enabled = false;
    }

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape) && !quit)
        {
            quit = true;
            Application.Quit();
        }
    }
}
