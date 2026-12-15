using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("HUD")]
    [SerializeField] private TMP_Text hudText;

    [Header("Panel menu")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject losePanel;
    [SerializeField] private TMP_Text winScoreText;
    [SerializeField] private TMP_Text loseScoreText;

    [Header("Scene dan waktu")]
    [SerializeField] private string mainMenuScene = "MainMenu";
    [SerializeField] private float endDelay = 1.2f;

    public PlayerController Player { get; set; }   // diisi oleh PlayerController saat Start
    public int EnemiesAlive { get; private set; }
    public bool IsPaused { get; private set; }

    private int score, gemsLeft;
    private bool ended;

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;

        HidePanel(pausePanel, nameof(pausePanel));
        HidePanel(winPanel, nameof(winPanel));
        HidePanel(losePanel, nameof(losePanel));

        var cam = Camera.main;
        cam.transparencySortMode = TransparencySortMode.CustomAxis;
        cam.transparencySortAxis = Vector3.up;
    }

    private static void HidePanel(GameObject panel, string slotName)
    {
        if (panel == null) { Debug.LogError($"GameManager: slot '{slotName}' belum diisi!"); return; }
        panel.SetActive(false);
    }

    private void Start()
    {
        // semua gem sudah dibuat GridMap di Awake, jadi cukup dihitung sekali di sini
        gemsLeft = FindObjectsByType<Gem>(FindObjectsSortMode.None).Length;
        Debug.Log($"GameManager: total gem = {gemsLeft}");
        RefreshHud();
    }

    private void Update()
    {
        if (!ended && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)))
            SetPaused(!IsPaused);

        if (Input.GetKeyDown(KeyCode.R)) Restart();
    }

    // ---- Pause ----
    public void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        if (pausePanel != null) pausePanel.SetActive(paused);
        if (AudioManager.Instance != null) AudioManager.Instance.SetMusicPaused(paused);
    }

    public void Resume() => SetPaused(false);

    // ---- Pindah scene (dipanggil tombol) ----
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    // ---- Skor, musuh, gem ----
    public void AddScore(int value) { score += value; RefreshHud(); }
    public void AddEnemy() { EnemiesAlive++; RefreshHud(); }
    public void EnemyDied() { EnemiesAlive--; RefreshHud(); }

    public void GemCollected()
    {
        gemsLeft--;
        if (gemsLeft > 0) return;

        // gem terakhir diambil: menang
        if (Player != null) Player.Win(); // mainkan animasi menang, lalu memanggil End(true)
        else End(true);
    }

    // ---- Akhir permainan ----
    public void End(bool won)
    {
        if (ended) return;
        ended = true;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayEnd(won);
        Debug.Log($"GameManager.End dipanggil, menang = {won}");
        StartCoroutine(ShowEnd(won));
    }

    private IEnumerator ShowEnd(bool won)
    {
        yield return new WaitForSecondsRealtime(endDelay); // tidak terpengaruh timeScale

        GameObject panel = won ? winPanel : losePanel;
        TMP_Text label = won ? winScoreText : loseScoreText;

        if (label != null) label.text = $"SCORE: {score}";
        else Debug.LogError("GameManager: slot Score Text (Win/Lose) belum diisi!");

        if (panel != null) panel.SetActive(true);
        else Debug.LogError("GameManager: slot Win/Lose Panel belum diisi!");

        Time.timeScale = 0f; // bekukan game di belakang menu
    }

    private void RefreshHud() => hudText.text = $"SCORE: {score}   MUSUH: {EnemiesAlive}";
}