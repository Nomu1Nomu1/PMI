using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

// Membangun scene game ular 2D otomatis. Menu: AC Snake2D > Buat Scene Game
public static class AC_Snake2DSetup
{
    // Lokasi folder game dicari otomatis dari posisi script, jadi bebas ditaruh di mana saja.
    static string Root
    {
        get
        {
            string[] g = AssetDatabase.FindAssets("AC_Snake2DHead t:MonoScript");
            if (g.Length > 0)
            {
                string dir = Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(g[0])).Replace('\\', '/');
                if (dir.EndsWith("/Scripts")) dir = dir.Substring(0, dir.Length - "/Scripts".Length);
                return dir;
            }
            return "Assets/AC_Snake2D";
        }
    }
    static string SceneDir { get { return Root + "/Scenes"; } }
    static string SpriteDir { get { return Root + "/Art"; } }
    static string ScenePath { get { return SceneDir + "/AC_Snake2D.unity"; } }
    const float ArenaHalf = 30f;

    [InitializeOnLoadMethod]
    static void OfferOnImport()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ScenePath)) return;
            if (!File.Exists(Root + "/Scripts/AC_Snake2DHead.cs")) return;

            string key = "AC_Snake2D_Offered_" + Application.dataPath;
            if (EditorPrefs.GetBool(key, false)) return;
            EditorPrefs.SetBool(key, true);

            if (EditorUtility.DisplayDialog("AC Snake2D",
                "Package game ular 2D sudah masuk.\nBuat scene game sekarang?\n(Bisa juga nanti lewat menu AC Snake2D > Buat Scene Game)",
                "Buat sekarang", "Nanti"))
            {
                Build();
            }
        };
    }

    [MenuItem("AC Snake2D/Buat Scene Game")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory(SceneDir);
        Directory.CreateDirectory(SpriteDir);

        Sprite circle = MakeSprite(SpriteDir + "/AC_Circle.png", 128, true);
        Sprite square = MakeSprite(SpriteDir + "/AC_Square.png", 4, false);

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Kamera
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 8f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
        camGo.AddComponent<AudioListener>();
        AC_Snake2DCamera camScript = camGo.AddComponent<AC_Snake2DCamera>();

        // Arena
        MakeSquare("AC_ArenaBorder", square, new Color(0.85f, 0.2f, 0.2f), ArenaHalf * 2f + 1f, -11);
        MakeSquare("AC_ArenaFloor", square, new Color(0.10f, 0.13f, 0.20f), ArenaHalf * 2f, -10);

        // Game manager + UI
        GameObject gmGo = new GameObject("AC_Snake2DGameManager");
        AC_Snake2DGameManager gm = gmGo.AddComponent<AC_Snake2DGameManager>();
        BuildUI(gm);

        // Makanan
        GameObject foodGo = new GameObject("AC_Snake2DFood");
        AC_Snake2DFood food = foodGo.AddComponent<AC_Snake2DFood>();
        food.foodSprite = circle;
        food.arenaHalfSize = ArenaHalf;

        // Ular
        GameObject headGo = new GameObject("AC_Snake2DHead");
        SpriteRenderer hsr = headGo.AddComponent<SpriteRenderer>();
        hsr.sprite = circle;
        hsr.color = new Color(0.30f, 0.95f, 0.40f);
        hsr.sortingOrder = 1000;
        AC_Snake2DHead head = headGo.AddComponent<AC_Snake2DHead>();
        head.segmentSprite = circle;
        head.food = food;
        head.gameManager = gm;
        head.arenaHalfSize = ArenaHalf;

        camScript.target = headGo.transform;

        CreateBotSpawner(food, circle);
        BuildMenus(gm, GameObject.Find("AC_Canvas").transform);

        // EventSystem
        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            InputSystemUIInputModule module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        AddToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("AC Snake2D",
            "Scene siap: " + ScenePath + "\nTekan tombol Play. Gerakkan mouse untuk mengarahkan ular.", "OK");
    }

    [MenuItem("AC Snake2D/Tambah Bot ke Scene Ini")]
    public static void AddBotsToScene()
    {
        AC_Snake2DFood food = Object.FindObjectOfType<AC_Snake2DFood>();
        if (food == null)
        {
            EditorUtility.DisplayDialog("AC Snake2D", "Scene ini belum punya AC_Snake2DFood. Buka scene game ular dulu.", "OK");
            return;
        }
        if (Object.FindObjectOfType<AC_Snake2DBotSpawner>() != null)
        {
            EditorUtility.DisplayDialog("AC Snake2D", "Spawner bot sudah ada di scene ini.", "OK");
            return;
        }
        CreateBotSpawner(food, food.foodSprite);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("AC Snake2D", "Spawner bot ditambahkan. Tekan Ctrl+S untuk menyimpan, lalu Play.", "OK");
    }

    static void CreateBotSpawner(AC_Snake2DFood food, Sprite circle)
    {
        GameObject go = new GameObject("AC_Snake2DBotSpawner");
        AC_Snake2DBotSpawner sp = go.AddComponent<AC_Snake2DBotSpawner>();
        sp.food = food;
        sp.circleSprite = circle;
        sp.arenaHalfSize = ArenaHalf;

        string[] names = { "Biru", "Kuning", "Ungu" };
        List<Sprite> heads = new List<Sprite>();
        List<Sprite> bodies = new List<Sprite>();
        foreach (string n in names)
        {
            Sprite h = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "/AC_SnakeHead_" + n + ".png");
            Sprite b = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "/AC_SnakeBody_" + n + ".png");
            if (h != null && b != null) { heads.Add(h); bodies.Add(b); }
        }
        sp.headSprites = heads.ToArray();
        sp.bodySprites = bodies.ToArray();
    }

    [MenuItem("AC Snake2D/Tambah Menu Play dan Pause ke Scene Ini")]
    public static void AddMenusToScene()
    {
        AC_Snake2DGameManager gm = Object.FindObjectOfType<AC_Snake2DGameManager>();
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (gm == null || canvas == null)
        {
            EditorUtility.DisplayDialog("AC Snake2D", "Buka scene game ular dulu (harus ada AC_Snake2DGameManager dan Canvas).", "OK");
            return;
        }
        if (gm.menuPanel != null)
        {
            EditorUtility.DisplayDialog("AC Snake2D", "Menu Play dan Pause sudah ada di scene ini.", "OK");
            return;
        }
        BuildMenus(gm, canvas.transform);
        EditorUtility.SetDirty(gm);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("AC Snake2D", "Menu Play dan Pause ditambahkan. Tekan Ctrl+S, lalu Play.", "OK");
    }

    static Sprite LoadButtonSprite(string name)
    {
        string path = SpriteDir + "/" + name + ".png";
        if (!File.Exists(path)) return null;
        AssetDatabase.ImportAsset(path);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null && imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static GameObject MakePanel(Transform parent, string name, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    static Button MakeImageButton(Transform parent, string name, Sprite sprite, string label, Color fallback,
        Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.color = Color.white;
            img.preserveAspect = true;
        }
        else
        {
            img.color = fallback;
            MakeText(go.transform, "Label", label, 44, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, size);
        }

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        return btn;
    }

    static void BuildMenus(AC_Snake2DGameManager gm, Transform c)
    {
        Sprite play = LoadButtonSprite("AC_BtnPlay");
        Sprite resume = LoadButtonSprite("AC_BtnResume");
        Sprite home = LoadButtonSprite("AC_BtnHome");
        Sprite pause = LoadButtonSprite("AC_BtnPause");
        Vector2 mid = new Vector2(0.5f, 0.5f);

        // Tombol Home di panel Game Over
        if (gm.gameOverPanel != null)
        {
            Button gh = MakeImageButton(gm.gameOverPanel.transform, "HomeButton", home, "Menu",
                new Color(0.85f, 0.3f, 0.3f), mid, new Vector2(0f, -230f), new Vector2(420f, 140f));
            UnityEventTools.AddPersistentListener(gh.onClick, new UnityAction(gm.GoHome));
        }

        // Tombol Pause di layar
        Button pb = MakeImageButton(c, "PauseButton", pause, "II", new Color(0.25f, 0.32f, 0.45f),
            new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(96f, 96f));
        UnityEventTools.AddPersistentListener(pb.onClick, new UnityAction(gm.PauseGame));

        // Panel Pause
        GameObject pausePanel = MakePanel(c, "PausePanel", new Color(0f, 0f, 0f, 0.75f));
        MakeText(pausePanel.transform, "PauseTitle", "PAUSE", 96, TextAnchor.MiddleCenter,
            mid, new Vector2(0f, 190f), new Vector2(1000f, 140f));
        Button rb = MakeImageButton(pausePanel.transform, "ResumeButton", resume, "Lanjut",
            new Color(0.25f, 0.55f, 0.9f), mid, new Vector2(0f, 20f), new Vector2(420f, 140f));
        UnityEventTools.AddPersistentListener(rb.onClick, new UnityAction(gm.ResumeGame));
        Button hb = MakeImageButton(pausePanel.transform, "HomeButton", home, "Menu",
            new Color(0.85f, 0.3f, 0.3f), mid, new Vector2(0f, -150f), new Vector2(420f, 140f));
        UnityEventTools.AddPersistentListener(hb.onClick, new UnityAction(gm.GoHome));
        gm.pausePanel = pausePanel;
        pausePanel.SetActive(false);

        // Menu awal (paling depan)
        GameObject menu = MakePanel(c, "MenuPanel", new Color(0.04f, 0.06f, 0.10f, 0.95f));
        MakeText(menu.transform, "Title", "ULAR 2D", 130, TextAnchor.MiddleCenter,
            mid, new Vector2(0f, 190f), new Vector2(1400f, 200f));
        MakeText(menu.transform, "Subtitle", "Makan, tumbuh, dan jadilah ular terpanjang!", 38, TextAnchor.MiddleCenter,
            mid, new Vector2(0f, 70f), new Vector2(1400f, 70f));
        Button plb = MakeImageButton(menu.transform, "PlayButton", play, "MAIN", new Color(0.2f, 0.7f, 0.3f),
            mid, new Vector2(0f, -90f), new Vector2(480f, 160f));
        UnityEventTools.AddPersistentListener(plb.onClick, new UnityAction(gm.StartGame));
        gm.menuPanel = menu;
    }

    static void BuildUI(AC_Snake2DGameManager gm)
    {
        GameObject canvasGo = new GameObject("AC_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Transform c = canvasGo.transform;

        gm.scoreText = MakeText(c, "ScoreText", "Skor: 0", 48, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(30f, -20f), new Vector2(600f, 80f));
        gm.bestText = MakeText(c, "BestText", "Terbaik: 0", 40, TextAnchor.UpperRight,
            new Vector2(1f, 1f), new Vector2(-30f, -20f), new Vector2(600f, 80f));
        MakeText(c, "HintText", "Gerakkan mouse untuk mengarahkan ular. Makan bulatan agar memanjang!", 30,
            TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 25f), new Vector2(1400f, 60f));

        // Panel Game Over
        GameObject panel = new GameObject("GameOverPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(c, false);
        RectTransform prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = Vector2.one;
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        MakeText(panel.transform, "GameOverTitle", "GAME OVER", 96, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(1000f, 140f));
        gm.finalText = MakeText(panel.transform, "FinalText", "Skor: 0", 52, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(1000f, 90f));

        GameObject btnGo = new GameObject("RestartButton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(panel.transform, false);
        RectTransform brt = btnGo.GetComponent<RectTransform>();
        brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = new Vector2(0f, -90f);
        brt.sizeDelta = new Vector2(380f, 100f);
        Image bimg = btnGo.GetComponent<Image>();
        bimg.color = new Color(0.2f, 0.7f, 0.3f);
        Button btn = btnGo.GetComponent<Button>();
        btn.targetGraphic = bimg;
        MakeText(btnGo.transform, "Label", "Main Lagi (R)", 44, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380f, 100f));
        UnityEventTools.AddPersistentListener(btn.onClick, new UnityAction(gm.Restart));

        gm.gameOverPanel = panel;
        panel.SetActive(false);
    }

    static Text MakeText(Transform parent, string name, string content, int size, TextAnchor align,
        Vector2 anchor, Vector2 pos, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;

        Text t = go.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = content;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static void MakeSquare(string name, Sprite sprite, Color color, float size, int order)
    {
        GameObject go = new GameObject(name);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        go.transform.localScale = new Vector3(size, size, 1f);
    }

    static Sprite MakeSprite(string path, int size, bool circle)
    {
        if (!File.Exists(path))
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            float radius = size * 0.5f;
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float a = 1f;
                    if (circle)
                    {
                        float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                        a = Mathf.Clamp01(radius - d);
                    }
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }

        TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = size;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.filterMode = FilterMode.Bilinear;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void AddToBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (EditorBuildSettingsScene s in list)
            if (s.path == scenePath) return;
        list.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}