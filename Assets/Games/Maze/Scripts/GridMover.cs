using UnityEngine;

public class GridMover : MonoBehaviour
{
    // Koordinat grid: y positif = ke bawah layar.
    // Urutan = indeks animasi: 0 Bawah(A), 1 Kiri(B), 2 Atas(C), 3 Kanan(D)
    public static readonly Vector2Int[] Dirs = { new(0, 1), new(-1, 0), new(0, -1), new(1, 0) };
    public static int DirIndex(Vector2Int d) => d.y > 0 ? 0 : d.x < 0 ? 1 : d.y < 0 ? 2 : 3;

    [SerializeField] private float speed = 4f; // unit dunia per detik

    private Vector3 target;
    public Vector2Int Cell { get; private set; }
    public bool IsMoving { get; private set; }

    private void Start()
    {
        var grid = GridMap.Instance;
        Cell = grid.WorldToCell(transform.position);
        transform.position = target = grid.CellToWorld(Cell); // snap ke tengah sel
    }

    public bool TryMove(Vector2Int dir)
    {
        if (IsMoving || GridMap.Instance.IsBlocked(Cell + dir)) return false;
        Cell += dir;                                   // sel logis pindah duluan
        target = GridMap.Instance.CellToWorld(Cell);
        IsMoving = true;
        return true;
    }

    private void Update()
    {
        if (!IsMoving) return;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        if (transform.position == target) IsMoving = false;
    }
}