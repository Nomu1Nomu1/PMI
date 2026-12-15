using TMPro;
using UnityEngine;

namespace Snake2048
{
    /// <summary>
    /// [Untuk apa] Mengatur objek peti kayu (Crate) yang bisa didorong oleh ular dan dapat menutup lubang (Hole).
    /// [Untuk siapa] Dipakai oleh LevelManager saat spawn, dorong peti (TryPushCrate), dan simpan/muat Undo.
    /// [Caranya bagaimana] Menyimpan koordinat grid (Cell) dan angka opsional, lalu menggeser posisi objek secara halus di Update().
    /// </summary>
    public class CrateTile : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        private Vector3 targetPos;
        private bool moving;

        public int Number { get; private set; }
        public Vector2Int Cell { get; private set; }

        /// <summary>
        /// [Untuk apa] Menginisialisasi posisi sel, angka label, dan posisi dunia awal peti.
        /// [Untuk siapa] Dipanggil oleh LevelManager.SpawnState().
        /// [Caranya bagaimana] Mengisi Cell, Number, menampilkan teks jika number > 0, dan langsung menempatkan transform pada worldPos.
        /// </summary>
        public void Init(Vector2Int cell, int number, Vector3 worldPos)
        {
            Cell = cell;
            Number = number;
            if (label != null) label.text = number > 0 ? number.ToString() : string.Empty;
            transform.position = worldPos;
            targetPos = worldPos;
        }

        /// <summary>
        /// [Untuk apa] Memindahkan peti ke sel tujuan secara animasi halus saat didorong ular.
        /// [Untuk siapa] Dipanggil oleh LevelManager.TryPushCrate().
        /// [Caranya bagaimana] Memperbarui Cell, menyimpan targetPos, dan menyalakan flag moving.
        /// </summary>
        public void MoveTo(Vector2Int newCell, Vector3 worldPos)
        {
            Cell = newCell;
            targetPos = worldPos;
            moving = true;
        }

        /// <summary>
        /// [Untuk apa] Menggerakkan peti menuju targetPos setiap frame selama status moving aktif.
        /// [Untuk siapa] Dipanggil otomatis oleh Unity setiap frame.
        /// [Caranya bagaimana] Menggunakan Vector3.MoveTowards dengan kecepatan 12 unit/detik lalu mematikan flag moving saat sudah tiba.
        /// </summary>
        private void Update()
        {
            if (!moving) return;
            transform.position = Vector3.MoveTowards(transform.position, targetPos, 12f * Time.deltaTime);
            if ((transform.position - targetPos).sqrMagnitude < 0.0001f)
            {
                transform.position = targetPos;
                moving = false;
            }
        }
    }
}
