using System.Collections.Generic;
using UnityEngine;

// Kepala ular 2D: menghadap mouse, badan mengikuti jejak kepala, memanjang saat makan.
// Tanpa Tag/Collider/Physics sehingga aman digabung dengan game lain.
public class AC_Snake2DHead : MonoBehaviour
{
    [Header("Gerak")]
    public float speed = 5f;
    public float turnSpeed = 250f;

    [Header("Badan")]
    public float pointSpacing = 0.2f;
    public int pointsPerSegment = 3;
    public int startSegments = 4;
    public float minTailScale = 0.5f;
    public Color[] segmentColors =
    {
        new Color(0.20f, 0.85f, 0.30f),
        new Color(0.12f, 0.62f, 0.22f)
    };

    [Header("Aturan")]
    public float arenaHalfSize = 30f;
    public float eatDistance = 0.9f;
    public float selfHitDistance = 0.5f;
    public int skipSegments = 4;

    [Header("Referensi")]
    public Sprite segmentSprite;
    [Header("Ikon sendiri (opsional, boleh dikosongkan)")]
    public Sprite headSprite;   // gambar kepala, hadap KANAN
    public Sprite bodySprite;   // gambar ruas badan
    public bool showEyes = true;
    public AC_Snake2DFood food;
    public AC_Snake2DGameManager gameManager;
    public float botHitDistance = 0.6f;

    public static AC_Snake2DHead Instance;
    public List<Transform> Segments { get { return segments; } }

    readonly List<Transform> segments = new List<Transform>();
    readonly List<Vector3> history = new List<Vector3>();
    bool alive = true;
    Camera cam;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        cam = Camera.main;
        pointsPerSegment = Mathf.Max(1, pointsPerSegment);

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (segmentSprite == null && sr != null) segmentSprite = sr.sprite;
        if (sr != null) sr.sortingOrder = 1000;
        if (sr != null && headSprite != null)
        {
            sr.sprite = headSprite;
            sr.color = Color.white;
        }

        if (showEyes && headSprite == null) BuildEyes();

        history.Clear();
        int n = (startSegments + 2) * pointsPerSegment + 4;
        for (int k = 0; k < n; k++)
            history.Add(transform.position - transform.right * pointSpacing * k);

        for (int i = 0; i < startSegments; i++) AddSegment();
        UpdateTaper();
    }

    void Update()
    {
        if (!alive || !AC_Snake2DGameManager.IsPlaying) return;

        TurnToMouse();
        transform.position += transform.right * speed * Time.deltaTime;

        RecordHistory();
        MoveSegments();
        CheckFood();
        CheckDeath();
    }

    void TurnToMouse()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Vector3 sp = AC_Snake2DInput.MousePosition();
        sp.z = Mathf.Abs(cam.transform.position.z);
        Vector3 world = cam.ScreenToWorldPoint(sp);

        Vector2 dir = (Vector2)(world - transform.position);
        if (dir.sqrMagnitude < 0.0001f) return;

        float target = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        float current = transform.eulerAngles.z;
        float next = Mathf.MoveTowardsAngle(current, target, turnSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Euler(0f, 0f, next);
    }

    void RecordHistory()
    {
        while (Vector3.Distance(transform.position, history[0]) >= pointSpacing)
        {
            Vector3 dir = (transform.position - history[0]).normalized;
            history.Insert(0, history[0] + dir * pointSpacing);
        }

        int max = (segments.Count + 2) * pointsPerSegment + 4;
        while (history.Count > max) history.RemoveAt(history.Count - 1);
    }

    void MoveSegments()
    {
        float frac = Mathf.Clamp01(Vector3.Distance(transform.position, history[0]) / pointSpacing);
        for (int i = 0; i < segments.Count; i++)
        {
            int idx = (i + 1) * pointsPerSegment;
            Vector3 p;
            if (idx >= history.Count) p = history[history.Count - 1];
            else p = Vector3.Lerp(history[idx], history[idx - 1], frac);
            segments[i].position = p;
        }
    }

    void CheckFood()
    {
        if (food == null) return;
        List<Transform> list = food.foods;
        for (int i = 0; i < list.Count; i++)
        {
            if (Vector2.Distance(transform.position, list[i].position) < eatDistance)
            {
                food.Respawn(list[i]);
                Grow(1);
            }
        }

        List<Transform> fr = food.fruits;
        for (int i = 0; i < fr.Count; i++)
        {
            if (!fr[i].gameObject.activeSelf) continue;
            if (Vector2.Distance(transform.position, fr[i].position) < eatDistance + 0.2f)
            {
                food.EatFruit(fr[i]);
                Grow(Mathf.Max(1, food.fruitGrow));
            }
        }
    }

    void CheckDeath()
    {
        Vector3 p = transform.position;
        if (Mathf.Abs(p.x) > arenaHalfSize || Mathf.Abs(p.y) > arenaHalfSize)
        {
            Die();
            return;
        }

        for (int i = skipSegments; i < segments.Count; i++)
        {
            if (Vector2.Distance(p, segments[i].position) < selfHitDistance)
            {
                Die();
                return;
            }
        }

        // Menabrak badan bot
        for (int b = 0; b < AC_Snake2DBot.All.Count; b++)
        {
            AC_Snake2DBot bot = AC_Snake2DBot.All[b];
            if (bot == null) continue;
            List<Transform> sg = bot.segments;
            for (int j = 0; j < sg.Count; j++)
            {
                if (sg[j] != null && Vector2.Distance(p, sg[j].position) < botHitDistance)
                {
                    Die();
                    return;
                }
            }
        }
    }

    void Grow(int amount)
    {
        for (int k = 0; k < amount; k++) AddSegment();
        UpdateTaper();
        if (gameManager != null) gameManager.AddScore(amount);
    }

    void AddSegment()
    {
        GameObject go = new GameObject("AC_Segment");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = bodySprite != null ? bodySprite : segmentSprite;

        Vector3 pos = segments.Count > 0 ? segments[segments.Count - 1].position : transform.position;
        go.transform.position = pos;
        segments.Add(go.transform);
    }

    void UpdateTaper()
    {
        int count = segments.Count;
        for (int i = 0; i < count; i++)
        {
            float t = count <= 1 ? 0f : i / (float)(count - 1);
            float s = Mathf.Lerp(0.9f, minTailScale, t);
            segments[i].localScale = new Vector3(s, s, 1f);

            SpriteRenderer sr = segments[i].GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingOrder = 999 - i;
                if (bodySprite == null && segmentColors != null && segmentColors.Length > 0)
                    sr.color = segmentColors[i % segmentColors.Length];
            }
        }
    }

    void BuildEyes()
    {
        if (segmentSprite == null) return;
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject eye = new GameObject("Eye");
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = new Vector3(0.18f, 0.22f * side, 0f);
            eye.transform.localScale = new Vector3(0.38f, 0.38f, 1f);
            SpriteRenderer er = eye.AddComponent<SpriteRenderer>();
            er.sprite = segmentSprite;
            er.color = Color.white;
            er.sortingOrder = 1001;

            GameObject pupil = new GameObject("Pupil");
            pupil.transform.SetParent(eye.transform, false);
            pupil.transform.localPosition = new Vector3(0.18f, 0f, 0f);
            pupil.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            SpriteRenderer pr = pupil.AddComponent<SpriteRenderer>();
            pr.sprite = segmentSprite;
            pr.color = Color.black;
            pr.sortingOrder = 1002;
        }
    }

    void Die()
    {
        if (!alive) return;
        alive = false;
        if (gameManager != null) gameManager.GameOver();
    }
}
