using TMPro;
using UnityEngine;

namespace Snake2048
{
    /// <summary>
    /// [Untuk apa] Mengatur perilaku, tampilan angka, sprite, dan animasi tiap tile hewan di grid.
    /// [Untuk siapa] Dipakai oleh LevelManager saat spawn/merge hewan dan SnakeController saat mengecek/memakan hewan.
    /// [Caranya bagaimana] Menyimpan posisi grid (Cell) dan nilai angka (Number), lalu menginterpolasi posisi dunia saat bergeser serta memainkan animasi pop/denyut skala di Update().
    /// </summary>
    public class AnimalTile : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private Vector3 baseScale;
        private Vector3 targetWorldPos;
        private bool isSliding;
        private float popTimer;
        private float bobOffset;

        public int Number { get; private set; }
        public Vector2Int Cell { get; private set; }

        /// <summary>
        /// [Untuk apa] Menyimpan skala awal prefab agar animasi pop dan denyut selalu mengacu ke ukuran asli.
        /// [Untuk siapa] Dipanggil otomatis oleh Unity saat objek dibuat.
        /// [Caranya bagaimana] Membaca transform.localScale dan menyimpannya ke baseScale.
        /// </summary>
        private void Awake()
        {
            baseScale = transform.localScale;
        }

        /// <summary>
        /// [Untuk apa] Menginisialisasi data awal tile hewan ketika baru di-spawn atau di-restore dari Undo.
        /// [Untuk siapa] Dipanggil oleh LevelManager.SpawnState().
        /// [Caranya bagaimana] Mengatur Cell, Number, sprite, teks label, reset status geser, dan memberi offset fase animasi denyut berdasarkan koordinat sel.
        /// </summary>
        public void Init(Vector2Int cell, int number, Sprite sprite)
        {
            Cell = cell;
            Number = number;
            spriteRenderer.sprite = sprite;
            label.text = number.ToString();
            if (baseScale == Vector3.zero) baseScale = transform.localScale;
            targetWorldPos = transform.position;
            isSliding = false;
            bobOffset = cell.x * 0.7f + cell.y * 1.3f;
        }

        /// <summary>
        /// [Untuk apa] Memerintahkan tile hewan untuk bergeser mulus ke sel baru.
        /// [Untuk siapa] Dipanggil oleh LevelManager.SlideTiles() saat pemain menggeser tile (IJKL/Arrow).
        /// [Caranya bagaimana] Memperbarui Cell, menetapkan targetWorldPos, dan mengaktifkan flag isSliding agar Update() menggerakkannya.
        /// </summary>
        public void SlideTo(Vector2Int newCell, Vector3 worldPos)
        {
            Cell = newCell;
            targetWorldPos = worldPos;
            isSliding = true;
        }

        /// <summary>
        /// [Untuk apa] Menggandakan angka dan mengganti sprite hewan setelah proses merge 2048 terjadi.
        /// [Untuk siapa] Dipanggil oleh LevelManager.SlideTiles() ketika dua tile bernilai sama bertabrakan.
        /// [Caranya bagaimana] Mengubah Number, spriteRenderer.sprite, teks label, dan menyetel popTimer = 0.18f untuk memicu efek membesar sesaat.
        /// </summary>
        public void Upgrade(int newNumber, Sprite newSprite)
        {
            Number = newNumber;
            spriteRenderer.sprite = newSprite;
            label.text = newNumber.ToString();
            popTimer = 0.18f;
        }

        /// <summary>
        /// [Untuk apa] Menjalankan animasi pergerakan geser, efek pop setelah merge, dan animasi denyut idle setiap frame.
        /// [Untuk siapa] Dipanggil otomatis oleh Unity setiap frame.
        /// [Caranya bagaimana] Menggeser posisi dengan Vector3.MoveTowards saat isSliding aktif, lalu mengatur localScale memakai fungsi Sinus untuk efek pop atau denyut lembut.
        /// </summary>
        private void Update()
        {
            if (isSliding)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetWorldPos, 16f * Time.deltaTime);
                if ((transform.position - targetWorldPos).sqrMagnitude < 0.0001f)
                {
                    transform.position = targetWorldPos;
                    isSliding = false;
                }
            }

            if (popTimer > 0f)
            {
                popTimer = Mathf.Max(0f, popTimer - Time.deltaTime);
                float p = popTimer / 0.18f;
                transform.localScale = baseScale * (1f + Mathf.Sin(p * Mathf.PI) * 0.22f);
            }
            else
            {
                float pulse = 1f + Mathf.Sin(Time.time * 3.2f + bobOffset) * 0.03f;
                transform.localScale = baseScale * pulse;
            }
        }
    }
}
