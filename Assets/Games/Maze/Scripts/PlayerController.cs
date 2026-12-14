using UnityEngine;

[RequireComponent(typeof(GridMover), typeof(SpriteFlipbook))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private Bomb bombPrefab;
    [Header("0=Bawah(A) 1=Kiri(B) 2=Atas(C) 3=Kanan(D)")]
    [SerializeField] private SpriteClip[] walk = new SpriteClip[4];
    [SerializeField] private SpriteClip death;
    [SerializeField] private SpriteClip win;

    private GridMover mover;
    private SpriteFlipbook flipbook;
    private Bomb activeBomb;     // satu bom aktif dalam satu waktu
    private int facing;
    private bool alive = true;

    private void Awake()
    {
        mover = GetComponent<GridMover>();
        flipbook = GetComponent<SpriteFlipbook>();
    }

    private void Update()
    {
        if (!alive || GameManager.Instance.IsPaused) return; // saat pause, abaikan input (tombol Spasi tetap terbaca walau timeScale = 0)

        if (Input.GetKeyDown(KeyCode.Space) && activeBomb == null) // null-check Unity aman setelah Destroy
            activeBomb = Instantiate(bombPrefab, GridMap.Instance.CellToWorld(mover.Cell), Quaternion.identity);

        if (!mover.IsMoving)
        {
            if (mover.Cell == GridMap.Instance.ExitCell && GameManager.Instance.EnemiesAlive == 0)
            {
                Win();
                return;
            }

            Vector2Int dir = ReadInput();
            if (dir != Vector2Int.zero)
            {
                facing = GridMover.DirIndex(dir);
                mover.TryMove(dir);
            }
        }
        flipbook.Play(walk[facing], mover.IsMoving); // diam = frame pertama arah terakhir
    }

    private static Vector2Int ReadInput()
    {
        int x = Mathf.RoundToInt(Input.GetAxisRaw("Horizontal"));
        int y = Mathf.RoundToInt(Input.GetAxisRaw("Vertical"));
        if (x != 0) y = 0;               // tanpa diagonal
        return new Vector2Int(x, -y);    // sumbu y grid menghadap ke bawah
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!alive) return;
        if (other.TryGetComponent(out Gem gem)) gem.Collect();          // tanpa alokasi GC
        else if (other.CompareTag("Enemy") || other.CompareTag("Blast")) Die();
    }

    private void Die()
    {
        alive = false;
        flipbook.Play(death, true, false);
        GameManager.Instance.End(false);
    }

    private void Win()
    {
        alive = false;
        flipbook.Play(win);
        GameManager.Instance.End(true);
    }
}