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
    private Bomb activeBomb;
    private int facing;
    private bool alive = true;

    private void Awake()
    {
        mover = GetComponent<GridMover>();
        flipbook = GetComponent<SpriteFlipbook>();
    }

    private void Start() => GameManager.Instance.Player = this; // daftarkan diri ke GameManager

    private void Update()
    {
        if (!alive || GameManager.Instance.IsPaused) return;

        if (Input.GetKeyDown(KeyCode.Space) && activeBomb == null)
            activeBomb = Instantiate(bombPrefab, GridMap.Instance.CellToWorld(mover.Cell), Quaternion.identity);

        if (!mover.IsMoving)
        {
            Vector2Int dir = ReadInput();
            if (dir != Vector2Int.zero)
            {
                facing = GridMover.DirIndex(dir);
                mover.TryMove(dir);
            }
        }
        flipbook.Play(walk[facing], mover.IsMoving);
    }

    private static Vector2Int ReadInput()
    {
        int x = Mathf.RoundToInt(Input.GetAxisRaw("Horizontal"));
        int y = Mathf.RoundToInt(Input.GetAxisRaw("Vertical"));
        if (x != 0) y = 0;
        return new Vector2Int(x, -y);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!alive) return;
        if (other.TryGetComponent(out Gem gem)) gem.Collect();
        else if (other.CompareTag("Enemy") || other.CompareTag("Blast")) Die();
    }

    private void Die()
    {
        alive = false;
        flipbook.Play(death, true, false);
        GameManager.Instance.End(false);
    }

    public void Win() // dipanggil GameManager saat gem terakhir diambil
    {
        if (!alive) return;
        alive = false;
        flipbook.Play(win);
        GameManager.Instance.End(true);
    }
}