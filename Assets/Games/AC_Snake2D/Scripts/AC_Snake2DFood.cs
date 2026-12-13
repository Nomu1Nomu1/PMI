using System.Collections.Generic;
using UnityEngine;

// Makanan berupa bulatan warna-warni yang muncul acak di arena.
public class AC_Snake2DFood : MonoBehaviour
{
    public int foodCount = 60;
    public float arenaHalfSize = 30f;
    public float foodScale = 0.4f;
    public Sprite foodSprite;
    public Color[] colors =
    {
        new Color(1f, 0.35f, 0.35f),
        new Color(1f, 0.85f, 0.2f),
        new Color(0.4f, 0.8f, 1f),
        new Color(0.9f, 0.5f, 1f),
        new Color(1f, 0.6f, 0.2f)
    };

    [HideInInspector] public List<Transform> foods = new List<Transform>();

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
    }

    void Update()
    {
        for (int i = 0; i < foods.Count; i++)
        {
            float s = foodScale * (1f + 0.15f * Mathf.Sin(Time.time * 5f + i));
            foods[i].localScale = new Vector3(s, s, 1f);
        }
    }

    public void Respawn(Transform f)
    {
        float r = arenaHalfSize - 1f;
        f.position = new Vector3(Random.Range(-r, r), Random.Range(-r, r), 0f);
        SpriteRenderer sr = f.GetComponent<SpriteRenderer>();
        if (sr != null && colors != null && colors.Length > 0)
            sr.color = colors[Random.Range(0, colors.Length)];
    }
}
