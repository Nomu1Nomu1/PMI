using System.Collections.Generic;
using UnityEngine;

// Makanan berupa bulatan warna-warni yang muncul acak di arena.
public class AC_Snake2DFood : MonoBehaviour
{
    public int foodCount = 60;
    public float arenaHalfSize = 30f;
    public float foodScale = 0.4f;
    public Sprite foodSprite;   // ganti dengan ikon makanan sendiri
    public bool tintFood = true; // matikan kalau ikon sudah berwarna
    public Color[] colors =
    {
        new Color(1f, 0.35f, 0.35f),
        new Color(1f, 0.85f, 0.2f),
        new Color(0.4f, 0.8f, 1f),
        new Color(0.9f, 0.5f, 1f),
        new Color(1f, 0.6f, 0.2f)
    };

    [Header("Buah (opsional) - makan 1 buah = badan bertambah beberapa ruas")]
    public Sprite[] fruitSprites;     // isi dengan apel, beri, bintang, jeruk
    public int fruitCount = 6;
    public float fruitScale = 0.7f;
    public int fruitGrow = 2;         // tambahan panjang per buah (titik = 1)
    public float fruitLifeMin = 6f;   // lama buah terlihat (detik)
    public float fruitLifeMax = 12f;
    public float fruitHiddenMin = 1f; // lama buah menghilang sebelum muncul lagi
    public float fruitHiddenMax = 5f;
    public float blinkTime = 2f;      // buah berkedip sebelum hilang

    [HideInInspector] public List<Transform> foods = new List<Transform>();
    [HideInInspector] public List<Transform> fruits = new List<Transform>();
    readonly List<float> fruitTimers = new List<float>();

    void Awake()
    {
        for (int i = 0; i < foodCount; i++)
        {
            GameObject go = new GameObject("AC_Food");
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = foodSprite;
            sr.sortingOrder = 10;
            go.transform.localScale = new Vector3(foodScale, foodScale, 1f);
            foods.Add(go.transform);
            Respawn(go.transform);
        }

        if (fruitSprites != null && fruitSprites.Length > 0)
        {
            for (int i = 0; i < fruitCount; i++)
            {
                GameObject go = new GameObject("AC_Fruit");
                go.transform.SetParent(transform, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 11;
                go.transform.localScale = new Vector3(fruitScale, fruitScale, 1f);
                fruits.Add(go.transform);
                fruitTimers.Add(0f);
                RespawnFruit(go.transform);
            }
        }
    }

    void Update()
    {
        if (!AC_Snake2DGameManager.IsPlaying) return;

        for (int i = 0; i < foods.Count; i++)
        {
            float s = foodScale * (1f + 0.15f * Mathf.Sin(Time.time * 5f + i));
            foods[i].localScale = new Vector3(s, s, 1f);
        }

        for (int i = 0; i < fruits.Count; i++)
        {
            Transform f = fruits[i];
            fruitTimers[i] -= Time.deltaTime;

            if (f.gameObject.activeSelf)
            {
                float sc = fruitScale * (1f + 0.1f * Mathf.Sin(Time.time * 4f + i));
                f.localScale = new Vector3(sc, sc, 1f);

                SpriteRenderer sr = f.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    float a = 1f;
                    if (fruitTimers[i] < blinkTime) a = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.time * 10f));
                    sr.color = new Color(1f, 1f, 1f, a);
                }

                if (fruitTimers[i] <= 0f) Hide(i);
            }
            else if (fruitTimers[i] <= 0f)
            {
                RespawnFruit(f);
            }
        }
    }

    void Hide(int i)
    {
        fruits[i].gameObject.SetActive(false);
        fruitTimers[i] = Random.Range(fruitHiddenMin, fruitHiddenMax);
    }

    // Dipanggil ular saat buah dimakan: buah hilang dulu, muncul lagi nanti di tempat acak.
    public void EatFruit(Transform f)
    {
        int i = fruits.IndexOf(f);
        if (i >= 0) Hide(i);
    }

    public void Respawn(Transform f)
    {
        float r = arenaHalfSize - 1f;
        f.position = new Vector3(Random.Range(-r, r), Random.Range(-r, r), 0f);
        SpriteRenderer sr = f.GetComponent<SpriteRenderer>();
        if (sr != null && tintFood && colors != null && colors.Length > 0)
            sr.color = colors[Random.Range(0, colors.Length)];
    }

    // Dipanggil saat bot mati: pindahkan satu makanan ke lokasi badan bot.
    public void Drop(Vector3 pos, Color c)
    {
        if (foods.Count == 0) return;
        Transform f = foods[Random.Range(0, foods.Count)];
        float r = arenaHalfSize - 0.5f;
        f.position = new Vector3(Mathf.Clamp(pos.x + Random.Range(-0.3f, 0.3f), -r, r),
                                 Mathf.Clamp(pos.y + Random.Range(-0.3f, 0.3f), -r, r), 0f);
        SpriteRenderer sr = f.GetComponent<SpriteRenderer>();
        if (sr != null && tintFood) sr.color = c;
    }

    public void RespawnFruit(Transform f)
    {
        float r = arenaHalfSize - 1f;
        f.position = new Vector3(Random.Range(-r, r), Random.Range(-r, r), 0f);
        int idx = fruits.IndexOf(f);
        if (idx >= 0 && idx < fruitTimers.Count) fruitTimers[idx] = Random.Range(fruitLifeMin, fruitLifeMax);
        f.gameObject.SetActive(true);
        SpriteRenderer sr = f.GetComponent<SpriteRenderer>();
        if (sr != null && fruitSprites != null && fruitSprites.Length > 0)
        {
            sr.sprite = fruitSprites[Random.Range(0, fruitSprites.Length)];
            sr.color = Color.white;
        }
    }
}