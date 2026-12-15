using UnityEngine;

public class ObstacleMover : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float destroyPosition = -15f;

    private void Update()
    {
        // Menghentikan obstacle ketika Game Over.
        if (PlayerController.IsGameOver)
            return;

        // Menggerakkan obstacle ke kiri.
        transform.Translate(
            Vector3.left * moveSpeed * Time.deltaTime,
            Space.World
        );

        // Menghapus obstacle ketika keluar dari layar.
        if (transform.position.x <= destroyPosition)
        {
            Destroy(gameObject);
        }
    }
}
