using System.Collections.Generic;
using UnityEngine;

namespace Snake2048
{
    public class GridManager : MonoBehaviour
    {
        [SerializeField] private GameObject cellPrefab;
        [SerializeField] private float cellSize = 1.1f;

        private readonly HashSet<Vector2Int> blocked = new HashSet<Vector2Int>();
        private readonly List<GameObject> spawnedCells = new List<GameObject>();

        public Vector2Int Size { get; private set; }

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

        public void Clear()
        {
            foreach (GameObject go in spawnedCells)
                if (go != null) Destroy(go);
            spawnedCells.Clear();
            blocked.Clear();
        }

        public Vector3 CellToWorld(Vector2Int c) =>
            new Vector3((c.x - (Size.x - 1) / 2f) * cellSize, (c.y - (Size.y - 1) / 2f) * cellSize, 0f);

        public bool InBounds(Vector2Int c) =>
            c.x >= 0 && c.y >= 0 && c.x < Size.x && c.y < Size.y && !blocked.Contains(c);
    }
}
