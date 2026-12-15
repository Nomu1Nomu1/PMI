using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [Header("Score Settings")]
    [SerializeField] private int fishPoints = 1;

    [Header("UI Settings")]
    [SerializeField] private TMP_Text fishScoreText;

    private int fishScore = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        fishScore = 0;
        UpdateScoreUI();
    }

    // Menambahkan poin ketika ikan dikumpulkan.
    public void AddFishPoint()
    {
        fishScore += fishPoints;
        UpdateScoreUI();

        Debug.Log("SKOR IKAN: " + fishScore);
    }

    // Menampilkan angka saja pada UI.
    private void UpdateScoreUI()
    {
        if (fishScoreText != null)
        {
            fishScoreText.text = ": " + fishScore;
        }
    }

    public int GetFishScore()
    {
        return fishScore;
    }
}
