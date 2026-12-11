using TMPro;
using UnityEngine;

namespace Snake2048
{
    public class KeyholeTile : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        public int RequiredEaten { get; private set; }
        public Vector2Int Cell { get; private set; }

        public void Init(Vector2Int cell, int requiredEaten)
        {
            Cell = cell;
            RequiredEaten = requiredEaten;
            UpdateProgress(0);
        }

        public void UpdateProgress(int currentEaten)
        {
            if (label != null)
                label.text = $"{Mathf.Min(currentEaten, RequiredEaten)}/{RequiredEaten}";
        }
    }
}
