using TMPro;
using UnityEngine;

namespace Snake2048
{
    /// <summary>
    /// [Untuk apa] Mengatur gerbang kunci (Keyhole) yang menghalangi ular/tile sampai jumlah hewan tertentu dimakan.
    /// [Untuk siapa] Dipakai oleh LevelManager untuk memblokir sel dan memantau progres makan ular.
    /// [Caranya bagaimana] Menyimpan jumlah target hewan yang harus dimakan (RequiredEaten) dan memperbarui label progres "X/Y".
    /// </summary>
    public class KeyholeTile : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        public int RequiredEaten { get; private set; }
        public Vector2Int Cell { get; private set; }

        /// <summary>
        /// [Untuk apa] Menginisialisasi posisi sel dan syarat jumlah hewan yang harus dimakan untuk membuka kunci.
        /// [Untuk siapa] Dipanggil oleh LevelManager.SpawnState().
        /// [Caranya bagaimana] Menyimpan Cell dan RequiredEaten lalu memanggil UpdateProgress(0).
        /// </summary>
        public void Init(Vector2Int cell, int requiredEaten)
        {
            Cell = cell;
            RequiredEaten = requiredEaten;
            UpdateProgress(0);
        }

        /// <summary>
        /// [Untuk apa] Memperbarui teks progres pada ikon kunci sesuai jumlah hewan yang sudah dimakan ular.
        /// [Untuk siapa] Dipanggil oleh LevelManager.SpawnState() dan LevelManager.Eat().
        /// [Caranya bagaimana] Memformat teks menjadi "currentEaten/RequiredEaten" dengan batas atas RequiredEaten.
        /// </summary>
        public void UpdateProgress(int currentEaten)
        {
            if (label != null)
                label.text = $"{Mathf.Min(currentEaten, RequiredEaten)}/{RequiredEaten}";
        }
    }
}
