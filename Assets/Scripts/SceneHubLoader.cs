using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneHubLoader : MonoBehaviour
{
    // Pastikan Time.timeScale kembali normal jika game sebelumnya sempat Pause
    public void LoadSceneByName(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    public void BackToHub()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("HubMainMenu");
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}