using TMPro;
using UnityEngine;

namespace Snake2048
{
    public class CrateTile : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        private Vector3 targetPos;
        private bool moving;

        public int Number { get; private set; }
        public Vector2Int Cell { get; private set; }

        public void Init(Vector2Int cell, int number, Vector3 worldPos)
        {
            Cell = cell;
            Number = number;
            if (label != null) label.text = number > 0 ? number.ToString() : string.Empty;
            transform.position = worldPos;
            targetPos = worldPos;
        }

        public void MoveTo(Vector2Int newCell, Vector3 worldPos)
        {
            Cell = newCell;
            targetPos = worldPos;
            moving = true;
        }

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
