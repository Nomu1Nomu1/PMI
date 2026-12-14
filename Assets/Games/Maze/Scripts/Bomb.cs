using System.Collections;
using UnityEngine;

public class Bomb : MonoBehaviour
{
    [SerializeField] private float fuse = 2f;
    [SerializeField] private int range = 2;

    private static readonly Vector2Int[] Dirs =
        { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    private Vector2Int cell;

    private IEnumerator Start() // Start sebagai coroutine: tanpa Update, tanpa timer manual
    {
        cell = GridMap.Instance.WorldToCell(transform.position);
        GridMap.Instance.SetBomb(cell, true);   // bom menghalangi jalan
        yield return new WaitForSeconds(fuse);
        Explode();
    }

    private void Explode()
    {
        var grid = GridMap.Instance;
        var pool = BlastPool.Instance;
        grid.SetBomb(cell, false);
        pool.Spawn(grid.CellToWorld(cell));

        foreach (var d in Dirs)
            for (int i = 1; i <= range; i++)
            {
                var c = cell + d * i;
                if (grid.IsStone(c)) break;              // batu menahan ledakan
                pool.Spawn(grid.CellToWorld(c));
                if (grid.TryBreak(c)) break;             // dinding hancur, ledakan berhenti
            }
        Destroy(gameObject);
    }
}