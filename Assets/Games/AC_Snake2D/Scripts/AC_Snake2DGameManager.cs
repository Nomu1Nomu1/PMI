using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Skor, skor terbaik, layar Game Over, dan tombol Restart (tombol R juga bisa).
public class AC_Snake2DGameManager : MonoBehaviour
{
    public Text scoreText;
    public Text bestText;
    public Text finalText;
    public GameObject gameOverPanel;

    const string BestKey = "AC_SlitherBest";
    int score;
    int best;
    bool isOver;

    void Start()
    {
        best = PlayerPrefs.GetInt(BestKey, 0);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        Refresh();
    }

    void Update()
    {
        if (isOver && AC_Snake2DInput.RestartPressed()) Restart();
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

    public void GameOver()
    {
        if (isOver) return;
        isOver = true;
        PlayerPrefs.Save();
        if (finalText != null) finalText.text = "Skor: " + score + "   Terbaik: " + best;
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
    }

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void Refresh()
    {
        if (scoreText != null) scoreText.text = "Skor: " + score;
        if (bestText != null) bestText.text = "Terbaik: " + best;
    }
}
