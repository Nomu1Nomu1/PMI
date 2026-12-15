using System;
using UnityEngine;

namespace Snake2048
{
    /// <summary>
    /// [Untuk apa] Wadah data ScriptableObject untuk menyimpan konfigurasi satu level (ukuran papan, posisi ular, hewan, target, rintangan).
    /// [Untuk siapa] Dibaca oleh LevelManager saat memuat level dan dibuat/diedit melalui aset Unity atau Snake2048SceneBuilder.
    /// [Caranya bagaimana] Menyimpan array/field serializable yang bisa diisi lewat Inspector Unity tanpa perlu mengubah kode.
    /// </summary>
    [CreateAssetMenu(menuName = "2048Snake/Level")]
    public class LevelData : ScriptableObject
    {
        public string levelName = "Level 1";
        public Vector2Int size = new Vector2Int(3, 3);
        public float cameraSize = 3.2f;
        public Vector2Int[] snakeStartCells = { new Vector2Int(1, 2), new Vector2Int(1, 1) };
        public Vector2Int snakeStartDir = Vector2Int.down;
        public AnimalSpawn[] animals;
        public int[] goalNumbers;
        public Vector2Int[] blockedCells;
        public CrateSpawn[] crates;
        public Vector2Int[] holes;
        public KeyholeSpawn[] keyholes;
    }

    /// <summary>
    /// [Untuk apa] Struktur data posisi awal dan angka untuk satu tile hewan di LevelData.
    /// [Untuk siapa] Digunakan oleh LevelData, LevelManager (termasuk UndoSnapshot), dan Snake2048SceneBuilder.
    /// [Caranya bagaimana] Menyimpan koordinat sel (cell) dan nilai angka 2048 (number).
    /// </summary>
    [Serializable]
    public struct AnimalSpawn
    {
        public Vector2Int cell;
        public int number;
    }

    /// <summary>
    /// [Untuk apa] Struktur data posisi awal dan angka opsional untuk satu peti (Crate) di LevelData.
    /// [Untuk siapa] Digunakan oleh LevelData, LevelManager, dan Snake2048SceneBuilder.
    /// [Caranya bagaimana] Menyimpan koordinat sel (cell) dan nilai label peti (number).
    /// </summary>
    [Serializable]
    public struct CrateSpawn
    {
        public Vector2Int cell;
        public int number;
    }

    /// <summary>
    /// [Untuk apa] Struktur data posisi awal dan syarat jumlah makan untuk satu gerbang kunci (Keyhole).
    /// [Untuk siapa] Digunakan oleh LevelData, LevelManager, dan Snake2048SceneBuilder.
    /// [Caranya bagaimana] Menyimpan koordinat sel (cell) dan jumlah hewan yang harus dimakan (requiredEaten).
    /// </summary>
    [Serializable]
    public struct KeyholeSpawn
    {
        public Vector2Int cell;
        public int requiredEaten;
    }
}
