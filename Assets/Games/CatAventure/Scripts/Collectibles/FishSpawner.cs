using UnityEngine;

public class FishSpawner : MonoBehaviour
{
    [Header("Fish Settings")]
    [SerializeField] private GameObject fishPrefab;

    [Header("Spawn Position")]
    [SerializeField] private float spawnPositionX = 12f;
    [SerializeField] private float spawnY = -3.1f;

    [Header("Spawn Interval")]
    [SerializeField] private float minSpawnInterval = 2f;
    [SerializeField] private float maxSpawnInterval = 3.5f;

    [Header("Obstacle Safety")]
    [Tooltip("Jarak aman horizontal antara ikan dan rintangan.")]
    [SerializeField] private float obstacleSafetyGap = 2.5f;

    [Header("Retry Settings")]
    [SerializeField] private float retryDelay = 0.25f;

    private float spawnTimer;

    private void Start()
    {
        SetNextSpawnTime();
    }

    private void Update()
    {
        if (PlayerController.IsGameOver)
            return;

        spawnTimer -= Time.deltaTime;

        if (spawnTimer > 0f)
            return;

        if (IsSpawnPositionSafe())
        {
            SpawnFish();
            SetNextSpawnTime();
        }
        else
        {
            // Mencoba kembali ketika posisi belum aman.
            spawnTimer = retryDelay;
        }
    }

    // Membuat perkiraan ukuran area ikan dari SpriteRenderer prefab.
    private Bounds GetFishSpawnBounds()
    {
        SpriteRenderer fishRenderer =
            fishPrefab.GetComponent<SpriteRenderer>();

        if (fishRenderer == null)
        {
            return new Bounds(
                new Vector3(spawnPositionX, spawnY, 0f),
                Vector3.one
            );
        }

        Vector3 size = fishRenderer.sprite != null
            ? fishRenderer.sprite.bounds.size
            : Vector3.one;

        Vector3 scale = fishRenderer.transform.localScale;

        size = new Vector3(
            size.x * Mathf.Abs(scale.x),
            size.y * Mathf.Abs(scale.y),
            0.1f
        );

        return new Bounds(
            new Vector3(spawnPositionX, spawnY, 0f),
            size
        );
    }

    // Memeriksa jarak ikan dengan semua rintangan aktif.
    private bool IsSpawnPositionSafe()
    {
        if (fishPrefab == null)
            return false;

        Bounds fishBounds = GetFishSpawnBounds();

        // Tambahkan jarak aman pada sisi kiri dan kanan ikan.
        fishBounds.Expand(
            new Vector3(obstacleSafetyGap * 2f, 0f, 0f)
        );

        // Semua obstacle yang menggunakan ObstacleMover diperiksa,
        // termasuk batu, batang, burung, dan trampolin.
        ObstacleMover[] activeObstacles =
            FindObjectsByType<ObstacleMover>(
                FindObjectsSortMode.None
            );

        foreach (ObstacleMover obstacle in activeObstacles)
        {
            if (obstacle == null)
                continue;

            SpriteRenderer obstacleRenderer =
                obstacle.GetComponent<SpriteRenderer>();

            if (obstacleRenderer == null)
                continue;

            if (fishBounds.Intersects(obstacleRenderer.bounds))
                return false;
        }

        return true;
    }

    // Membuat ikan pada posisi yang ditentukan.
    private void SpawnFish()
    {
        if (fishPrefab == null)
            return;

        Vector3 spawnPosition = new Vector3(
            spawnPositionX,
            spawnY,
            0f
        );

        Instantiate(
            fishPrefab,
            spawnPosition,
            Quaternion.identity
        );

        Debug.Log("IKAN BERHASIL SPAWN");
    }

    // Mengatur waktu spawn ikan berikutnya.
    private void SetNextSpawnTime()
    {
        spawnTimer = Random.Range(
            minSpawnInterval,
            maxSpawnInterval
        );
    }
}
