using System;
using UnityEngine;

namespace Snake2048
{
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

    [Serializable]
    public struct AnimalSpawn
    {
        public Vector2Int cell;
        public int number;
    }

    [Serializable]
    public struct CrateSpawn
    {
        public Vector2Int cell;
        public int number;
    }

    [Serializable]
    public struct KeyholeSpawn
    {
        public Vector2Int cell;
        public int requiredEaten;
    }
}
