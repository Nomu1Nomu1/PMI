using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameScene = "SampleScene"; // ganti sesuai nama scene game-mu (A.1)

    private void Awake() => Time.timeScale = 1f; // timeScale terbawa antar-scene: reset di sini

    public void Play() => SceneManager.LoadScene(gameScene);

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // di Editor: hentikan Play Mode
#else
        Application.Quit();                              // di build: tutup aplikasi
#endif
    }
}