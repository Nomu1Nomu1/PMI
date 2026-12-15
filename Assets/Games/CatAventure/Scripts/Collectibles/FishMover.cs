using UnityEngine;

public class FishMover : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float destroyPosition = -15f;

    private void Update()
    {
        // Menghentikan ikan ketika permainan berakhir.
        if (PlayerController.IsGameOver)
            return;

        // Menggerakkan ikan ke kiri.
        transform.Translate(
            Vector3.left * moveSpeed * Time.deltaTime,
            Space.World
        );

        // Menghapus ikan ketika keluar dari layar.
        if (transform.position.x <= destroyPosition)
        {
            Destroy(gameObject);
        }
    }
}
