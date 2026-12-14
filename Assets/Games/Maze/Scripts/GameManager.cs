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
    [SerializeField] private float endDelay = 1.2f; // jeda agar animasi menang/kalah sempat terlihat

    public int EnemiesAlive { get; private set; }
    public bool IsPaused { get; private set; }

    private int score;
    private bool ended;

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;               // reset: timeScale terbawa dari scene sebelumnya
        pausePanel.SetActive(false);
        winPanel.SetActive(false);
        losePanel.SetActive(false);

        // Y-sorting: objek yang lebih bawah digambar di depan
        var cam = Camera.main;
        cam.transparencySortMode = TransparencySortMode.CustomAxis;
        cam.transparencySortAxis = Vector3.up;
    }

    private void Start() => RefreshHud();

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
        Time.timeScale = paused ? 0f : 1f; // 0 = semua yang memakai Time.deltaTime berhenti
        pausePanel.SetActive(paused);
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

    // ---- Skor dan musuh ----
    public void AddScore(int value) { score += value; RefreshHud(); }
    public void AddEnemy() { EnemiesAlive++; RefreshHud(); }
    public void EnemyDied() { EnemiesAlive--; RefreshHud(); }

    // ---- Akhir permainan ----
    public void End(bool won)
    {
        if (ended) return; // cegah dipanggil dua kali
        ended = true;
        StartCoroutine(ShowEnd(won));
    }

    private IEnumerator ShowEnd(bool won)
    {
        yield return new WaitForSeconds(endDelay);

        if (won)
        {
            winScoreText.text = $"SCORE: {score}";
            winPanel.SetActive(true);
        }
        else
        {
            loseScoreText.text = $"SCORE: {score}";
            losePanel.SetActive(true);
        }
        Time.timeScale = 0f; // bekukan game di belakang menu
    }

    private void RefreshHud() => hudText.text =
        $"SCORE {score}   MUSUH {EnemiesAlive}\nWASD/Panah: jalan   Spasi: bom   Esc: pause";
}