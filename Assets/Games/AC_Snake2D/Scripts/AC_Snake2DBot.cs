using System.Collections.Generic;
using UnityEngine;

// Ular bot: mencari makanan, menghindari tembok & ular lain, mati jika menabrak badan ular lain.
// Saat mati, badannya berubah jadi makanan.
public class AC_Snake2DBot : MonoBehaviour
{
    public static readonly List<AC_Snake2DBot> All = new List<AC_Snake2DBot>();

    [Header("Gerak")]
    public float speed = 4f;
    public float turnSpeed = 200f;

    [Header("Badan")]
    public float pointSpacing = 0.2f;
    public int pointsPerSegment = 3;
    public int startSegments = 4;
    public int maxSegments = 40;
    public float minTailScale = 0.5f;

    [Header("Aturan")]
    public float arenaHalfSize = 30f;
    public float eatDistance = 0.9f;
    public float hitDistance = 0.6f;
    public float visionRadius = 9f;
    public int skipSegments = 4;

    [Header("Tampilan")]
    public Sprite bodySprite;
    public Color tint = Color.white;

    [HideInInspector] public AC_Snake2DFood food;
    [HideInInspector] public AC_Snake2DBotSpawner spawner;

    public readonly List<Transform> segments = new List<Transform>();
    readonly List<Vector3> history = new List<Vector3>();
    bool alive = true;
    float thinkTimer;
    float wanderTimer;
    float avoidTimer;
    Vector2 desiredDir;

    void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Start()
    {
        pointsPerSegment = Mathf.Max(1, pointsPerSegment);

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.sortingOrder = 500;

        history.Clear();
        int n = (startSegments + 2) * pointsPerSegment + 4;
        for (int k = 0; k < n; k++)
            history.Add(transform.position - transform.right * pointSpacing * k);

        for (int i = 0; i < startSegments; i++) AddSegment();
        UpdateTaper();
        desiredDir = transform.right;
    }

    void Update()
    {
        if (!alive || !AC_Snake2DGameManager.IsPlaying) return;

        avoidTimer -= Time.deltaTime;
        thinkTimer -= Time.deltaTime;
        if (thinkTimer <= 0f)
        {
            thinkTimer = 0.2f;
            Think();
        }

        Steer();
        transform.position += transform.right * speed * Time.deltaTime;

        RecordHistory();
        MoveSegments();
        EatFood();
        CheckHit();
    }

    void Think()
    {
        Vector2 pos = transform.position;
        Vector2 fwd = transform.right;

        // 1. Hindari bahaya di depan (tembok / badan ular).
        if (Danger(pos + fwd * 1.6f))
        {
            Vector2 left = new Vector2(-fwd.y, fwd.x);
            Vector2 right = -left;
            bool dl = Danger(pos + (fwd + left).normalized * 1.6f);
            bool dr = Danger(pos + (fwd + right).normalized * 1.6f);
            if (!dl) desiredDir = left;
            else if (!dr) desiredDir = right;
            else desiredDir = Random.value < 0.5f ? left : right;
            avoidTimer = 0.5f;
            return;
        }
        if (avoidTimer > 0f) return;

        // 2. Dekat tembok: kembali ke tengah.
        float margin = 5f;
        if (Mathf.Abs(pos.x) > arenaHalfSize - margin || Mathf.Abs(pos.y) > arenaHalfSize - margin)
        {
            desiredDir = (-pos).normalized;
            return;
        }

        // 3. Cari makanan terdekat.
        Transform best = null;
        float bestD = visionRadius * visionRadius;
        if (food != null)
        {
            for (int i = 0; i < food.foods.Count; i++)
            {
                float d = ((Vector2)food.foods[i].position - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = food.foods[i]; }
            }
            for (int i = 0; i < food.fruits.Count; i++)
            {
                if (!food.fruits[i].gameObject.activeSelf) continue;
                float d = ((Vector2)food.fruits[i].position - pos).sqrMagnitude * 0.5f; // buah lebih diminati
                if (d < bestD) { bestD = d; best = food.fruits[i]; }
            }
        }

        if (best != null)
        {
            desiredDir = ((Vector2)best.position - pos).normalized;
            return;
        }

        // 4. Tidak ada makanan dekat: berkeliling.
        wanderTimer -= 0.2f;
        if (wanderTimer <= 0f || desiredDir.sqrMagnitude < 0.01f)
        {
            wanderTimer = Random.Range(1.5f, 3.5f);
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            desiredDir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }
    }

    bool Danger(Vector2 p)
    {
        float lim = arenaHalfSize - 1.5f;
        if (Mathf.Abs(p.x) > lim || Mathf.Abs(p.y) > lim) return true;

        float r2 = 1.0f;
        AC_Snake2DHead player = AC_Snake2DHead.Instance;
        if (player != null && Near(player.Segments, p, r2, 0)) return true;

        for (int b = 0; b < All.Count; b++)
        {
            AC_Snake2DBot bot = All[b];
            if (bot == null) continue;
            if (bot == this)
            {
                if (Near(segments, p, r2, skipSegments)) return true;
            }
            else if (Near(bot.segments, p, r2, 0)) return true;
        }
        return false;
    }

    static bool Near(List<Transform> segs, Vector2 p, float r2, int skip)
    {
        for (int i = skip; i < segs.Count; i++)
        {
            if (segs[i] == null) continue;
            if (((Vector2)segs[i].position - p).sqrMagnitude < r2) return true;
        }
        return false;
    }

    void Steer()
    {
        if (desiredDir.sqrMagnitude < 0.0001f) return;
        float target = Mathf.Atan2(desiredDir.y, desiredDir.x) * Mathf.Rad2Deg;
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

    void EatFood()
    {
        if (food == null) return;
        for (int i = 0; i < food.foods.Count; i++)
        {
            if (Vector2.Distance(transform.position, food.foods[i].position) < eatDistance)
            {
                food.Respawn(food.foods[i]);
                Grow(1);
            }
        }
        for (int i = 0; i < food.fruits.Count; i++)
        {
            if (!food.fruits[i].gameObject.activeSelf) continue;
            if (Vector2.Distance(transform.position, food.fruits[i].position) < eatDistance + 0.2f)
            {
                food.EatFruit(food.fruits[i]);
                Grow(Mathf.Max(1, food.fruitGrow));
            }
        }
    }

    void CheckHit()
    {
        Vector2 p = transform.position;

        if (Mathf.Abs(p.x) > arenaHalfSize || Mathf.Abs(p.y) > arenaHalfSize)
        {
            Die();
            return;
        }

        // Menabrak badan sendiri
        if (Near(segments, p, hitDistance * hitDistance, skipSegments)) { Die(); return; }

        // Menabrak badan pemain
        AC_Snake2DHead player = AC_Snake2DHead.Instance;
        if (player != null && Near(player.Segments, p, hitDistance * hitDistance, 0)) { Die(); return; }

        // Menabrak badan bot lain
        for (int b = 0; b < All.Count; b++)
        {
            AC_Snake2DBot bot = All[b];
            if (bot == null || bot == this) continue;
            if (Near(bot.segments, p, hitDistance * hitDistance, 0)) { Die(); return; }
        }
    }

    void Grow(int amount)
    {
        for (int k = 0; k < amount && segments.Count < maxSegments; k++) AddSegment();
        UpdateTaper();
    }

    void AddSegment()
    {
        GameObject go = new GameObject("AC_BotSegment");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = bodySprite;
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
                sr.sortingOrder = 499 - i;
                sr.color = (i % 2 == 0) ? tint : tint * 0.8f;
                sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f);
            }
        }
    }

    void Die()
    {
        if (!alive) return;
        alive = false;

        // Badan berubah menjadi makanan
        if (food != null)
        {
            food.Drop(transform.position, tint);
            for (int i = 0; i < segments.Count; i += 2)
                food.Drop(segments[i].position, tint);
        }

        for (int i = 0; i < segments.Count; i++)
            if (segments[i] != null) Destroy(segments[i].gameObject);
        segments.Clear();

        All.Remove(this);
        if (spawner != null) spawner.OnBotDied();
        Destroy(gameObject);
    }
}