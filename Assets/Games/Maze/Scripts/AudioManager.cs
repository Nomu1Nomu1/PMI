using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Klip")]
    [SerializeField] private AudioClip music;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip loseClip;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.4f; // musik lebih pelan dari efek
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

    private AudioSource musicSource;
    private AudioSource sfxSource;

    private void Awake()
    {
        Instance = this;

        musicSource = CreateSource(loop: true);
        musicSource.clip = music;
        musicSource.volume = musicVolume;

        sfxSource = CreateSource(loop: false);
    }

    private void Start()
    {
        if (music != null) musicSource.Play();
    }

    // dua AudioSource dibuat lewat kode: tidak perlu diatur manual di Inspector
    private AudioSource CreateSource(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f; // 0 = suara 2D: volume tidak berubah menurut jarak ke kamera
        return s;
    }

    // PlayOneShot: beberapa suara bisa menumpuk tanpa saling memotong
    public void PlaySfx(AudioClip clip)
    {
        if (clip != null) sfxSource.PlayOneShot(clip, sfxVolume);
    }

    public void SetMusicPaused(bool paused)
    {
        if (paused) musicSource.Pause();
        else musicSource.UnPause();
    }

    // game selesai: hentikan musik, lalu mainkan suara menang atau kalah
    public void PlayEnd(bool won)
    {
        musicSource.Stop();
        PlaySfx(won ? winClip : loseClip);
    }
}