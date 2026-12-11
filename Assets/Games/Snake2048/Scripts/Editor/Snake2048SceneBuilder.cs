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
                pillButtonSprite, cardSprite, gearSprite, keycapSprite,
                new[] { level01, level02, level03 });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Snake2048] Built/updated 204Snake prefabs, Level01-03, and Main.unity.");
        }

        private static bool ValidateSortingLayers()
        {
            var existing = new HashSet<string>(SortingLayer.layers.Select(l => l.name));
            var missing = RequiredSortingLayers.Where(name => !existing.Contains(name)).ToArray();
            if (missing.Length == 0) return true;

            Debug.LogError($"[Snake2048] Missing Sorting Layer(s): {string.Join(", ", missing)}. Please add them in ProjectSettings/TagManager.asset.");
            return false;
        }

        private static void ConfigureSprites()
        {
            ConfigureFolderSprites($"{BasePath}/Art/Animals", 512f);
            ConfigureFolderSprites($"{BasePath}/Art/Snake", 512f);
            ConfigureFolderSprites($"{BasePath}/Art/Board", 512f);
            ConfigureFolderSprites($"{BasePath}/Art/Decor", 128f);
            ConfigureFolderSprites($"{BasePath}/Art/UI", 128f);
            ConfigureFolderSprites($"{BasePath}/Art/Later", 128f);
            AssetDatabase.Refresh();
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

        private static void BuildMainScene(
            GameObject cellPrefab, GameObject snakeBodyPrefab, GameObject snakeTailPrefab, GameObject animalPrefab,
            GameObject cratePrefab, GameObject holePrefab, GameObject keyholePrefab,
            Sprite snakeHeadSprite, Sprite[] tierSprites,
            Sprite buttonSprite, Sprite frameSprite, Sprite gearSprite, Sprite keycapSprite,
            LevelData[] levels)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera (#6E8A42 meadow green)
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 3.2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            ColorUtility.TryParseHtmlString("#6E8A42", out Color bgColor);
            cam.backgroundColor = bgColor;

            // EventSystem
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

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

            // Right-side "Can eat these" card
            var cardGo = new GameObject("GoalCard");
            cardGo.transform.SetParent(hudPanel.transform, false);
            var cardRect = cardGo.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(1f, 0.5f);
            cardRect.anchorMax = new Vector2(1f, 0.5f);
            cardRect.pivot = new Vector2(1f, 0.5f);
            cardRect.anchoredPosition = new Vector2(-50f, 0f);
            cardRect.sizeDelta = new Vector2(340f, 260f);
            var cardImg = cardGo.AddComponent<Image>();
            cardImg.sprite = frameSprite;
            cardImg.color = new Color(0.96f, 0.96f, 0.95f, 0.96f);

            var goalText = CreateAnchoredText("GoalText", cardGo.transform,
                new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(300f, 120f),
                34f, new Color(0.2f, 0.16f, 0.12f, 1f), "Can eat these\n2  4");
            goalText.fontStyle = FontStyles.Bold;

            var dividerGo = new GameObject("Divider");
            dividerGo.transform.SetParent(cardGo.transform, false);
            var divRect = dividerGo.AddComponent<RectTransform>();
            divRect.anchorMin = new Vector2(0.5f, 0.42f);
            divRect.anchorMax = new Vector2(0.5f, 0.42f);
            divRect.sizeDelta = new Vector2(260f, 3f);
            dividerGo.AddComponent<Image>().color = new Color(0.8f, 0.78f, 0.73f, 1f);

            var progressText = CreateAnchoredText("ProgressText", cardGo.transform,
                new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(260f, 70f),
                40f, new Color(0.2f, 0.16f, 0.12f, 1f), "0/2");
            progressText.fontStyle = FontStyles.Bold;

            // Left-side controls hint with keycap badges (clear of gear button)
            CreateKeyHintRow(hudPanel.transform, keycapSprite, outlineMat, "WASD", "Move snake", 75f);
            CreateKeyHintRow(hudPanel.transform, keycapSprite, outlineMat, "IJKL", "Slide tiles", 25f);
            CreateKeyHintRow(hudPanel.transform, keycapSprite, outlineMat, "Z", "Undo", -25f);
            CreateKeyHintRow(hudPanel.transform, keycapSprite, outlineMat, "R", "Restart", -75f);
            var hudSettingsBtn = CreateUiButton("HudMenuButton", hudPanel.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(46f, 0f), new Vector2(82f, 82f),
                frameSprite, gearSprite != null ? "" : "Menu", 24f);
            if (gearSprite != null)
            {
                var iconGo = new GameObject("GearIcon");
                iconGo.transform.SetParent(hudSettingsBtn.transform, false);
                var iconRect = iconGo.AddComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.18f, 0.18f);
                iconRect.anchorMax = new Vector2(0.82f, 0.82f);
                iconRect.offsetMin = Vector2.zero;
                iconRect.offsetMax = Vector2.zero;
                iconGo.AddComponent<Image>().sprite = gearSprite;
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
                buttonSprite, "Next Level", 36f);
            var nextLevelBtnText = nextLevelBtn.GetComponentInChildren<TMP_Text>();
            winPanel.SetActive(false);

            // Menu Panel
            var menuPanel = CreateFullScreenPanel("MenuPanel", canvasGo.transform, bgColor);
            var titleTmp = CreateAnchoredText("TitleText", menuPanel.transform,
                new Vector2(0.32f, 0.56f), new Vector2(0.32f, 0.56f), Vector2.zero, new Vector2(720f, 180f),
                92f, Color.white, "2048NAKE");
            ApplyOutlineStyle(titleTmp, outlineMat);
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
                buttonSprite, "Play", 40f);
            var settingsBtn = CreateUiButton("SettingsButton", menuPanel.transform,
                new Vector2(0.76f, 0.49f), new Vector2(0.76f, 0.49f), Vector2.zero, new Vector2(360f, 88f),
                buttonSprite, "Settings", 40f);
            var creditsBtn = CreateUiButton("CreditsButton", menuPanel.transform,
                new Vector2(0.76f, 0.36f), new Vector2(0.76f, 0.36f), Vector2.zero, new Vector2(360f, 88f),
                buttonSprite, "Credits", 40f);

            var settingsPanel = CreatePopupPanel("SettingsPanel", menuPanel.transform, frameSprite,
                "Controls:\nW / A / S / D : Move snake\nArrows / IJKL : Slide tiles\nZ : Undo   R : Restart", out Button closeSettingsBtn);
            var creditsPanel = CreatePopupPanel("CreditsPanel", menuPanel.transform, frameSprite,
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
            levelSo.FindProperty("crushPrompt").objectReferenceValue = crushPrompt;
            levelSo.FindProperty("winPanel").objectReferenceValue = winPanel;
            levelSo.FindProperty("winText").objectReferenceValue = winText;
            levelSo.FindProperty("nextLevelButton").objectReferenceValue = nextLevelBtn;
            levelSo.FindProperty("nextLevelButtonText").objectReferenceValue = nextLevelBtnText;
            levelSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire MainMenuController
            var menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("levelManager").objectReferenceValue = levelManager;
            menuSo.FindProperty("menuPanel").objectReferenceValue = menuPanel;
            menuSo.FindProperty("hudPanel").objectReferenceValue = hudPanel;
            menuSo.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            menuSo.FindProperty("creditsPanel").objectReferenceValue = creditsPanel;
            menuSo.FindProperty("playButton").objectReferenceValue = playBtn;
            menuSo.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            menuSo.FindProperty("creditsButton").objectReferenceValue = creditsBtn;
            menuSo.FindProperty("hudSettingsButton").objectReferenceValue = hudSettingsBtn;
            menuSo.FindProperty("closeSettingsButton").objectReferenceValue = closeSettingsBtn;
            menuSo.FindProperty("closeCreditsButton").objectReferenceValue = closeCreditsBtn;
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
