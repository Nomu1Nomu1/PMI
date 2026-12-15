using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance { get; private set; }

    [Header("Main Menu Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject howToPlayPanel;

    [Header("Gameplay Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject gameOverPanel;

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button howToPlayButton;
    [SerializeField] private Button howToPlayExitButton;

    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRetryButton;
    [SerializeField] private Button pauseExitButton;

    [Header("Game Over Buttons")]
    [SerializeField] private Button gameOverRetryButton;
    [SerializeField] private Button gameOverExitButton;

    [Header("Game Over Score")]
    [SerializeField] private TMP_Text finalScoreText;

    private bool isPaused;
    private bool isGameStarted;

    private const string StartGameplayKey = "StartGameplay";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Pastikan waktu permainan kembali normal.
        Time.timeScale = 1f;

        // Hubungkan semua tombol.
        SetupButtonListeners();
    }

    private void Start()
    {
        // Periksa apakah Scene dibuka untuk Retry.
        bool startImmediately =
            PlayerPrefs.GetInt(StartGameplayKey, 0) == 1;

        // Hapus status agar tidak terbawa ke sesi berikutnya.
        PlayerPrefs.DeleteKey(StartGameplayKey);
        PlayerPrefs.Save();

        if (startImmediately)
        {
            StartGameplay();
        }
        else
        {
            ShowMainMenu();
        }
    }

    private void SetupButtonListeners()
    {
        // Main Menu.
        if (playButton != null)
            playButton.onClick.AddListener(StartGameplay);

        if (howToPlayButton != null)
            howToPlayButton.onClick.AddListener(ShowHowToPlay);

        if (howToPlayExitButton != null)
            howToPlayExitButton.onClick.AddListener(ShowMainMenu);

        // Pause Menu.
        if (pauseButton != null)
            pauseButton.onClick.AddListener(PauseGame);

        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);

        if (pauseRetryButton != null)
            pauseRetryButton.onClick.AddListener(RetryGame);

        if (pauseExitButton != null)
            pauseExitButton.onClick.AddListener(ReturnToMainMenu);

        // Game Over.
        if (gameOverRetryButton != null)
            gameOverRetryButton.onClick.AddListener(RetryGame);

        if (gameOverExitButton != null)
            gameOverExitButton.onClick.AddListener(ReturnToMainMenu);
    }

    // Menampilkan Main Menu.
    private void ShowMainMenu()
    {
        isGameStarted = false;
        isPaused = false;

        Time.timeScale = 0f;

        SetPanel(mainPanel, true);
        SetPanel(howToPlayPanel, false);
        SetPanel(pausePanel, false);
        SetPanel(gameOverPanel, false);

        if (pauseButton != null)
            pauseButton.gameObject.SetActive(false);
    }

    // Memulai gameplay.
    public void StartGameplay()
    {
        isGameStarted = true;
        isPaused = false;

        SetPanel(mainPanel, false);
        SetPanel(howToPlayPanel, false);
        SetPanel(pausePanel, false);
        SetPanel(gameOverPanel, false);

        if (pauseButton != null)
            pauseButton.gameObject.SetActive(true);

        Time.timeScale = 1f;
    }

    // Menampilkan petunjuk permainan.
    private void ShowHowToPlay()
    {
        SetPanel(mainPanel, false);
        SetPanel(howToPlayPanel, true);

        Time.timeScale = 0f;
    }

    // Menghentikan permainan sementara.
    public void PauseGame()
    {
        if (!isGameStarted || isPaused ||
            PlayerController.IsGameOver)
            return;

        isPaused = true;

        Time.timeScale = 0f;

        SetPanel(pausePanel, true);
    }

    // Melanjutkan permainan.
    public void ResumeGame()
    {
        if (!isPaused)
            return;

        isPaused = false;

        SetPanel(pausePanel, false);

        Time.timeScale = 1f;
    }

    // Menampilkan Game Over.
    public void ShowGameOver()
    {
        isGameStarted = false;
        isPaused = false;

        Time.timeScale = 0f;

        SetPanel(pausePanel, false);
        SetPanel(gameOverPanel, true);

        if (pauseButton != null)
            pauseButton.gameObject.SetActive(false);

        UpdateFinalScore();

        Debug.Log("GAME OVER PANEL DITAMPILKAN");
    }

    // Memperbarui skor akhir.
    private void UpdateFinalScore()
    {
        if (finalScoreText == null)
            return;

        int finalScore = 0;

        if (ScoreManager.Instance != null)
        {
            finalScore = ScoreManager.Instance.GetFishScore();
        }

        finalScoreText.text = finalScore.ToString();
    }

    // Mengulang Scene dan langsung memulai gameplay.
    public void RetryGame()
    {
        Time.timeScale = 1f;

        PlayerPrefs.SetInt(StartGameplayKey, 1);
        PlayerPrefs.Save();

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    // Kembali ke Main Menu dengan memuat ulang Scene.
    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;

        PlayerPrefs.SetInt(StartGameplayKey, 0);
        PlayerPrefs.Save();

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    // Mengaktifkan atau menonaktifkan panel.
    private void SetPanel(GameObject panel, bool active)
    {
        if (panel != null)
            panel.SetActive(active);
    }

    private void OnDestroy()
    {
        // Menghindari Instance menunjuk objek yang sudah dihancurkan.
        if (Instance == this)
            Instance = null;
    }
}
