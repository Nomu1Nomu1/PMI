using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(GridMover), typeof(SpriteFlipbook))]
public class EnemyController : MonoBehaviour
{
    [Header("0=Bawah(A) 1=Kiri(B) 2=Atas(C) 3=Kanan(D)")]
    [SerializeField] private SpriteClip[] walk = new SpriteClip[4];
    [SerializeField, Range(0f, 1f)] private float keepDirectionChance = 0.7f;

    private readonly List<Vector2Int> options = new(4); // dipakai ulang, tanpa alokasi per frame
    private GridMover mover;
    private SpriteFlipbook flipbook;
    private Vector2Int dir;
    private bool dead;

    private void Awake()
    {
        mover = GetComponent<GridMover>();
        flipbook = GetComponent<SpriteFlipbook>();
    }

    private void Start() => GameManager.Instance.AddEnemy();

    private void Update()
    {
        if (mover.IsMoving) return;

        var grid = GridMap.Instance;
        options.Clear();
        foreach (var d in GridMover.Dirs)
            if (d != -dir && !grid.IsBlocked(mover.Cell + d)) options.Add(d); // tidak langsung putar balik

        if (options.Count == 0)                       // jalan buntu: putar balik
        {
            if (dir == Vector2Int.zero || grid.IsBlocked(mover.Cell - dir)) return;
            options.Add(-dir);
        }

        // lurus terus dengan peluang tertentu, kalau tidak pilih arah acak
        if (!(options.Contains(dir) && Random.value < keepDirectionChance))
            dir = options[Random.Range(0, options.Count)];

        mover.TryMove(dir);
        flipbook.Play(walk[GridMover.DirIndex(dir)]);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (dead || !other.CompareTag("Blast")) return; // flag dead: cegah hitung ganda
        dead = true;
        GameManager.Instance.EnemyDied();
        Destroy(gameObject);
    }
}