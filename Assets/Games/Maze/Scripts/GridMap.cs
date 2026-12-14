using System.Collections.Generic;
using UnityEngine;

public class GridMap : MonoBehaviour
{
    public static GridMap Instance { get; private set; }

    [Header("Grid")]
    [SerializeField] private Vector2 cellSize = new Vector2(1f, 0.75f);
    // # batu | B dinding hancur | . gem oranye | g gem biru | _ kosong
    // P hero | R musuh merah | Y musuh kuning | X tangga keluar
    [SerializeField] private string[] layout =
    {
        "##########",
        "#..#g#B..#",
        "#.#..R...#",
        "#..B.#.#.#",
        "#.#..X.B.#",
        "#.B.#..#.#",
        "#g#..B.#.#",
        "#..#.#..Y#",
        "#P..B..g.#",
        "##########"
    };

    [Header("Prefabs")]
    [SerializeField] private GameObject floorPrefab;
    [SerializeField] private GameObject exitPrefab;
    [SerializeField] private GameObject stonePrefab;
    [SerializeField] private GameObject breakablePrefab;
    [SerializeField] private GameObject gemOrangePrefab;
    [SerializeField] private GameObject gemBluePrefab;
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject enemyRedPrefab;
    [SerializeField] private GameObject enemyYellowPrefab;

    private int width, height;
    private bool[,] stones;
    private readonly Dictionary<Vector2Int, GameObject> breakables = new();
    private readonly HashSet<Vector2Int> bombs = new();

    public Vector2Int ExitCell { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;   // harus sebelum Build(): objek yang di-spawn memanggil Instance
        Build();
    }

    private void Build()
    {
        height = layout.Length;
        width = layout[0].Length;
        stones = new bool[width, height];

        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            var cell = new Vector2Int(x, y);
            Vector3 pos = CellToWorld(cell);
            char ch = layout[y][x];

            if (ch == '#') { stones[x, y] = true; Spawn(stonePrefab, pos); continue; }
            if (ch == 'X') { ExitCell = cell; Spawn(exitPrefab, pos); continue; }

            Spawn(floorPrefab, pos); // semua sel non-batu punya lantai
            switch (ch)
            {
                case 'B': breakables[cell] = Spawn(breakablePrefab, pos); break;
                case '.': Spawn(gemOrangePrefab, pos); break;
                case 'g': Spawn(gemBluePrefab, pos); break;
                case 'P': Spawn(playerPrefab, pos); break;
                case 'R': Spawn(enemyRedPrefab, pos); break;
                case 'Y': Spawn(enemyYellowPrefab, pos); break;
            }
        }
    }

    // prefab kosong dilewati, jadi kamu bisa tes bertahap
    private GameObject Spawn(GameObject prefab, Vector3 pos) =>
        prefab ? Instantiate(prefab, pos, Quaternion.identity, transform) : null;

    public Vector3 CellToWorld(Vector2Int c) => new Vector3(
        (c.x - (width - 1) * 0.5f) * cellSize.x,
        -(c.y - (height - 1) * 0.5f) * cellSize.y, 0f);

    public Vector2Int WorldToCell(Vector3 p) => new Vector2Int(
        Mathf.RoundToInt(p.x / cellSize.x + (width - 1) * 0.5f),
        Mathf.RoundToInt(-p.y / cellSize.y + (height - 1) * 0.5f));

    public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < width && c.y < height;
    public bool IsStone(Vector2Int c) => !InBounds(c) || stones[c.x, c.y];
    public bool IsBlocked(Vector2Int c) => IsStone(c) || breakables.ContainsKey(c) || bombs.Contains(c);

    public bool TryBreak(Vector2Int c)
    {
        if (!breakables.Remove(c, out var wall)) return false;
        Destroy(wall);
        return true;
    }

    public void SetBomb(Vector2Int c, bool present)
    {
        if (present) bombs.Add(c); else bombs.Remove(c);
    }
}