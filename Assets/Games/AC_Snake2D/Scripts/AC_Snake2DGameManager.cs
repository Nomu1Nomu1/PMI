using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Skor, menu Play, Pause (Resume / Menu Utama), Game Over, dan Restart.
// Pause memakai bendera IsPlaying (bukan Time.timeScale) supaya aman digabung dengan game lain.
public class AC_Snake2DGameManager : MonoBehaviour
{
    public Text scoreText;
    public Text bestText;
    public Text finalText;
    public GameObject gameOverPanel;
    public GameObject menuPanel;   // menu awal (tombol Play)
    public GameObject pausePanel;  // menu pause (Resume / Menu Utama)

    // true = game berjalan. false = sedang di menu atau pause.
    public static bool IsPlaying = true;
    static bool skipMenu;

    const string BestKey = "AC_SlitherBest";
    int score;
    int best;
    bool isOver;

    void Start()
    {
        best = PlayerPrefs.GetInt(BestKey, 0);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);

        if (menuPanel != null && !skipMenu)
        {
            menuPanel.SetActive(true);
            IsPlaying = false;
        }
        else
        {
            if (menuPanel != null) menuPanel.SetActive(false);
            IsPlaying = true;
        }
        skipMenu = false;
        Refresh();
    }

    void Update()
    {
        if (isOver && AC_Snake2DInput.RestartPressed()) Restart();

        if (AC_Snake2DInput.PausePressed())
        {
            if (pausePanel != null && pausePanel.activeSelf) ResumeGame();
            else PauseGame();
        }
    }

    public void AddScore(int amount)
    {
        if (isOver) return;
        score += amount;
        if (score > best)
        {
            best = score;
            PlayerPrefs.SetInt(BestKey, best);
        }
        Refresh();
    }

    public void StartGame()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        IsPlaying = true;
    }

    public void PauseGame()
    {
        if (isOver || !IsPlaying || pausePanel == null) return;
        IsPlaying = false;
        pausePanel.SetActive(true);
    }

    public void ResumeGame()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (!isOver) IsPlaying = true;
    }

    // Kembali ke halaman pertama (menu Play)
    public void GoHome()
    {
        skipMenu = false;
        Reload();
    }

    public void GameOver()
    {
        if (isOver) return;
        isOver = true;
        PlayerPrefs.Save();
        if (finalText != null) finalText.text = "Skor: " + score + "   Terbaik: " + best;
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
    }

    // Main lagi langsung, tanpa lewat menu Play
    public void Restart()
    {
        skipMenu = true;
        Reload();
    }

    void Reload()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void Refresh()
    {
        if (scoreText != null) scoreText.text = "Skor: " + score;
        if (bestText != null) bestText.text = "Terbaik: " + best;
    }
}