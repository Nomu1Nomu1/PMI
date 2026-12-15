using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [System.Serializable]
    public class ObstacleData
    {
        public string obstacleName;
        public GameObject prefab;
        public float spawnY;
    }

    [Header("Obstacle List")]
    [SerializeField] private ObstacleData[] obstacles;

    [Header("Spawn Settings")]
    [SerializeField] private float spawnPositionX = 12f;
    [SerializeField] private float minSpawnInterval = 2.5f;
    [SerializeField] private float maxSpawnInterval = 3.5f;

    [Header("Obstacle Distance")]
    [Tooltip("Jarak minimum antara dua rintangan.")]
    [SerializeField] private float minObstacleGap = 4f;

    [Header("Fish Safety")]
    [Tooltip("Jarak aman horizontal antara rintangan dan ikan.")]
    [SerializeField] private float minimumFishDistance = 2.5f;

    [Header("Retry Settings")]
    [SerializeField] private float retryDelay = 0.25f;

    private float spawnTimer;
    private int previousObstacleIndex = -1;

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

        int index = GetRandomObstacleIndex();

        if (index < 0)
        {
            spawnTimer = retryDelay;
            return;
        }

        ObstacleData selectedObstacle = obstacles[index];

        if (selectedObstacle.prefab == null)
        {
            spawnTimer = retryDelay;
            return;
        }

        // Pastikan tidak terlalu dekat dengan obstacle sebelumnya.
        if (!IsObstacleDistanceSafe(selectedObstacle))
        {
            spawnTimer = retryDelay;
            return;
        }

        // Pastikan tidak terlalu dekat dengan ikan.
        if (!IsFishDistanceSafe(selectedObstacle))
        {
            spawnTimer = retryDelay;
            return;
        }

        SpawnObstacle(index);
        SetNextSpawnTime();
    }

    // Memilih obstacle secara acak.
    private int GetRandomObstacleIndex()
    {
        if (obstacles == null || obstacles.Length == 0)
            return -1;

        if (obstacles.Length == 1)
            return 0;

        int index = Random.Range(0, obstacles.Length);

        int attempts = 0;

        while (index == previousObstacleIndex && attempts < 20)
        {
            index = Random.Range(0, obstacles.Length);
            attempts++;
        }

        return index;
    }

    // Menghitung ukuran area sprite dari prefab.
    private Bounds GetObstacleSpawnBounds(ObstacleData data)
    {
        SpriteRenderer renderer =
            data.prefab.GetComponent<SpriteRenderer>();

        Vector3 position = new Vector3(
            spawnPositionX,
            data.spawnY,
            0f
        );

        if (renderer == null)
            return new Bounds(position, Vector3.one);

        Vector3 size = renderer.sprite != null
            ? renderer.sprite.bounds.size
            : Vector3.one;

        Vector3 scale = renderer.transform.localScale;

        size = new Vector3(
            size.x * Mathf.Abs(scale.x),
            size.y * Mathf.Abs(scale.y),
            0.1f
        );

        return new Bounds(position, size);
    }

    // Memeriksa jarak dengan obstacle yang masih aktif.
    private bool IsObstacleDistanceSafe(ObstacleData selected)
    {
        Bounds newBounds = GetObstacleSpawnBounds(selected);

        newBounds.Expand(
            new Vector3(minObstacleGap * 2f, 0f, 0f)
        );

        ObstacleMover[] activeObstacles =
            FindObjectsByType<ObstacleMover>(
                FindObjectsSortMode.None
            );

        foreach (ObstacleMover obstacle in activeObstacles)
        {
            if (obstacle == null)
                continue;

            SpriteRenderer renderer =
                obstacle.GetComponent<SpriteRenderer>();

            if (renderer == null)
                continue;

            if (newBounds.Intersects(renderer.bounds))
                return false;
        }

        return true;
    }

    // Memeriksa jarak dengan ikan yang masih aktif.
    private bool IsFishDistanceSafe(ObstacleData selected)
    {
        Bounds obstacleBounds =
            GetObstacleSpawnBounds(selected);

        obstacleBounds.Expand(
            new Vector3(minimumFishDistance * 2f, 0f, 0f)
        );

        FishMover[] fishes =
            FindObjectsByType<FishMover>(
                FindObjectsSortMode.None
            );

        foreach (FishMover fish in fishes)
        {
            if (fish == null)
                continue;

            SpriteRenderer renderer =
                fish.GetComponent<SpriteRenderer>();

            if (renderer == null)
                continue;

            if (obstacleBounds.Intersects(renderer.bounds))
                return false;
        }

        return true;
    }

    // Membuat obstacle.
    private void SpawnObstacle(int index)
    {
        ObstacleData selectedObstacle = obstacles[index];

        Vector3 spawnPosition = new Vector3(
            spawnPositionX,
            selectedObstacle.spawnY,
            0f
        );

        Instantiate(
            selectedObstacle.prefab,
            spawnPosition,
            Quaternion.identity
        );

        previousObstacleIndex = index;

        Debug.Log(
            "OBSTACLE SPAWN: " + selectedObstacle.obstacleName
        );
    }

    // Mengatur waktu spawn obstacle berikutnya.
    private void SetNextSpawnTime()
    {
        spawnTimer = Random.Range(
            minSpawnInterval,
            maxSpawnInterval
        );
    }
}
