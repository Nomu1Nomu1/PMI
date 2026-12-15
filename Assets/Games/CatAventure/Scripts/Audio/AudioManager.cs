using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Background Music")]
    [SerializeField] private AudioClip backgroundMusic;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip slideSound;
    [SerializeField] private AudioClip pickupSound;
    [SerializeField] private AudioClip collisionSound;

    private AudioSource musicSource;
    private AudioSource sfxSource;

    private void Awake()
    {
        // Membuat AudioManager menjadi instance utama.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Membuat AudioSource untuk musik.
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.volume = 0.5f;

        // Membuat AudioSource untuk efek suara.
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.volume = 1f;
    }

    private void Start()
    {
        PlayBackgroundMusic();
    }

    // Memutar musik latar.
    public void PlayBackgroundMusic()
    {
        if (backgroundMusic == null)
            return;

        musicSource.clip = backgroundMusic;
        musicSource.Play();
    }

    // Memutar suara lompatan.
    public void PlayJump()
    {
        PlaySFX(jumpSound);
    }

    // Memutar suara slide.
    public void PlaySlide()
    {
        PlaySFX(slideSound);
    }

    // Memutar suara mengambil ikan.
    public void PlayPickup()
    {
        PlaySFX(pickupSound);
    }

    // Memutar suara tabrakan.
    public void PlayCollision()
    {
        PlaySFX(collisionSound);
    }

    // Fungsi umum untuk memutar efek suara.
    private void PlaySFX(AudioClip clip)
    {
        if (clip != null)
            sfxSource.PlayOneShot(clip);
    }
}
