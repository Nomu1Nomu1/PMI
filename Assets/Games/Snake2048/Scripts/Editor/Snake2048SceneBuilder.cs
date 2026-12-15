using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Snake2048.EditorTools
{
    /// <summary>
    /// [Untuk apa] Alat Editor Unity otomatis untuk mengonfigurasi sprite, membuat seluruh prefab, membuat aset Level01-03, dan merakit scene Main.unity beserta UI dan dekorasinya.
    /// [Untuk siapa] Dipakai oleh developer/desainer di Unity Editor melalui menu "2048Snake/Build Scene".
    /// [Caranya bagaimana] Memvalidasi Sorting Layers, mengatur import texture & 9-slice border, membangun GameObject/Prefab via PrefabUtility, mengikat referensi private via SerializedObject, lalu menyimpan scene.
    /// </summary>
    public static class Snake2048SceneBuilder
    {
        private const string BasePath = "Assets/Games/Snake2048";
        private static readonly string[] RequiredSortingLayers =
        {
            "S2048_Background",
            "S2048_Board",
            "S2048_Animals",
            "S2048_Snake"
        };

        /// <summary>
        /// [Untuk apa] Titik masuk menu Editor "2048Snake/Build Scene" yang mengeksekusi seluruh pipeline pembuatan aset dan scene.
        /// [Untuk siapa] Dipanggil oleh Unity Editor ketika developer mengklik menu 2048Snake > Build Scene.
        /// [Caranya bagaimana] Menjalankan validasi sorting layer, konfigurasi sprite, pembuatan 7 prefab, pembuatan Level01-03, BuildMainScene(), lalu SaveAssets().
        /// </summary>
        [MenuItem("2048Snake/Build Scene")]
        public static void BuildScene()
        {
            if (!ValidateSortingLayers()) return;

            ConfigureSprites();

            Sprite cellSprite = LoadSprite($"{BasePath}/Art/Board/cell.png");
            Sprite snakeBodySprite = LoadSprite($"{BasePath}/Art/Snake/snake_body.png");
            Sprite snakeHeadSprite = LoadSprite($"{BasePath}/Art/Snake/snake_head.png");
            if (cellSprite == null || snakeBodySprite == null || snakeHeadSprite == null) return;

            Sprite[] tierSprites = LoadTierSprites();
            if (tierSprites == null) return;

            Sprite crateSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/Later/crate.png");
            Sprite holeSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/Later/hole.png");
            Sprite keySprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/Later/key.png");
            Sprite pillButtonSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/pill_button.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/button.png");
            Sprite cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/card_bg.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/frame_square.png");
            Sprite gearSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/gear_icon.png");
            Sprite keycapSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/keycap.png");
            Sprite snakeTailSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/Snake/snake_tail.png");

            var uiSprites = new UiSpriteSet
            {
                Logo = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/logo_204snake.png"),
                PillButton = pillButtonSprite,
                CardBg = cardSprite,
                CardDockedRight = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/card_docked_right.png") ?? cardSprite,
                EdgeTabLeft = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/edge_tab_left.png") ?? cardSprite,
                GearIcon = gearSprite,
                ArrowBackIcon = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/arrow_back_icon.png"),
                Keycap = keycapSprite,
                TargetPillBg = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/target_pill_bg.png") ?? cardSprite,
                SegmentEmpty = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/progress_segment_empty.png"),
                SegmentFilled = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/progress_segment_filled.png"),
                SliderTrack = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/slider_track.png"),
                SliderHandle = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/slider_handle.png"),
                CheckboxBox = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/checkbox_box.png") ?? keycapSprite,
                CheckboxCheck = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/checkbox_check.png"),
                ArrowStepper = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/arrow_stepper.png"),
                HeartIcon = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/icon_heart.png"),
                GlobeIcon = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Art/UI/icon_globe.png")
            };

            GameObject cellPrefab = CreateCellPrefab(cellSprite);
            GameObject snakeBodyPrefab = CreateSnakeBodyPrefab(snakeBodySprite);
            GameObject snakeTailPrefab = snakeTailSprite != null ? CreateSnakeTailPrefab(snakeTailSprite) : null;
            GameObject animalPrefab = CreateAnimalPrefab(pillButtonSprite);
            GameObject cratePrefab = crateSprite != null ? CreateCratePrefab(crateSprite) : null;
            GameObject holePrefab = holeSprite != null ? CreateHolePrefab(holeSprite) : null;
            GameObject keyholePrefab = keySprite != null ? CreateKeyholePrefab(keySprite) : null;

            LevelData level01 = CreateOrUpdateLevel01();
            LevelData level02 = CreateOrUpdateLevel02();
            LevelData level03 = CreateOrUpdateLevel03();

            BuildMainScene(
                cellPrefab, snakeBodyPrefab, snakeTailPrefab, animalPrefab,
                cratePrefab, holePrefab, keyholePrefab,
                snakeHeadSprite, tierSprites,
                uiSprites,
                new[] { level01, level02, level03 });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Snake2048] Built/updated 204Snake prefabs, Level01-03, and Main.unity.");
        }

        /// <summary>
        /// [Untuk apa] Memastikan 4 Sorting Layer wajib (S2048_Background, S2048_Board, S2048_Animals, S2048_Snake) sudah terdaftar di TagManager.
        /// [Untuk siapa] Dipanggil di awal BuildScene().
        /// [Caranya bagaimana] Membandingkan RequiredSortingLayers dengan SortingLayer.layers dan menampilkan error jika ada yang belum dibuat.
        /// </summary>
        private static bool ValidateSortingLayers()
        {
            var existing = new HashSet<string>(SortingLayer.layers.Select(l => l.name));
            var missing = RequiredSortingLayers.Where(name => !existing.Contains(name)).ToArray();
            if (missing.Length == 0) return true;

            Debug.LogError($"[Snake2048] Missing Sorting Layer(s): {string.Join(", ", missing)}. Please add them in ProjectSettings/TagManager.asset.");
            return false;
        }

        /// <summary>
        /// [Untuk apa] Mengatur TextureImporter setiap folder Art (PPU, Sprite mode, FullRect, Uncompressed) dan 9-slice border UI secara batch.
        /// [Untuk siapa] Dipanggil oleh BuildScene().
        /// [Caranya bagaimana] Memanggil ConfigureFolderSprites() dengan PPU 512 untuk aset gameplay dan 128 untuk UI/Decor, lalu ConfigureUiBorders().
        /// </summary>
        private static void ConfigureSprites()
        {
            ConfigureFolderSprites($"{BasePath}/Art/Animals", 512f);
            ConfigureFolderSprites($"{BasePath}/Art/Snake", 512f);
            ConfigureFolderSprites($"{BasePath}/Art/Board", 512f);
            ConfigureFolderSprites($"{BasePath}/Art/Decor", 128f);
            ConfigureFolderSprites($"{BasePath}/Art/UI", 128f);
            ConfigureFolderSprites($"{BasePath}/Art/Later", 128f);
            ConfigureUiBorders();
            AssetDatabase.Refresh();
        }

        private static void ConfigureUiBorders()
        {
            SetSpriteBorder($"{BasePath}/Art/UI/card_docked_right.png", new Vector4(32f, 32f, 4f, 32f));
            SetSpriteBorder($"{BasePath}/Art/UI/edge_tab_left.png", new Vector4(4f, 32f, 32f, 32f));
            SetSpriteBorder($"{BasePath}/Art/UI/pill_button.png", new Vector4(32f, 24f, 32f, 24f));
            SetSpriteBorder($"{BasePath}/Art/UI/slider_track.png", new Vector4(24f, 12f, 24f, 12f));
            SetSpriteBorder($"{BasePath}/Art/UI/card_bg.png", new Vector4(32f, 32f, 32f, 32f));
            SetSpriteBorder($"{BasePath}/Art/UI/checkbox_box.png", new Vector4(24f, 24f, 24f, 24f));
            SetSpriteBorder($"{BasePath}/Art/UI/keycap.png", new Vector4(24f, 24f, 24f, 24f));
        }

        private static void SetSpriteBorder(string path, Vector4 border)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.spriteBorder == border) return;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
        }

        private static void ConfigureFolderSprites(string folder, float ppu)
        {
            if (!Directory.Exists(folder)) return;

            string[] files = Directory.GetFiles(folder, "*.png", SearchOption.TopDirectoryOnly);
            foreach (string file in files)
            {
                string path = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);

                bool changed = importer.textureType != TextureImporterType.Sprite
                    || importer.spriteImportMode != SpriteImportMode.Single
                    || !Mathf.Approximately(importer.spritePixelsPerUnit, ppu)
                    || importer.filterMode != FilterMode.Bilinear
                    || importer.textureCompression != TextureImporterCompression.Uncompressed
                    || settings.spriteMeshType != SpriteMeshType.FullRect;

                if (!changed) continue;

                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        private static Sprite LoadSprite(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                Debug.LogError($"[Snake2048] Missing required sprite at '{path}'.");
            return sprite;
        }

        /// <summary>
        /// [Untuk apa] Memuat seluruh 11 sprite hewan (tier_01 sampai tier_11) secara berurutan.
        /// [Untuk siapa] Dipanggil oleh BuildScene() untuk diisi ke array tierSprites pada LevelManager.
        /// [Caranya bagaimana] Mengambil file *.png di Art/Animals, mengurutkan berdasarkan nama file, lalu memastikan jumlahnya tepat 11 sprite.
        /// </summary>
        private static Sprite[] LoadTierSprites()
        {
            string folder = $"{BasePath}/Art/Animals";
            if (!Directory.Exists(folder))
            {
                Debug.LogError($"[Snake2048] Missing folder '{folder}'.");
                return null;
            }
            var sprites = Directory.GetFiles(folder, "*.png", SearchOption.TopDirectoryOnly)
                .Select(p => p.Replace('\\', '/'))
                .OrderBy(p => Path.GetFileName(p), StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
                .Where(s => s != null)
                .ToArray();

            if (sprites.Length != 11)
            {
                Debug.LogError($"[Snake2048] Expected 11 animal tier sprites in '{folder}', found {sprites.Length}.");
                return null;
            }
            return sprites;
        }

        /// <summary>
        /// [Untuk apa] Membuat prefab papan (Cell + child DirtRim), SnakeBody, SnakeTail, Animal, Crate, Hole, dan Keyhole secara kode.
        /// [Untuk siapa] Dipanggil oleh BuildScene() untuk menghasilkan aset .prefab di folder Prefabs/.
        /// [Caranya bagaimana] Merakit GameObject sementara beserta SpriteRenderer/TMP/komponen script, mengikat field via SerializedObject, lalu menyimpan via SaveAndDestroy().
        /// </summary>
        private static GameObject CreateCellPrefab(Sprite cellSprite)
        {
            var go = new GameObject("Cell");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = cellSprite;
            ColorUtility.TryParseHtmlString("#52371A", out Color cellColor);
            sr.color = cellColor;
            sr.sortingLayerName = "S2048_Board";
            sr.sortingOrder = 0;

            var rimGo = new GameObject("DirtRim");
            rimGo.transform.SetParent(go.transform, false);
            rimGo.transform.localScale = new Vector3(1.18f, 1.18f, 1f);
            var rimSr = rimGo.AddComponent<SpriteRenderer>();
            rimSr.sprite = cellSprite;
            ColorUtility.TryParseHtmlString("#6B4A26", out Color rimColor);
            rimSr.color = rimColor;
            rimSr.sortingLayerName = "S2048_Board";
            rimSr.sortingOrder = -1;

            return SaveAndDestroy(go, $"{BasePath}/Prefabs/Cell.prefab");
        }

        private static GameObject CreateSnakeBodyPrefab(Sprite bodySprite)
        {
            var go = new GameObject("SnakeBody");
            go.transform.localScale = new Vector3(0.62f, 0.62f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = bodySprite;
            sr.sortingLayerName = "S2048_Snake";
            sr.sortingOrder = 0;
            return SaveAndDestroy(go, $"{BasePath}/Prefabs/SnakeBody.prefab");
        }

        private static GameObject CreateSnakeTailPrefab(Sprite tailSprite)
        {
            var go = new GameObject("SnakeTail");
            go.transform.localScale = new Vector3(0.62f, 0.62f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = tailSprite;
            sr.sortingLayerName = "S2048_Snake";
            sr.sortingOrder = 0;
            return SaveAndDestroy(go, $"{BasePath}/Prefabs/SnakeTail.prefab");
        }

        private static GameObject CreateAnimalPrefab(Sprite pillSprite)
        {
            var root = new GameObject("Animal");
            root.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "S2048_Animals";
            sr.sortingOrder = 0;

            if (pillSprite != null)
            {
                var pillGo = new GameObject("NumberPill");
                pillGo.transform.SetParent(root.transform, false);
                pillGo.transform.localPosition = new Vector3(0f, -0.32f, 0f);
                pillGo.transform.localScale = new Vector3(0.11f, 0.16f, 1f);
                var pillSr = pillGo.AddComponent<SpriteRenderer>();
                pillSr.sprite = pillSprite;
                pillSr.color = Color.white;
                pillSr.sortingLayerName = "S2048_Animals";
                pillSr.sortingOrder = 1;
            }

            var animalTile = root.AddComponent<AnimalTile>();
            var tmp = CreateWorldLabel(root.transform, new Vector3(0f, -0.32f, 0f), 3.2f, new Color(0.18f, 0.12f, 0.08f, 1f), "S2048_Animals", 2);
            tmp.fontStyle = FontStyles.Bold;

            var so = new SerializedObject(animalTile);
            so.FindProperty("label").objectReferenceValue = tmp;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroy(root, $"{BasePath}/Prefabs/Animal.prefab");
        }

        private static GameObject CreateCratePrefab(Sprite crateSprite)
        {
            var root = new GameObject("Crate");
            root.transform.localScale = new Vector3(0.24f, 0.24f, 1f);
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = crateSprite;
            sr.sortingLayerName = "S2048_Animals";
            sr.sortingOrder = 0;

            var tile = root.AddComponent<CrateTile>();
            var tmp = CreateWorldLabel(root.transform, Vector3.zero, 12f, Color.black, "S2048_Animals", 1);

            var so = new SerializedObject(tile);
            so.FindProperty("label").objectReferenceValue = tmp;
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroy(root, $"{BasePath}/Prefabs/Crate.prefab");
        }

        private static GameObject CreateHolePrefab(Sprite holeSprite)
        {
            var root = new GameObject("Hole");
            root.transform.localScale = new Vector3(0.24f, 0.24f, 1f);
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = holeSprite;
            sr.sortingLayerName = "S2048_Board";
            sr.sortingOrder = 1;
            return SaveAndDestroy(root, $"{BasePath}/Prefabs/Hole.prefab");
        }

        private static GameObject CreateKeyholePrefab(Sprite keySprite)
        {
            var root = new GameObject("Keyhole");
            root.transform.localScale = new Vector3(0.24f, 0.24f, 1f);
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = keySprite;
            sr.sortingLayerName = "S2048_Animals";
            sr.sortingOrder = 0;

            var tile = root.AddComponent<KeyholeTile>();
            var tmp = CreateWorldLabel(root.transform, new Vector3(0f, 2.1f, 0f), 11f, Color.white, "S2048_Animals", 2);

            var so = new SerializedObject(tile);
            so.FindProperty("label").objectReferenceValue = tmp;
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroy(root, $"{BasePath}/Prefabs/Keyhole.prefab");
        }

        private static TextMeshPro CreateWorldLabel(Transform parent, Vector3 localPos, float fontSize, Color color, string sortingLayer, int order)
        {
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(parent, false);
            labelGo.transform.localPosition = localPos;

            var tmp = labelGo.AddComponent<TextMeshPro>();
            tmp.font = GetDefaultFont();
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;

            var renderer = labelGo.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sortingLayerName = sortingLayer;
                renderer.sortingOrder = order;
            }
            return tmp;
        }

        private static GameObject SaveAndDestroy(GameObject go, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        /// <summary>
        /// [Untuk apa] Membuat atau memperbarui aset ScriptableObject Level01, Level02, dan Level03 di folder Levels/.
        /// [Untuk siapa] Dipanggil oleh BuildScene() untuk mengisi array levels di LevelManager.
        /// [Caranya bagaimana] Memuat aset via LoadOrCreateLevel() lalu mengisi ukuran grid, kamera, posisi ular, hewan, target, dan rintangan.
        /// </summary>
        private static LevelData CreateOrUpdateLevel01()
        {
            var level = LoadOrCreateLevel($"{BasePath}/Levels/Level01.asset");
            level.levelName = "Level 1";
            level.size = new Vector2Int(3, 3);
            level.cameraSize = 3.2f;
            level.snakeStartCells = new[] { new Vector2Int(1, 2), new Vector2Int(1, 1) };
            level.snakeStartDir = Vector2Int.down;
            level.animals = new[]
            {
                new AnimalSpawn { cell = new Vector2Int(2, 2), number = 2 },
                new AnimalSpawn { cell = new Vector2Int(2, 0), number = 4 }
            };
            level.goalNumbers = new[] { 2, 4 };
            level.blockedCells = Array.Empty<Vector2Int>();
            level.crates = Array.Empty<CrateSpawn>();
            level.holes = Array.Empty<Vector2Int>();
            level.keyholes = Array.Empty<KeyholeSpawn>();
            EditorUtility.SetDirty(level);
            return level;
        }

        private static LevelData CreateOrUpdateLevel02()
        {
            var level = LoadOrCreateLevel($"{BasePath}/Levels/Level02.asset");
            level.levelName = "Level 2";
            level.size = new Vector2Int(3, 5);
            level.cameraSize = 4.0f;
            level.snakeStartCells = new[] { new Vector2Int(1, 0), new Vector2Int(1, 1) };
            level.snakeStartDir = Vector2Int.up;
            level.animals = new[]
            {
                new AnimalSpawn { cell = new Vector2Int(1, 4), number = 2 },
                new AnimalSpawn { cell = new Vector2Int(0, 3), number = 2 },
                new AnimalSpawn { cell = new Vector2Int(2, 3), number = 2 },
                new AnimalSpawn { cell = new Vector2Int(1, 2), number = 2 }
            };
            level.goalNumbers = new[] { 4, 4 };
            level.blockedCells = new[]
            {
                new Vector2Int(0, 0), new Vector2Int(2, 0),
                new Vector2Int(0, 1), new Vector2Int(2, 1)
            };
            level.crates = Array.Empty<CrateSpawn>();
            level.holes = Array.Empty<Vector2Int>();
            level.keyholes = Array.Empty<KeyholeSpawn>();
            EditorUtility.SetDirty(level);
            return level;
        }

        private static LevelData CreateOrUpdateLevel03()
        {
            var level = LoadOrCreateLevel($"{BasePath}/Levels/Level03.asset");
            level.levelName = "Level 3";
            level.size = new Vector2Int(5, 4);
            level.cameraSize = 4.0f;
            level.snakeStartCells = new[] { new Vector2Int(0, 0), new Vector2Int(0, 1) };
            level.snakeStartDir = Vector2Int.up;
            level.animals = new[]
            {
                new AnimalSpawn { cell = new Vector2Int(2, 3), number = 2 },
                new AnimalSpawn { cell = new Vector2Int(3, 3), number = 2 },
                new AnimalSpawn { cell = new Vector2Int(4, 0), number = 4 },
                new AnimalSpawn { cell = new Vector2Int(4, 3), number = 8 }
            };
            level.goalNumbers = new[] { 4, 8 };
            level.blockedCells = Array.Empty<Vector2Int>();
            level.crates = new[] { new CrateSpawn { cell = new Vector2Int(1, 1), number = 1 } };
            level.holes = new[] { new Vector2Int(2, 1) };
            level.keyholes = new[] { new KeyholeSpawn { cell = new Vector2Int(4, 2), requiredEaten = 1 } };
            EditorUtility.SetDirty(level);
            return level;
        }

        private static LevelData LoadOrCreateLevel(string path)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelData>(path);
            if (level == null)
            {
                level = ScriptableObject.CreateInstance<LevelData>();
                AssetDatabase.CreateAsset(level, path);
            }
            return level;
        }

        /// <summary>
        /// [Untuk apa] Membangun scene baru Main.unity berisi Main Camera, EventSystem, AudioManager, Game, Snake, UI Canvas lengkap, dan dekorasi meadow.
        /// [Untuk siapa] Dipanggil oleh BuildScene() setelah semua prefab dan level siap.
        /// [Caranya bagaimana] Membuat hierarki GameObject, mengonfigurasi RectTransform/Image/TMP untuk HUD/Menu/Settings/Pause/Credits, mengikat semua referensi SerializedObject, memanggil SpawnDecorations(), dan menyimpan scene.
        /// </summary>
        private static void BuildMainScene(
            GameObject cellPrefab, GameObject snakeBodyPrefab, GameObject snakeTailPrefab, GameObject animalPrefab,
            GameObject cratePrefab, GameObject holePrefab, GameObject keyholePrefab,
            Sprite snakeHeadSprite, Sprite[] tierSprites,
            UiSpriteSet ui,
            LevelData[] levels)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera (#6E8A42 meadow green)
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            cam.orthographic = true;
            cam.orthographicSize = 3.2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            ColorUtility.TryParseHtmlString("#6E8A42", out Color bgColor);
            cam.backgroundColor = bgColor;

            // EventSystem
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            // AudioManager (Music, Ambient, SFX)
            var audioGo = new GameObject("AudioManager");
            var musicSource = CreateAudioSource(audioGo, $"{BasePath}/Audio/Music/bgm_meadow.wav", true);
            var ambientSource = CreateAudioSource(audioGo, $"{BasePath}/Audio/Ambient/amb_meadow.wav", true);
            var sfxSource = CreateAudioSource(audioGo, null, false);

            // Game + Snake
            var gameGo = new GameObject("Game");
            var grid = gameGo.AddComponent<GridManager>();
            var levelManager = gameGo.AddComponent<LevelManager>();
            var menuController = gameGo.AddComponent<MainMenuController>();

            var snakeGo = new GameObject("Snake");
            var snakeController = snakeGo.AddComponent<SnakeController>();

            var headGo = new GameObject("Head");
            headGo.transform.SetParent(snakeGo.transform, false);
            headGo.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
            var headSr = headGo.AddComponent<SpriteRenderer>();
            headSr.sprite = snakeHeadSprite;
            headSr.sortingLayerName = "S2048_Snake";
            headSr.sortingOrder = 1;

            // UI Canvas
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            // HUD Panel
            var hudPanel = CreateFullScreenPanel("HudPanel", canvasGo.transform, Color.clear);
            Material outlineMat = GetOrCreateOutlineMaterial();

            var levelTitleText = CreateAnchoredText("LevelTitleText", hudPanel.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(400f, 70f),
                46f, Color.white, "Level 1");
            ApplyOutlineStyle(levelTitleText, outlineMat);

            // Right-side "Can eat these" card (docked right)
            var cardGo = new GameObject("GoalCard");
            cardGo.transform.SetParent(hudPanel.transform, false);
            var cardRect = cardGo.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(1f, 0.5f);
            cardRect.anchorMax = new Vector2(1f, 0.5f);
            cardRect.pivot = new Vector2(1f, 0.5f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.sizeDelta = new Vector2(340f, 280f);
            var cardImg = cardGo.AddComponent<Image>();
            cardImg.sprite = ui.CardDockedRight;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = Color.white;

            var goalText = CreateAnchoredText("GoalText", cardGo.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(300f, 44f),
                30f, new Color(0.23f, 0.15f, 0.09f, 1f), "Can eat these");
            goalText.fontStyle = FontStyles.Bold;

            var targetRowGo = new GameObject("TargetRow");
            targetRowGo.transform.SetParent(cardGo.transform, false);
            var targetRowRect = targetRowGo.AddComponent<RectTransform>();
            targetRowRect.anchorMin = new Vector2(0.5f, 1f);
            targetRowRect.anchorMax = new Vector2(0.5f, 1f);
            targetRowRect.anchoredPosition = new Vector2(0f, -95f);
            targetRowRect.sizeDelta = new Vector2(280f, 56f);
            var targetLayout = targetRowGo.AddComponent<HorizontalLayoutGroup>();
            targetLayout.spacing = 10f;
            targetLayout.childAlignment = TextAnchor.MiddleCenter;
            targetLayout.childControlWidth = false;
            targetLayout.childControlHeight = false;
            targetLayout.childForceExpandWidth = false;
            targetLayout.childForceExpandHeight = false;

            var dividerGo = new GameObject("Divider");
            dividerGo.transform.SetParent(cardGo.transform, false);
            var divRect = dividerGo.AddComponent<RectTransform>();
            divRect.anchorMin = new Vector2(0.5f, 0.5f);
            divRect.anchorMax = new Vector2(0.5f, 0.5f);
            divRect.anchoredPosition = new Vector2(0f, -10f);
            divRect.sizeDelta = new Vector2(260f, 3f);
            dividerGo.AddComponent<Image>().color = new Color(0.82f, 0.79f, 0.74f, 1f);

            var segmentsGo = new GameObject("ProgressSegments");
            segmentsGo.transform.SetParent(cardGo.transform, false);
            var segRect = segmentsGo.AddComponent<RectTransform>();
            segRect.anchorMin = new Vector2(0.5f, 0f);
            segRect.anchorMax = new Vector2(0.5f, 0f);
            segRect.anchoredPosition = new Vector2(0f, 82f);
            segRect.sizeDelta = new Vector2(280f, 34f);
            var segLayout = segmentsGo.AddComponent<HorizontalLayoutGroup>();
            segLayout.spacing = 6f;
            segLayout.childAlignment = TextAnchor.MiddleCenter;
            segLayout.childControlWidth = false;
            segLayout.childControlHeight = false;
            segLayout.childForceExpandWidth = false;
            segLayout.childForceExpandHeight = false;

            var progressText = CreateAnchoredText("ProgressText", cardGo.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(260f, 44f),
                32f, new Color(0.23f, 0.15f, 0.09f, 1f), "0/2");
            progressText.fontStyle = FontStyles.Bold;

            // Left-side controls hint with keycap badges (clear of gear button)
            CreateKeyHintRow(hudPanel.transform, ui.Keycap, outlineMat, "WASD", "Move snake", 75f);
            CreateKeyHintRow(hudPanel.transform, ui.Keycap, outlineMat, "IJKL", "Slide tiles", 25f);
            CreateKeyHintRow(hudPanel.transform, ui.Keycap, outlineMat, "Z", "Undo", -25f);
            CreateKeyHintRow(hudPanel.transform, ui.Keycap, outlineMat, "R", "Restart", -75f);
            var hudSettingsBtn = CreateUiButton("HudMenuButton", hudPanel.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(88f, 88f),
                ui.EdgeTabLeft, ui.GearIcon != null ? "" : "Menu", 24f);
            var hudBtnRect = hudSettingsBtn.GetComponent<RectTransform>();
            hudBtnRect.pivot = new Vector2(0f, 0.5f);
            hudBtnRect.anchoredPosition = Vector2.zero;
            if (ui.GearIcon != null)
            {
                var iconGo = new GameObject("GearIcon");
                iconGo.transform.SetParent(hudSettingsBtn.transform, false);
                var iconRect = iconGo.AddComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.18f, 0.18f);
                iconRect.anchorMax = new Vector2(0.82f, 0.82f);
                iconRect.offsetMin = Vector2.zero;
                iconRect.offsetMax = Vector2.zero;
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = ui.GearIcon;
                iconImg.preserveAspect = true;
            }

            // Crush Prompt (bottom center)
            var crushTmp = CreateAnchoredText("CrushPrompt", hudPanel.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(600f, 70f),
                36f, new Color(1f, 0.95f, 0.8f, 1f), "[Z] Undo    [R] Restart");
            ApplyOutlineStyle(crushTmp, outlineMat);
            var crushPrompt = crushTmp.gameObject;
            crushPrompt.SetActive(false);

            // Win Panel
            var winPanel = CreateFullScreenPanel("WinPanel", hudPanel.transform, new Color(0f, 0f, 0f, 0.72f));
            var winText = CreateAnchoredText("WinText", winPanel.transform,
                new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(900f, 140f),
                72f, Color.white, "Level Complete!");
            ApplyOutlineStyle(winText, outlineMat);
            var nextLevelBtn = CreateUiButton("NextLevelButton", winPanel.transform,
                new Vector2(0.5f, 0.38f), new Vector2(0.5f, 0.38f), Vector2.zero, new Vector2(360f, 95f),
                ui.PillButton, "Next Level", 36f);
            var nextLevelBtnText = nextLevelBtn.GetComponentInChildren<TMP_Text>();
            winPanel.SetActive(false);

            // Menu Panel
            var menuPanel = CreateFullScreenPanel("MenuPanel", canvasGo.transform, bgColor);
            if (ui.Logo != null)
            {
                var logoGo = new GameObject("LogoImage");
                logoGo.transform.SetParent(menuPanel.transform, false);
                var logoRect = logoGo.AddComponent<RectTransform>();
                logoRect.anchorMin = new Vector2(0.32f, 0.56f);
                logoRect.anchorMax = new Vector2(0.32f, 0.56f);
                logoRect.sizeDelta = new Vector2(720f, 170f);
                var logoImg = logoGo.AddComponent<Image>();
                logoImg.sprite = ui.Logo;
                logoImg.preserveAspect = true;
            }
            else
            {
                var titleTmp = CreateAnchoredText("TitleText", menuPanel.transform,
                    new Vector2(0.32f, 0.56f), new Vector2(0.32f, 0.56f), Vector2.zero, new Vector2(720f, 180f),
                    92f, Color.white, "2048NAKE");
                ApplyOutlineStyle(titleTmp, outlineMat);
            }

            var subTmp = CreateAnchoredText("SubtitleText", menuPanel.transform,
                new Vector2(0.32f, 0.41f), new Vector2(0.32f, 0.41f), Vector2.zero, new Vector2(400f, 100f),
                52f, Color.white, "DEMO");
            ApplyOutlineStyle(subTmp, outlineMat);
            var verTmp = CreateAnchoredText("VersionText", menuPanel.transform,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(60f, 35f), new Vector2(100f, 40f),
                24f, Color.white, "0.5");
            ApplyOutlineStyle(verTmp, outlineMat);

            var playBtn = CreateUiButton("PlayButton", menuPanel.transform,
                new Vector2(0.76f, 0.62f), new Vector2(0.76f, 0.62f), Vector2.zero, new Vector2(360f, 88f),
                ui.PillButton, "Play", 40f);
            var settingsBtn = CreateUiButton("SettingsButton", menuPanel.transform,
                new Vector2(0.76f, 0.49f), new Vector2(0.76f, 0.49f), Vector2.zero, new Vector2(360f, 88f),
                ui.PillButton, "Settings", 40f);
            var creditsBtn = CreateUiButton("CreditsButton", menuPanel.transform,
                new Vector2(0.76f, 0.36f), new Vector2(0.76f, 0.36f), Vector2.zero, new Vector2(360f, 88f),
                ui.PillButton, "Credits", 40f);

            CreateIconSquareButton("HeartButton", menuPanel.transform, new Vector2(0.73f, 0.24f), ui.Keycap, ui.HeartIcon);
            CreateIconSquareButton("GlobeButton", menuPanel.transform, new Vector2(0.79f, 0.24f), ui.Keycap, ui.GlobeIcon);

            var settingsRefs = CreateSettingsModal(canvasGo.transform, ui, out GameObject settingsPanel, out Button closeSettingsBtn);
            var pausePanel = CreatePauseModal(canvasGo.transform, ui, out Button closePauseBtn, out Button resumeBtn, out Button pauseSettingsBtn, out Button titleScreenBtn);
            settingsPanel.transform.SetAsLastSibling();
            var creditsPanel = CreatePopupPanel("CreditsPanel", menuPanel.transform, ui.CardBg,
                "2048 Snake\nInspired by Sodoj & TrAceX", out Button closeCreditsBtn);

            // Wire GridManager
            var gridSo = new SerializedObject(grid);
            gridSo.FindProperty("cellPrefab").objectReferenceValue = cellPrefab;
            gridSo.FindProperty("cellSize").floatValue = 1.1f;
            gridSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire SnakeController
            var snakeSo = new SerializedObject(snakeController);
            snakeSo.FindProperty("grid").objectReferenceValue = grid;
            snakeSo.FindProperty("level").objectReferenceValue = levelManager;
            snakeSo.FindProperty("head").objectReferenceValue = headGo.transform;
            snakeSo.FindProperty("bodyPrefab").objectReferenceValue = snakeBodyPrefab.transform;
            if (snakeTailPrefab != null)
                snakeSo.FindProperty("tailPrefab").objectReferenceValue = snakeTailPrefab.transform;
            snakeSo.FindProperty("moveDuration").floatValue = 0.10f;
            snakeSo.FindProperty("sfxSource").objectReferenceValue = sfxSource;
            snakeSo.FindProperty("moveClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/SFX/sfx_move.wav");
            snakeSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire LevelManager
            var levelSo = new SerializedObject(levelManager);
            var levelsProp = levelSo.FindProperty("levels");
            levelsProp.arraySize = levels.Length;
            for (int i = 0; i < levels.Length; i++)
                levelsProp.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];

            levelSo.FindProperty("grid").objectReferenceValue = grid;
            levelSo.FindProperty("snake").objectReferenceValue = snakeController;
            levelSo.FindProperty("animalPrefab").objectReferenceValue = animalPrefab.GetComponent<AnimalTile>();
            if (cratePrefab != null)
                levelSo.FindProperty("cratePrefab").objectReferenceValue = cratePrefab.GetComponent<CrateTile>();
            if (holePrefab != null)
                levelSo.FindProperty("holePrefab").objectReferenceValue = holePrefab;
            if (keyholePrefab != null)
                levelSo.FindProperty("keyholePrefab").objectReferenceValue = keyholePrefab.GetComponent<KeyholeTile>();

            var tierProp = levelSo.FindProperty("tierSprites");
            tierProp.arraySize = tierSprites.Length;
            for (int i = 0; i < tierSprites.Length; i++)
                tierProp.GetArrayElementAtIndex(i).objectReferenceValue = tierSprites[i];

            levelSo.FindProperty("goalText").objectReferenceValue = goalText;
            levelSo.FindProperty("progressText").objectReferenceValue = progressText;
            levelSo.FindProperty("levelTitleText").objectReferenceValue = levelTitleText;
            levelSo.FindProperty("targetRow").objectReferenceValue = targetRowRect;
            levelSo.FindProperty("targetPillSprite").objectReferenceValue = ui.TargetPillBg;
            levelSo.FindProperty("progressSegmentsParent").objectReferenceValue = segRect;
            levelSo.FindProperty("segmentEmptySprite").objectReferenceValue = ui.SegmentEmpty;
            levelSo.FindProperty("segmentFilledSprite").objectReferenceValue = ui.SegmentFilled;
            levelSo.FindProperty("crushPrompt").objectReferenceValue = crushPrompt;
            levelSo.FindProperty("winPanel").objectReferenceValue = winPanel;
            levelSo.FindProperty("winText").objectReferenceValue = winText;
            levelSo.FindProperty("nextLevelButton").objectReferenceValue = nextLevelBtn;
            levelSo.FindProperty("nextLevelButtonText").objectReferenceValue = nextLevelBtnText;
            levelSo.FindProperty("sfxSource").objectReferenceValue = sfxSource;
            levelSo.FindProperty("slideClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/SFX/sfx_slide.wav");
            levelSo.FindProperty("mergeClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/SFX/sfx_merge.wav");
            levelSo.FindProperty("eatClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/SFX/sfx_eat.wav");
            levelSo.FindProperty("bumpClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/SFX/sfx_bump.wav");
            levelSo.FindProperty("undoClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/SFX/sfx_undo.wav");
            levelSo.FindProperty("winClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/SFX/sfx_win.wav");
            levelSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire MainMenuController
            var menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("levelManager").objectReferenceValue = levelManager;
            menuSo.FindProperty("menuPanel").objectReferenceValue = menuPanel;
            menuSo.FindProperty("hudPanel").objectReferenceValue = hudPanel;
            menuSo.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            menuSo.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            menuSo.FindProperty("creditsPanel").objectReferenceValue = creditsPanel;
            menuSo.FindProperty("playButton").objectReferenceValue = playBtn;
            menuSo.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            menuSo.FindProperty("creditsButton").objectReferenceValue = creditsBtn;
            menuSo.FindProperty("hudSettingsButton").objectReferenceValue = hudSettingsBtn;
            menuSo.FindProperty("closePauseButton").objectReferenceValue = closePauseBtn;
            menuSo.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            menuSo.FindProperty("pauseSettingsButton").objectReferenceValue = pauseSettingsBtn;
            menuSo.FindProperty("titleScreenButton").objectReferenceValue = titleScreenBtn;
            menuSo.FindProperty("closeSettingsButton").objectReferenceValue = closeSettingsBtn;
            menuSo.FindProperty("closeCreditsButton").objectReferenceValue = closeCreditsBtn;
            menuSo.FindProperty("sfxSlider").objectReferenceValue = settingsRefs.SfxSlider;
            menuSo.FindProperty("musicSlider").objectReferenceValue = settingsRefs.MusicSlider;
            menuSo.FindProperty("ambientSlider").objectReferenceValue = settingsRefs.AmbientSlider;
            menuSo.FindProperty("sfxValueText").objectReferenceValue = settingsRefs.SfxValueText;
            menuSo.FindProperty("musicValueText").objectReferenceValue = settingsRefs.MusicValueText;
            menuSo.FindProperty("ambientValueText").objectReferenceValue = settingsRefs.AmbientValueText;
            menuSo.FindProperty("swapControlsToggle").objectReferenceValue = settingsRefs.SwapControlsToggle;
            menuSo.FindProperty("rapidInputsToggle").objectReferenceValue = settingsRefs.RapidInputsToggle;
            menuSo.FindProperty("fullscreenToggle").objectReferenceValue = settingsRefs.FullscreenToggle;
            menuSo.FindProperty("prevLanguageButton").objectReferenceValue = settingsRefs.PrevLanguageButton;
            menuSo.FindProperty("nextLanguageButton").objectReferenceValue = settingsRefs.NextLanguageButton;
            menuSo.FindProperty("languageText").objectReferenceValue = settingsRefs.LanguageText;
            menuSo.FindProperty("sfxSource").objectReferenceValue = sfxSource;
            menuSo.FindProperty("musicSource").objectReferenceValue = musicSource;
            menuSo.FindProperty("ambientSource").objectReferenceValue = ambientSource;
            menuSo.FindProperty("uiClickClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/SFX/sfx_ui_click.wav");
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            SpawnDecorations();
            EditorSceneManager.SaveScene(scene, $"{BasePath}/Scenes/Main.unity");
        }

        private static GameObject CreateFullScreenPanel(string name, Transform parent, Color color)
        {
            var panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            var rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            if (color.a > 0f)
            {
                var img = panel.AddComponent<Image>();
                img.color = color;
            }
            return panel;
        }

        private static TMP_Text CreateAnchoredText(
            string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta, float fontSize, Color color, string text)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = GetDefaultFont();
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.text = text;
            return tmp;
        }

        private static Button CreateUiButton(
            string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta, Sprite bgSprite, string label, float fontSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var img = go.AddComponent<Image>();
            img.sprite = bgSprite;
            if (bgSprite != null && bgSprite.border != Vector4.zero)
                img.type = Image.Type.Sliced;
            img.color = bgSprite != null ? Color.white : new Color(0.93f, 0.91f, 0.85f, 1f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            CreateAnchoredText("Text", go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                fontSize, new Color(0.2f, 0.16f, 0.12f, 1f), label);
            return btn;
        }

        private static void CreateKeyHintRow(Transform parent, Sprite keycapSprite, Material outlineMat, string keyText, string actionText, float yOffset)
        {
            var capGo = new GameObject("Key_" + keyText);
            capGo.transform.SetParent(parent, false);
            var capRect = capGo.AddComponent<RectTransform>();
            capRect.anchorMin = new Vector2(0f, 0.5f);
            capRect.anchorMax = new Vector2(0f, 0.5f);
            capRect.anchoredPosition = new Vector2(150f, yOffset);
            capRect.sizeDelta = new Vector2(keyText.Length > 1 ? 88f : 42f, 40f);
            var capImg = capGo.AddComponent<Image>();
            capImg.sprite = keycapSprite;
            capImg.color = Color.white;

            var keyTmp = CreateAnchoredText("KeyLabel", capGo.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                20f, new Color(0.2f, 0.16f, 0.12f, 1f), keyText);
            keyTmp.fontStyle = FontStyles.Bold;

            var actTmp = CreateAnchoredText("Action_" + keyText, parent,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(300f, yOffset), new Vector2(200f, 40f),
                25f, Color.white, actionText);
            actTmp.alignment = TextAlignmentOptions.Left;
            ApplyOutlineStyle(actTmp, outlineMat);
        }

        private static void ApplyOutlineStyle(TMP_Text tmp, Material outlineMat)
        {
            if (tmp == null) return;
            tmp.fontStyle = FontStyles.Bold;
            if (outlineMat != null) tmp.fontSharedMaterial = outlineMat;
        }

        /// <summary>
        /// [Untuk apa] Membuat atau memperbarui material TextMeshPro dengan efek garis tepi (Outline) dan bayangan (Underlay) cokelat tua.
        /// [Untuk siapa] Dipanggil oleh BuildMainScene() untuk teks judul level, hint tombol, crush prompt, dan win text.
        /// [Caranya bagaimana] Menyalin material font default ke Fonts/SnakeOutlineMat.mat lalu mengaktifkan keyword OUTLINE_ON dan UNDERLAY_ON.
        /// </summary>
        private static Material GetOrCreateOutlineMaterial()
        {
            TMP_FontAsset font = GetDefaultFont();
            if (font == null || font.material == null) return null;

            string folder = $"{BasePath}/Fonts";
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            string matPath = $"{folder}/SnakeOutlineMat.mat";

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(font.material);
                AssetDatabase.CreateAsset(mat, matPath);
            }

            mat.SetColor("_OutlineColor", new Color32(58, 36, 16, 255));
            mat.SetFloat("_OutlineWidth", 0.26f);
            mat.EnableKeyword("OUTLINE_ON");
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor("_UnderlayColor", new Color32(40, 24, 10, 200));
            mat.SetFloat("_UnderlayOffsetX", 0.4f);
            mat.SetFloat("_UnderlayOffsetY", -0.6f);
            mat.SetFloat("_UnderlayDilate", 0.25f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreatePopupPanel(string name, Transform parent, Sprite frameSprite, string bodyText, out Button closeBtn)
        {
            var popup = CreateFullScreenPanel(name, parent, new Color(0f, 0f, 0f, 0.65f));
            var box = new GameObject("Box");
            box.transform.SetParent(popup.transform, false);
            var rect = box.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(680f, 380f);
            var img = box.AddComponent<Image>();
            img.sprite = frameSprite;
            img.color = new Color(0.96f, 0.95f, 0.92f, 1f);

            CreateAnchoredText("Body", box.transform,
                new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(600f, 220f),
                32f, new Color(0.2f, 0.16f, 0.12f, 1f), bodyText);
            closeBtn = CreateUiButton("CloseButton", box.transform,
                new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.2f), Vector2.zero, new Vector2(220f, 70f),
                null, "Close", 32f);

            popup.SetActive(false);
            return popup;
        }

        private static Button CreateIconSquareButton(string name, Transform parent, Vector2 anchor, Sprite bgSprite, Sprite iconSprite)
        {
            var btn = CreateUiButton(name, parent, anchor, anchor, Vector2.zero, new Vector2(72f, 72f), bgSprite, "", 20f);
            if (iconSprite != null)
            {
                var iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(btn.transform, false);
                var iconRect = iconGo.AddComponent<RectTransform>();
                iconRect.anchorMin = Vector2.zero;
                iconRect.anchorMax = Vector2.one;
                iconRect.offsetMin = new Vector2(14f, 14f);
                iconRect.offsetMax = new Vector2(-14f, -14f);
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = iconSprite;
                iconImg.preserveAspect = true;
            }
            return btn;
        }

        private static SettingsRefs CreateSettingsModal(Transform parent, UiSpriteSet ui, out GameObject panel, out Button closeBtn)
        {
            var refs = new SettingsRefs();
            panel = CreateFullScreenPanel("SettingsPanel", parent, new Color(0f, 0f, 0f, 0.7f));

            // Left-edge back tab
            closeBtn = CreateUiButton("CloseSettingsButton", panel.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(88f, 88f),
                ui.EdgeTabLeft, "", 24f);
            var closeRect = closeBtn.GetComponent<RectTransform>();
            closeRect.pivot = new Vector2(0f, 0.5f);
            closeRect.anchoredPosition = Vector2.zero;
            if (ui.ArrowBackIcon != null)
            {
                var backGo = new GameObject("BackIcon");
                backGo.transform.SetParent(closeBtn.transform, false);
                var backRect = backGo.AddComponent<RectTransform>();
                backRect.anchorMin = Vector2.zero;
                backRect.anchorMax = Vector2.one;
                backRect.offsetMin = new Vector2(18f, 18f);
                backRect.offsetMax = new Vector2(-18f, -18f);
                var backImg = backGo.AddComponent<Image>();
                backImg.sprite = ui.ArrowBackIcon;
                backImg.preserveAspect = true;
            }

            // Centered cream card
            var cardGo = new GameObject("SettingsCard");
            cardGo.transform.SetParent(panel.transform, false);
            var cardRect = cardGo.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(960f, 680f);
            var cardImg = cardGo.AddComponent<Image>();
            cardImg.sprite = ui.CardBg;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = new Color(0.957f, 0.945f, 0.925f, 1f);

            Color darkBrown = new Color(0.23f, 0.15f, 0.09f, 1f);
            var titleTmp = CreateAnchoredText("SettingsTitle", cardGo.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(400f, 60f),
                40f, darkBrown, "Settings");
            titleTmp.fontStyle = FontStyles.Bold;

            CreateSettingsDivider(cardGo.transform, -90f);
            refs.SfxSlider = CreateSliderRow(cardGo.transform, "SfxRow", "SFX volume", -135f, ui, darkBrown, out refs.SfxValueText);
            refs.MusicSlider = CreateSliderRow(cardGo.transform, "MusicRow", "Music volume", -205f, ui, darkBrown, out refs.MusicValueText);
            refs.AmbientSlider = CreateSliderRow(cardGo.transform, "AmbientRow", "Ambient volume", -275f, ui, darkBrown, out refs.AmbientValueText);

            CreateSettingsDivider(cardGo.transform, -320f);
            refs.SwapControlsToggle = CreateToggleRow(cardGo.transform, "SwapControlsRow", "Swap controls", -365f, ui, darkBrown);
            refs.RapidInputsToggle = CreateToggleRow(cardGo.transform, "RapidInputsRow", "Allow rapid inputs", -435f, ui, darkBrown);

            CreateSettingsDivider(cardGo.transform, -480f);
            CreateLanguageRow(cardGo.transform, -525f, ui, darkBrown, out refs.PrevLanguageButton, out refs.NextLanguageButton, out refs.LanguageText);
            refs.FullscreenToggle = CreateToggleRow(cardGo.transform, "FullscreenRow", "Fullscreen", -595f, ui, darkBrown);

            panel.SetActive(false);
            return refs;
        }

        private static void CreateSettingsDivider(Transform parent, float yPos)
        {
            var div = new GameObject("Divider");
            div.transform.SetParent(parent, false);
            var rect = div.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, yPos);
            rect.sizeDelta = new Vector2(840f, 2f);
            div.AddComponent<Image>().color = new Color(0.84f, 0.81f, 0.77f, 1f);
        }

        private static Slider CreateSliderRow(Transform parent, string name, string label, float yPos, UiSpriteSet ui, Color textColor, out TMP_Text valueTmp)
        {
            var row = CreateSettingsRow(parent, name, label, yPos, textColor);

            var sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(row.transform, false);
            var sRect = sliderGo.AddComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.5f, 0.5f);
            sRect.anchorMax = new Vector2(0.5f, 0.5f);
            sRect.anchoredPosition = new Vector2(80f, 0f);
            sRect.sizeDelta = new Vector2(360f, 28f);

            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(sliderGo.transform, false);
            var bgRect = bgGo.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = ui.SliderTrack;
            bgImg.type = Image.Type.Sliced;

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderGo.transform, false);
            var faRect = fillArea.AddComponent<RectTransform>();
            faRect.anchorMin = Vector2.zero;
            faRect.anchorMax = Vector2.one;
            faRect.offsetMin = Vector2.zero;
            faRect.offsetMax = Vector2.zero;

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillArea.transform, false);
            var fRect = fillGo.AddComponent<RectTransform>();
            fRect.anchorMin = Vector2.zero;
            fRect.anchorMax = Vector2.one;
            fRect.offsetMin = Vector2.zero;
            fRect.offsetMax = Vector2.zero;
            var fImg = fillGo.AddComponent<Image>();
            fImg.sprite = ui.SliderTrack;
            fImg.type = Image.Type.Sliced;
            fImg.color = new Color(0.54f, 0.52f, 0.50f, 1f);

            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderGo.transform, false);
            var haRect = handleArea.AddComponent<RectTransform>();
            haRect.anchorMin = Vector2.zero;
            haRect.anchorMax = Vector2.one;
            haRect.offsetMin = new Vector2(12f, 0f);
            haRect.offsetMax = new Vector2(-12f, 0f);

            var handleGo = new GameObject("Handle");
            handleGo.transform.SetParent(handleArea.transform, false);
            var hRect = handleGo.AddComponent<RectTransform>();
            hRect.sizeDelta = new Vector2(32f, 32f);
            var hImg = handleGo.AddComponent<Image>();
            hImg.sprite = ui.SliderHandle;
            hImg.preserveAspect = true;

            var slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fRect;
            slider.handleRect = hRect;
            slider.targetGraphic = hImg;
            slider.value = 0.5f;

            valueTmp = CreateAnchoredText("ValueText", row.transform,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(70f, 44f),
                26f, textColor, "50");
            valueTmp.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
            valueTmp.alignment = TextAlignmentOptions.Right;
            valueTmp.raycastTarget = false;
            return slider;
        }

        private static Toggle CreateToggleRow(Transform parent, string name, string label, float yPos, UiSpriteSet ui, Color textColor)
        {
            var row = CreateSettingsRow(parent, name, label, yPos, textColor);

            var toggleGo = new GameObject("Toggle");
            toggleGo.transform.SetParent(row.transform, false);
            var tRect = toggleGo.AddComponent<RectTransform>();
            tRect.anchorMin = new Vector2(1f, 0.5f);
            tRect.anchorMax = new Vector2(1f, 0.5f);
            tRect.pivot = new Vector2(1f, 0.5f);
            tRect.anchoredPosition = Vector2.zero;
            tRect.sizeDelta = new Vector2(44f, 44f);

            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(toggleGo.transform, false);
            var bgRect = bgGo.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = ui.CheckboxBox;
            bgImg.type = Image.Type.Sliced;

            var checkGo = new GameObject("Checkmark");
            checkGo.transform.SetParent(bgGo.transform, false);
            var cRect = checkGo.AddComponent<RectTransform>();
            cRect.anchorMin = Vector2.zero;
            cRect.anchorMax = Vector2.one;
            cRect.offsetMin = new Vector2(8f, 8f);
            cRect.offsetMax = new Vector2(-8f, -8f);
            var cImg = checkGo.AddComponent<Image>();
            cImg.sprite = ui.CheckboxCheck;
            cImg.preserveAspect = true;

            var toggle = toggleGo.AddComponent<Toggle>();
            toggle.targetGraphic = bgImg;
            toggle.graphic = cImg;
            toggle.isOn = false;
            return toggle;
        }

        private static void CreateLanguageRow(
            Transform parent, float yPos, UiSpriteSet ui, Color textColor,
            out Button prevBtn, out Button nextBtn, out TMP_Text langTmp)
        {
            var row = CreateSettingsRow(parent, "LanguageRow", "Language", yPos, textColor);

            nextBtn = CreateStepperButton("NextLangButton", row.transform, 0f, ui.Keycap, ui.ArrowStepper, true);
            langTmp = CreateAnchoredText("LanguageValue", row.transform,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-110f, 0f), new Vector2(120f, 44f),
                26f, textColor, "English");
            prevBtn = CreateStepperButton("PrevLangButton", row.transform, -176f, ui.Keycap, ui.ArrowStepper, false);
        }

        private static Button CreateStepperButton(string name, Transform parent, float xPos, Sprite bgSprite, Sprite arrowSprite, bool flipRight)
        {
            var btn = CreateUiButton(name, parent, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(xPos, 0f), new Vector2(44f, 44f), bgSprite, "", 20f);
            btn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
            if (arrowSprite != null)
            {
                var arrowGo = new GameObject("Arrow");
                arrowGo.transform.SetParent(btn.transform, false);
                var rect = arrowGo.AddComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(10f, 10f);
                rect.offsetMax = new Vector2(-10f, -10f);
                if (flipRight) rect.localRotation = Quaternion.Euler(0f, 0f, 180f);
                var img = arrowGo.AddComponent<Image>();
                img.sprite = arrowSprite;
                img.preserveAspect = true;
            }
            return btn;
        }

        private static GameObject CreatePauseModal(
            Transform parent, UiSpriteSet ui,
            out Button closePauseBtn, out Button resumeBtn, out Button pauseSettingsBtn, out Button titleScreenBtn)
        {
            var panel = CreateFullScreenPanel("PausePanel", parent, new Color(0f, 0f, 0f, 0.35f));

            closePauseBtn = CreateUiButton("ClosePauseButton", panel.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(88f, 88f),
                ui.EdgeTabLeft, "", 24f);
            var closeRect = closePauseBtn.GetComponent<RectTransform>();
            closeRect.pivot = new Vector2(0f, 0.5f);
            closeRect.anchoredPosition = Vector2.zero;
            if (ui.ArrowBackIcon != null)
            {
                var backGo = new GameObject("BackIcon");
                backGo.transform.SetParent(closePauseBtn.transform, false);
                var backRect = backGo.AddComponent<RectTransform>();
                backRect.anchorMin = Vector2.zero;
                backRect.anchorMax = Vector2.one;
                backRect.offsetMin = new Vector2(18f, 18f);
                backRect.offsetMax = new Vector2(-18f, -18f);
                var backImg = backGo.AddComponent<Image>();
                backImg.sprite = ui.ArrowBackIcon;
                backImg.preserveAspect = true;
            }

            resumeBtn = CreateUiButton("ResumeButton", panel.transform,
                new Vector2(0.84f, 0.62f), new Vector2(0.84f, 0.62f), Vector2.zero, new Vector2(360f, 84f),
                ui.PillButton, "Resume", 36f);
            pauseSettingsBtn = CreateUiButton("PauseSettingsButton", panel.transform,
                new Vector2(0.84f, 0.50f), new Vector2(0.84f, 0.50f), Vector2.zero, new Vector2(360f, 84f),
                ui.PillButton, "Settings", 36f);
            titleScreenBtn = CreateUiButton("TitleScreenButton", panel.transform,
                new Vector2(0.84f, 0.38f), new Vector2(0.84f, 0.38f), Vector2.zero, new Vector2(360f, 84f),
                ui.PillButton, "Title screen", 36f);

            panel.SetActive(false);
            return panel;
        }

        private static GameObject CreateSettingsRow(Transform parent, string name, string label, float yPos, Color textColor)
        {
            var row = new GameObject(name);
            row.transform.SetParent(parent, false);
            var rect = row.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, yPos);
            rect.sizeDelta = new Vector2(840f, 54f);

            var lbl = CreateAnchoredText("Label", row.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(280f, 44f),
                26f, textColor, label);
            lbl.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            lbl.alignment = TextAlignmentOptions.Left;
            lbl.raycastTarget = false;
            return row;
        }

        private static AudioSource CreateAudioSource(GameObject host, string clipPath, bool loop)
        {
            var src = host.AddComponent<AudioSource>();
            src.clip = string.IsNullOrEmpty(clipPath) ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            src.loop = loop;
            src.playOnAwake = loop;
            src.volume = 0.5f;
            return src;
        }

        private struct UiSpriteSet
        {
            public Sprite Logo;
            public Sprite PillButton;
            public Sprite CardBg;
            public Sprite CardDockedRight;
            public Sprite EdgeTabLeft;
            public Sprite GearIcon;
            public Sprite ArrowBackIcon;
            public Sprite Keycap;
            public Sprite TargetPillBg;
            public Sprite SegmentEmpty;
            public Sprite SegmentFilled;
            public Sprite SliderTrack;
            public Sprite SliderHandle;
            public Sprite CheckboxBox;
            public Sprite CheckboxCheck;
            public Sprite ArrowStepper;
            public Sprite HeartIcon;
            public Sprite GlobeIcon;
        }

        private struct SettingsRefs
        {
            public Slider SfxSlider;
            public Slider MusicSlider;
            public Slider AmbientSlider;
            public TMP_Text SfxValueText;
            public TMP_Text MusicValueText;
            public TMP_Text AmbientValueText;
            public Toggle SwapControlsToggle;
            public Toggle RapidInputsToggle;
            public Toggle FullscreenToggle;
            public Button PrevLanguageButton;
            public Button NextLanguageButton;
            public TMP_Text LanguageText;
        }

        /// <summary>
        /// [Untuk apa] Menempatkan objek dekorasi alam (pohon, semak, batu, rumput, bunga, jamur, kupu-kupu) di sekeliling papan permainan.
        /// [Untuk siapa] Dipanggil di akhir BuildMainScene().
        /// [Caranya bagaimana] Memanggil SpawnDecor() untuk setiap sprite di Art/Decor pada layer S2048_Background.
        /// </summary>
        private static void SpawnDecorations()
        {
            SpawnDecor("Tree_Left", $"{BasePath}/Art/Decor/tree.png", new Vector3(-4.8f, 1.8f, 0f), 1.8f);
            SpawnDecor("Bush_Left", $"{BasePath}/Art/Decor/bush.png", new Vector3(-4.8f, -1.8f, 0f), 1.5f);
            SpawnDecor("Boulders_Right", $"{BasePath}/Art/Decor/boulders.png", new Vector3(4.8f, 1.8f, 0f), 1.7f);
            SpawnDecor("Tree_Right", $"{BasePath}/Art/Decor/tree.png", new Vector3(4.8f, -1.8f, 0f), 2.0f);

            SpawnDecor("Grass_1", $"{BasePath}/Art/Decor/grass_tuft.png", new Vector3(-3.2f, 2.2f, 0f), 0.35f);
            SpawnDecor("Grass_2", $"{BasePath}/Art/Decor/grass_tuft.png", new Vector3(3.1f, 2.1f, 0f), 0.35f);
            SpawnDecor("Grass_3", $"{BasePath}/Art/Decor/grass_tuft.png", new Vector3(-3.4f, -2.3f, 0f), 0.35f);
            SpawnDecor("Grass_4", $"{BasePath}/Art/Decor/grass_tuft.png", new Vector3(2.9f, -2.2f, 0f), 0.35f);
            SpawnDecor("Flower_Pink", $"{BasePath}/Art/Decor/flower_pink.png", new Vector3(-2.6f, -2.4f, 0f), 0.30f);
            SpawnDecor("Flower_White", $"{BasePath}/Art/Decor/flower_white.png", new Vector3(2.8f, 2.4f, 0f), 0.28f);
            SpawnDecor("Mushroom_1", $"{BasePath}/Art/Decor/mushroom.png", new Vector3(2.5f, 1.9f, 0f), 0.25f);
            SpawnDecor("Butterfly_1", $"{BasePath}/Art/Decor/butterfly.png", new Vector3(-2.7f, 0.2f, 0f), 0.28f);
        }

        private static void SpawnDecor(string name, string spritePath, Vector3 position, float scale)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite == null) return;

            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "S2048_Background";
            sr.sortingOrder = 0;
        }

        private static TMP_FontAsset GetDefaultFont()
        {
            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
                return TMP_Settings.defaultFontAsset;

            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            if (guids.Length > 0)
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));

            Debug.LogWarning("[Snake2048] TMP Essential Resources not imported yet. Run Window > TextMeshPro > Import TMP Essential Resources in Unity so text renders.");
            return null;
        }
    }
}
