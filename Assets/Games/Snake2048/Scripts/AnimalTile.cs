using TMPro;
using UnityEngine;

namespace Snake2048
{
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

        private void Awake()
        {
            baseScale = transform.localScale;
        }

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

        public void SlideTo(Vector2Int newCell, Vector3 worldPos)
        {
            Cell = newCell;
            targetWorldPos = worldPos;
            isSliding = true;
        }

        public void Upgrade(int newNumber, Sprite newSprite)
        {
            Number = newNumber;
            spriteRenderer.sprite = newSprite;
            label.text = newNumber.ToString();
            popTimer = 0.18f;
        }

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
