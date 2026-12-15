using System.Collections.Generic;
using UnityEngine;

namespace Snake2048
{
    /// <summary>
    /// [Untuk apa] Membangun papan grid level, menyimpan sel yang terblokir, dan mengonversi koordinat grid ke posisi dunia 2D.
    /// [Untuk siapa] Dipakai oleh LevelManager (membangun papan & posisi spawn) dan SnakeController (validasi batas & posisi segmen).
    /// [Caranya bagaimana] Meng-instantiate cellPrefab untuk setiap sel aktif berukuran cellSize, memusatkan papan ke (0,0), dan mengecek batas lewat InBounds().
    /// </summary>
    public class GridManager : MonoBehaviour
    {
        [SerializeField] private GameObject cellPrefab;
        [SerializeField] private float cellSize = 1.1f;

        private readonly HashSet<Vector2Int> blocked = new HashSet<Vector2Int>();
        private readonly List<GameObject> spawnedCells = new List<GameObject>();

        public Vector2Int Size { get; private set; }

        /// <summary>
        /// [Untuk apa] Membuat ulang seluruh petak papan sesuai ukuran level dan daftar sel terblokir.
        /// [Untuk siapa] Dipanggil oleh LevelManager.LoadLevel().
        /// [Caranya bagaimana] Menghapus petak lama via Clear(), mencatat blockedCells ke HashSet, lalu meng-instantiate cellPrefab untuk sel yang tidak terblokir.
        /// </summary>
        public void Build(Vector2Int size, Vector2Int[] blockedCells = null)
        {
            Clear();
            Size = size;
            if (blockedCells != null)
            {
                foreach (Vector2Int b in blockedCells)
                    blocked.Add(b);
            }

            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (blocked.Contains(cell)) continue;
                    spawnedCells.Add(Instantiate(cellPrefab, CellToWorld(cell), Quaternion.identity, transform));
                }
            }
        }

        /// <summary>
        /// [Untuk apa] Membersihkan semua GameObject petak papan dan data sel terblokir dari level sebelumnya.
        /// [Untuk siapa] Dipanggil oleh GridManager.Build().
        /// [Caranya bagaimana] Menghancurkan tiap objek di spawnedCells lalu mengosongkan list spawnedCells dan HashSet blocked.
        /// </summary>
        public void Clear()
        {
            foreach (GameObject go in spawnedCells)
                if (go != null) Destroy(go);
            spawnedCells.Clear();
            blocked.Clear();
        }

        /// <summary>
        /// [Untuk apa] Mengubah koordinat grid (x, y) menjadi posisi dunia (Vector3) yang terpusat di tengah layar.
        /// [Untuk siapa] Dipanggil oleh GridManager.Build(), LevelManager, dan SnakeController.
        /// [Caranya bagaimana] Mengurangi indeks sel dengan setengah ukuran grid (Size - 1) / 2f lalu mengalikannya dengan cellSize.
        /// </summary>
        public Vector3 CellToWorld(Vector2Int c) =>
            new Vector3((c.x - (Size.x - 1) / 2f) * cellSize, (c.y - (Size.y - 1) / 2f) * cellSize, 0f);

        /// <summary>
        /// [Untuk apa] Mengecek apakah suatu koordinat sel berada di dalam papan dan bukan sel terblokir.
        /// [Untuk siapa] Dipanggil oleh LevelManager (slide & dorong peti) dan SnakeController (gerak ular).
        /// [Caranya bagaimana] Memastikan 0 <= x < Size.x, 0 <= y < Size.y, dan sel tidak ada di HashSet blocked.
        /// </summary>
        public bool InBounds(Vector2Int c) =>
            c.x >= 0 && c.y >= 0 && c.x < Size.x && c.y < Size.y && !blocked.Contains(c);
    }
}
