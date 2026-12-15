using UnityEngine;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerController : MonoBehaviour
{
    public static bool IsGameOver { get; private set; }

    [Header("Jump Settings")]
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private float gravity = 20f;
    [SerializeField] private int maxJumpCount = 2;

    [Header("Slide Settings")]
    [SerializeField] private float slideDuration = 0.7f;
    [SerializeField] private float slideOffset = -0.2f;

    [Header("Collision Settings")]
    [SerializeField] private Vector2 collisionSize =
        new Vector2(1.0f, 0.7f);

    [SerializeField] private Vector2 collisionOffset =
        new Vector2(0f, -0.05f);

    [SerializeField] private float birdCollisionScale = 0.85f;

    [Header("Trampoline Settings")]
    [SerializeField] private float trampolineBounceForce = 14f;
    [SerializeField] private float landingTolerance = 0.08f;

    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private Vector3 originalPosition;
    private float verticalVelocity;
    private float slideTimer;
    private float previousPlayerBottom;

    private int jumpCount;
    private bool isGrounded;
    private bool isSliding;
    private bool isGameOver;

    private void Awake()
    {
        Time.timeScale = 1f;
        IsGameOver = false;

        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        originalPosition = transform.position;

        isGrounded = true;
        isSliding = false;
        isGameOver = false;

        spriteRenderer.enabled = true;
        animator.enabled = true;

        animator.SetBool("IsGrounded", true);
        animator.SetBool("IsSliding", false);
        animator.Play("Run", 0, 0f);
    }

    private void Update()
    {
        if (isGameOver)
            return;

        previousPlayerBottom = GetPlayerBounds().min.y;

        HandleJumpInput();
        HandleSlideInput();
        UpdateMovement();
        UpdateSlide();

        CheckObstacleCollision();

        if (isGameOver)
            return;

        CheckFishCollection();
    }

    // Membuat area collision Player.
    private Bounds GetPlayerBounds()
    {
        Vector3 center = spriteRenderer.bounds.center;

        center += new Vector3(
            collisionOffset.x,
            collisionOffset.y,
            0f
        );

        return new Bounds(
            center,
            new Vector3(
                collisionSize.x,
                collisionSize.y,
                0.1f
            )
        );
    }

    // Mengatur Jump dan Double Jump.
    private void HandleJumpInput()
    {
        bool jumpPressed =
            Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.W) ||
            Input.GetKeyDown(KeyCode.UpArrow);

        if (!jumpPressed || jumpCount >= maxJumpCount)
            return;

        if (isSliding)
            StopSlide();

        jumpCount++;
        isGrounded = false;

        AudioManager.Instance?.PlayJump();

        animator.SetBool("IsGrounded", false);
        animator.Play("Jump", 0, 0f);

        verticalVelocity = jumpForce;
    }

    // Mengatur gravitasi dan pendaratan.
    private void UpdateMovement()
    {
        if (isGrounded)
            return;

        verticalVelocity -= gravity * Time.deltaTime;

        float nextY = transform.position.y +
            verticalVelocity * Time.deltaTime;

        if (nextY <= originalPosition.y)
        {
            nextY = originalPosition.y;
            verticalVelocity = 0f;

            isGrounded = true;
            jumpCount = 0;

            animator.SetBool("IsGrounded", true);
        }

        transform.position = new Vector3(
            originalPosition.x,
            nextY,
            originalPosition.z
        );
    }

    // Mengatur input Slide.
    private void HandleSlideInput()
    {
        bool slidePressed =
            Input.GetKeyDown(KeyCode.S) ||
            Input.GetKeyDown(KeyCode.DownArrow);

        if (!slidePressed || !isGrounded || isSliding)
            return;

        isSliding = true;
        slideTimer = slideDuration;

        AudioManager.Instance?.PlaySlide();

        transform.position = originalPosition +
            new Vector3(0f, slideOffset, 0f);

        animator.SetBool("IsSliding", true);
    }

    // Menghitung durasi Slide.
    private void UpdateSlide()
    {
        if (!isSliding)
            return;

        slideTimer -= Time.deltaTime;

        if (slideTimer <= 0f)
            StopSlide();
    }

    // Mengembalikan Player ke posisi awal.
    private void StopSlide()
    {
        isSliding = false;

        transform.position = originalPosition;

        animator.SetBool("IsSliding", false);
    }

    // Mendeteksi tabrakan dengan obstacle.
    private void CheckObstacleCollision()
    {
        Bounds playerBounds = GetPlayerBounds();

        // Deteksi batu dan batang.
        GameObject[] obstacles =
            GameObject.FindGameObjectsWithTag("Obstacle");

        foreach (GameObject obstacle in obstacles)
        {
            SpriteRenderer obstacleRenderer =
                obstacle.GetComponent<SpriteRenderer>();

            if (obstacleRenderer == null)
                continue;

            if (playerBounds.Intersects(obstacleRenderer.bounds))
            {
                TriggerGameOver();
                return;
            }
        }

        // Deteksi burung.
        GameObject[] birds =
            GameObject.FindGameObjectsWithTag("Bird");

        foreach (GameObject bird in birds)
        {
            SpriteRenderer birdRenderer =
                bird.GetComponent<SpriteRenderer>();

            if (birdRenderer == null)
                continue;

            Bounds birdBounds = birdRenderer.bounds;

            birdBounds.size = new Vector3(
                birdBounds.size.x * birdCollisionScale,
                birdBounds.size.y * birdCollisionScale,
                0.1f
            );

            if (playerBounds.Intersects(birdBounds))
            {
                TriggerGameOver();
                return;
            }
        }

        // Deteksi trampolin.
        GameObject[] trampolines =
            GameObject.FindGameObjectsWithTag("Trampoline");

        foreach (GameObject trampoline in trampolines)
        {
            SpriteRenderer trampolineRenderer =
                trampoline.GetComponent<SpriteRenderer>();

            if (trampolineRenderer == null)
                continue;

            Bounds trampolineBounds =
                trampolineRenderer.bounds;

            if (!playerBounds.Intersects(trampolineBounds))
                continue;

            bool isFalling = verticalVelocity < 0f;

            bool landedFromAbove =
                previousPlayerBottom >=
                trampolineBounds.max.y - landingTolerance;

            if (isFalling && landedFromAbove)
            {
                BounceFromTrampoline(trampolineBounds);
            }
            else
            {
                TriggerGameOver();
            }

            return;
        }
    }

    // Membuat Player memantul dari trampolin.
    private void BounceFromTrampoline(Bounds trampolineBounds)
    {
        Bounds playerBounds = GetPlayerBounds();

        float correction =
            trampolineBounds.max.y - playerBounds.min.y;

        transform.position += new Vector3(
            0f,
            correction,
            0f
        );

        verticalVelocity = trampolineBounceForce;

        isGrounded = false;
        isSliding = false;
        jumpCount = 0;

        animator.SetBool("IsGrounded", false);
        animator.SetBool("IsSliding", false);
        animator.Play("Jump", 0, 0f);

        AudioManager.Instance?.PlayJump();

        Debug.Log("PLAYER MEMANTUL DARI TRAMPOLIN");
    }

    // Mendeteksi pengumpulan ikan.
    private void CheckFishCollection()
    {
        GameObject[] fishes =
            GameObject.FindGameObjectsWithTag("Fish");

        Bounds playerBounds = GetPlayerBounds();

        foreach (GameObject fish in fishes)
        {
            if (fish == null)
                continue;

            SpriteRenderer fishRenderer =
                fish.GetComponent<SpriteRenderer>();

            if (fishRenderer == null)
                continue;

            if (playerBounds.Intersects(fishRenderer.bounds))
            {
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.AddFishPoint();
                }

                AudioManager.Instance?.PlayPickup();

                Destroy(fish);

                Debug.Log("IKAN BERHASIL DIKUMPULKAN");
            }
        }
    }

    // Menghentikan permainan dan menampilkan Game Over.
    private void TriggerGameOver()
    {
        if (isGameOver)
            return;

        isGameOver = true;
        IsGameOver = true;

        Debug.Log("GAME OVER - PLAYER MENABRAK OBSTACLE");

        AudioManager.Instance?.PlayCollision();

        // Tampilkan panel Game Over.
        if (PauseManager.Instance != null)
        {
            PauseManager.Instance.ShowGameOver();
        }
        else
        {
            Time.timeScale = 0f;
        }
    }
}
