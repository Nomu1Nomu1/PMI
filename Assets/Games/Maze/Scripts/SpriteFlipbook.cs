using UnityEngine;

[System.Serializable]
public class SpriteClip
{
    public Sprite[] frames;
}

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFlipbook : MonoBehaviour
{
    [SerializeField] private float fps = 14f;
    [SerializeField] private SpriteClip autoPlay; // isi untuk objek yang langsung beranimasi (gem)

    private SpriteRenderer target;
    private SpriteClip clip;
    private float time;
    private bool animate = true;
    private bool loop = true;

    public bool Finished { get; private set; }

    private void Awake() => target = GetComponent<SpriteRenderer>(); // cache sekali

    private void Start()
    {
        if (autoPlay.frames != null && autoPlay.frames.Length > 0) Play(autoPlay);
    }

    public void Play(SpriteClip newClip, bool animate = true, bool loop = true)
    {
        this.animate = animate;
        this.loop = loop;
        if (newClip != clip) { clip = newClip; time = 0f; Finished = false; Apply(); }
        else if (!animate) { time = 0f; Apply(); }   // diam = frame pertama
    }

    private void Update()
    {
        if (clip == null || !animate || Finished) return; // early-out: murah
        time += fps * Time.deltaTime;
        Apply();
    }

    private void Apply()
    {
        var frames = clip.frames;
        if (frames == null || frames.Length == 0) return;
        int i = (int)time;
        if (i >= frames.Length)
        {
            if (loop) { time %= frames.Length; i = (int)time; }
            else { i = frames.Length - 1; Finished = true; }
        }
        target.sprite = frames[i];
    }
}