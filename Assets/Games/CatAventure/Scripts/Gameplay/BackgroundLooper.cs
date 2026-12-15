using UnityEngine;

public class BackgroundLooper : MonoBehaviour
{
    [Header("Background References")]
    [SerializeField] private Transform backgroundA;
    [SerializeField] private Transform backgroundB;

    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 2f;

    private Camera mainCamera;
    private float backgroundWidth;

    private void Start()
    {
        mainCamera = Camera.main;

        if (backgroundA == null || backgroundB == null)
        {
            Debug.LogError("Background belum dihubungkan.");
            enabled = false;
            return;
        }

        SpriteRenderer spriteRenderer =
            backgroundA.GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
        {
            Debug.LogError("Background membutuhkan Sprite Renderer.");
            enabled = false;
            return;
        }

        backgroundWidth = spriteRenderer.bounds.size.x;

        // Tempatkan background kedua tepat di sebelah background pertama.
        backgroundB.position = new Vector3(
            backgroundA.position.x + backgroundWidth,
            backgroundA.position.y,
            backgroundA.position.z
        );
    }

    private void Update()
    {
        MoveBackground(backgroundA);
        MoveBackground(backgroundB);

        RepositionBackground();
    }

    private void MoveBackground(Transform background)
    {
        background.position += Vector3.left *
            moveSpeed * Time.deltaTime;
    }

    private void RepositionBackground()
    {
        float cameraLeft = mainCamera.ScreenToWorldPoint(
            new Vector3(
                0f,
                Screen.height / 2f,
                -mainCamera.transform.position.z
            )
        ).x;

        if (backgroundA.GetComponent<SpriteRenderer>()
            .bounds.max.x <= cameraLeft)
        {
            backgroundA.position = new Vector3(
                backgroundB.GetComponent<SpriteRenderer>().bounds.max.x
                    + backgroundWidth / 2f,
                backgroundA.position.y,
                backgroundA.position.z
            );
        }

        if (backgroundB.GetComponent<SpriteRenderer>()
            .bounds.max.x <= cameraLeft)
        {
            backgroundB.position = new Vector3(
                backgroundA.GetComponent<SpriteRenderer>().bounds.max.x
                    + backgroundWidth / 2f,
                backgroundB.position.y,
                backgroundB.position.z
            );
        }
    }
}
