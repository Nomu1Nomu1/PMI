using UnityEngine;

// Menjaga jumlah bot tetap konstan: setiap bot mati, muncul bot baru.
public class AC_Snake2DBotSpawner : MonoBehaviour
{
    public int botCount = 10;
    public float respawnDelay = 1.5f;
    public float arenaHalfSize = 30f;
    public float minSpawnDistance = 12f;

    [Header("Referensi")]
    public AC_Snake2DFood food;
    public Sprite circleSprite;       // dipakai jika tidak ada ikon bot
    public Sprite[] headSprites;      // variasi kepala bot (boleh kosong)
    public Sprite[] bodySprites;      // variasi badan bot, urutan sama dengan kepala

    int variant;

    void Start()
    {
        AC_Snake2DBot.All.Clear();
        for (int i = 0; i < botCount; i++) SpawnBot();
    }

    public void OnBotDied()
    {
        Invoke("SpawnBot", respawnDelay);
    }

    void SpawnBot()
    {
        Sprite fallback = circleSprite != null ? circleSprite : (food != null ? food.foodSprite : null);
        bool useIcons = headSprites != null && bodySprites != null
                        && headSprites.Length > 0 && bodySprites.Length >= headSprites.Length;

        Vector3 pos = Vector3.zero;
        float r = arenaHalfSize - 6f;
        for (int t = 0; t < 30; t++)
        {
            pos = new Vector3(Random.Range(-r, r), Random.Range(-r, r), 0f);
            AC_Snake2DHead player = AC_Snake2DHead.Instance;
            if (player == null || Vector2.Distance(pos, player.transform.position) > minSpawnDistance) break;
        }

        GameObject go = new GameObject("AC_Bot");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        AC_Snake2DBot bot = go.AddComponent<AC_Snake2DBot>();
        bot.food = food;
        bot.spawner = this;
        bot.arenaHalfSize = arenaHalfSize;

        if (useIcons)
        {
            int v = variant % headSprites.Length;
            variant++;
            sr.sprite = headSprites[v];
            sr.color = Color.white;
            bot.bodySprite = bodySprites[v];
            bot.tint = Color.white;
        }
        else
        {
            Color c = Color.HSVToRGB(Random.value, 0.65f, 0.95f);
            sr.sprite = fallback;
            sr.color = c;
            bot.bodySprite = fallback;
            bot.tint = c;
        }
    }
}