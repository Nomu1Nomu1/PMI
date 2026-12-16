using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snake2048
{
    /// <summary>
    /// [Untuk apa] Pusat kendali gameplay Snake2048: memuat level, mekanik geser & gabung 2048, sistem Undo, progres makan, dorong peti, dan panel menang/tergencet.
    /// [Untuk siapa] Berinteraksi dengan SnakeController, GridManager, MainMenuController, dan seluruh tile prefab (AnimalTile, CrateTile, KeyholeTile).
    /// [Caranya bagaimana] Menyimpan state papan dalam Dictionary berbasis koordinat grid dan Stack UndoSnapshot, memproses input IJKL/R/Z di Update(), lalu memperbarui UI target & progres.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        /// <summary>
        /// [Untuk apa] Struktur penyimpan potret (snapshot) penuh kondisi papan sebelum satu langkah dilakukan agar fitur Undo bisa memulihkan state.
        /// [Untuk siapa] Digunakan internal oleh undoStack di dalam LevelManager.
        /// [Caranya bagaimana] Menyimpan salinan posisi ular, arah hadap, daftar hewan/peti/lubang/kunci, sisa target, jumlah termakan, dan status crushed.
        /// </summary>
        private struct UndoSnapshot
        {
            public Vector2Int[] snakeCells;
            public Vector2Int snakeDir;
            public List<AnimalSpawn> animals;
            public List<CrateSpawn> crates;
            public List<Vector2Int> holes;
            public List<KeyholeSpawn> keyholes;
            public List<int> remaining;
            public int eaten;
            public bool isCrushed;
        }

        [SerializeField] private LevelData[] levels;
        [SerializeField] private GridManager grid;
        [SerializeField] private SnakeController snake;
        [SerializeField] private AnimalTile animalPrefab;
        [SerializeField] private CrateTile cratePrefab;
        [SerializeField] private GameObject holePrefab;
        [SerializeField] private KeyholeTile keyholePrefab;
        [SerializeField] private Sprite[] tierSprites;
        [SerializeField] private TMP_Text goalText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text levelTitleText;
        [SerializeField] private Transform targetRow;
        [SerializeField] private Sprite targetPillSprite;
        [SerializeField] private Transform progressSegmentsParent;
        [SerializeField] private Sprite segmentEmptySprite;
        [SerializeField] private Sprite segmentFilledSprite;
        [SerializeField] private GameObject crushPrompt;
        [SerializeField] private GameObject winPanel;
        [SerializeField] private TMP_Text winText;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private TMP_Text nextLevelButtonText;
        [Header("Audio")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip slideClip;
        [SerializeField] private AudioClip mergeClip;
        [SerializeField] private AudioClip eatClip;
        [SerializeField] private AudioClip bumpClip;
        [SerializeField] private AudioClip undoClip;
        [SerializeField] private AudioClip winClip;

        private readonly Dictionary<Vector2Int, AnimalTile> animals = new Dictionary<Vector2Int, AnimalTile>();
        private readonly Dictionary<Vector2Int, CrateTile> crates = new Dictionary<Vector2Int, CrateTile>();
        private readonly Dictionary<Vector2Int, GameObject> holes = new Dictionary<Vector2Int, GameObject>();
        private readonly Dictionary<Vector2Int, KeyholeTile> keyholes = new Dictionary<Vector2Int, KeyholeTile>();
        private readonly List<int> remaining = new List<int>();
        private readonly List<GameObject> dynamicObjects = new List<GameObject>();
        private readonly Stack<UndoSnapshot> undoStack = new Stack<UndoSnapshot>();

        private int currentLevelIndex;
        private int eaten;
        private LevelData activeData;
        public bool IsFinished { get; private set; }
        public bool IsCrushed { get; private set; }
        public bool IsInputBlocked { get; set; }

        /// <summary>
        /// [Untuk apa] Mengaitkan tombol Next Level dan langsung memuat level pertama jika daftar level tersedia.
        /// [Untuk siapa] Dipanggil otomatis oleh Unity saat scene dimulai.
        /// [Caranya bagaimana] Menambahkan listener OnNextOrMenuClicked ke nextLevelButton dan memanggil LoadLevel(0).
        /// </summary>
        private void Start()
        {
            if (nextLevelButton != null)
                nextLevelButton.onClick.AddListener(OnNextOrMenuClicked);

            if (levels != null && levels.Length > 0)
                LoadLevel(0);
        }

        /// <summary>
        /// [Untuk apa] Membaca input Restart (R), Undo (Z), dan arah geser tile 2048 (IJKL/Arrow/WASD) setiap frame.
        /// [Untuk siapa] Dipanggil otomatis oleh Unity setiap frame selama IsInputBlocked == false.
        /// [Caranya bagaimana] Memproses R dan Z lebih dulu (bahkan saat ular tergencet), lalu memanggil SlideTiles() jika game belum selesai dan ular tidak sedang bergerak.
        /// </summary>
        private void Update()
        {
            if (IsInputBlocked) return;

            if (Input.GetKeyDown(KeyCode.R))
            {
                LoadLevel(currentLevelIndex);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Z))
            {
                Undo();
                return;
            }

            if (IsFinished || IsCrushed || snake.IsMoving) return;

            Vector2Int slideDir = ReadSlideInput();

            if (slideDir != Vector2Int.zero)
                SlideTiles(slideDir);
        }

        /// <summary>
        /// [Untuk apa] Memutar klip efek suara (SFX) satu kali tanpa memutus suara lain yang sedang berjalan.
        /// [Untuk siapa] Dipanggil oleh LevelManager pada aksi slide, merge, eat, bump, undo, dan win.
        /// [Caranya bagaimana] Memanggil sfxSource.PlayOneShot(clip) setelah memastikan referensi tidak null.
        /// </summary>
        private void PlaySfx(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
                sfxSource.PlayOneShot(clip);
        }

        /// <summary>
        /// [Untuk apa] Membaca input arah geser tile hewan dengan menghormati opsi SwapControls di Settings.
        /// [Untuk siapa] Dipanggil oleh LevelManager.Update().
        /// [Caranya bagaimana] Jika SwapControls aktif, membaca WASD untuk geser tile; jika tidak, membaca tombol panah atau IJKL.
        /// </summary>
        private static Vector2Int ReadSlideInput()
        {
            bool swapped = PlayerPrefs.GetInt("SwapControls", 0) == 1;
            if (swapped)
            {
                if (Input.GetKeyDown(KeyCode.W)) return Vector2Int.up;
                if (Input.GetKeyDown(KeyCode.S)) return Vector2Int.down;
                if (Input.GetKeyDown(KeyCode.A)) return Vector2Int.left;
                if (Input.GetKeyDown(KeyCode.D)) return Vector2Int.right;
                return Vector2Int.zero;
            }

            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.I)) return Vector2Int.up;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.K)) return Vector2Int.down;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.J)) return Vector2Int.left;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.L)) return Vector2Int.right;
            return Vector2Int.zero;
        }

        /// <summary>
        /// [Untuk apa] Memuat level berdasarkan indeks, mereset state gameplay, menyesuaikan kamera, membangun grid, dan men-spawn seluruh isi level.
        /// [Untuk siapa] Dipanggil oleh Start(), Update() (tombol R), MainMenuController.OnPlay(), dan OnNextOrMenuClicked().
        /// [Caranya bagaimana] Membersihkan objek lama & undoStack, mengambil LevelData aktif, mengatur orthographicSize kamera, memanggil grid.Build(), lalu SpawnState().
        /// </summary>
        public void LoadLevel(int index)
        {
            ClearLevelObjects();
            undoStack.Clear();
            currentLevelIndex = Mathf.Clamp(index, 0, levels.Length - 1);
            activeData = levels[currentLevelIndex];
            IsFinished = false;
            IsCrushed = false;
            eaten = 0;

            if (winPanel != null) winPanel.SetActive(false);
            if (crushPrompt != null) crushPrompt.SetActive(false);
            if (Camera.main != null && activeData.cameraSize > 0.1f)
                Camera.main.orthographicSize = activeData.cameraSize;
            if (levelTitleText != null)
                levelTitleText.text = activeData.levelName;

            grid.Build(activeData.size, activeData.blockedCells);

            SpawnState(
                activeData.animals,
                activeData.crates,
                activeData.holes,
                activeData.keyholes,
                activeData.goalNumbers,
                activeData.snakeStartCells,
                activeData.snakeStartDir);
        }

        /// <summary>
        /// [Untuk apa] Men-spawn lubang, kunci, peti, hewan, mengisi daftar target, memperbarui UI, dan menempatkan ular di papan.
        /// [Untuk siapa] Dipanggil oleh LoadLevel() dan Undo() agar logika pembuatan state awal dan restore Undo seragam.
        /// [Caranya bagaimana] Meng-instantiate tiap prefab ke posisi grid.CellToWorld() dan mendaftarkannya ke Dictionary serta list dynamicObjects.
        /// </summary>
        private void SpawnState(
            IEnumerable<AnimalSpawn> animalSpawns,
            IEnumerable<CrateSpawn> crateSpawns,
            IEnumerable<Vector2Int> holeCells,
            IEnumerable<KeyholeSpawn> keyholeSpawns,
            IEnumerable<int> goalNums,
            Vector2Int[] snakeCellsTailToHead,
            Vector2Int snakeDir)
        {
            if (holeCells != null && holePrefab != null)
            {
                foreach (Vector2Int h in holeCells)
                {
                    GameObject holeGo = Instantiate(holePrefab, grid.CellToWorld(h), Quaternion.identity);
                    holes[h] = holeGo;
                    dynamicObjects.Add(holeGo);
                }
            }

            if (keyholeSpawns != null && keyholePrefab != null)
            {
                foreach (KeyholeSpawn k in keyholeSpawns)
                {
                    KeyholeTile kt = Instantiate(keyholePrefab, grid.CellToWorld(k.cell), Quaternion.identity);
                    kt.Init(k.cell, k.requiredEaten);
                    kt.UpdateProgress(eaten);
                    keyholes[k.cell] = kt;
                    dynamicObjects.Add(kt.gameObject);
                }
            }

            if (crateSpawns != null && cratePrefab != null)
            {
                foreach (CrateSpawn c in crateSpawns)
                {
                    CrateTile ct = Instantiate(cratePrefab, grid.CellToWorld(c.cell), Quaternion.identity);
                    ct.Init(c.cell, c.number, grid.CellToWorld(c.cell));
                    crates[c.cell] = ct;
                    dynamicObjects.Add(ct.gameObject);
                }
            }

            if (animalSpawns != null)
            {
                foreach (AnimalSpawn a in animalSpawns)
                {
                    AnimalTile t = Instantiate(animalPrefab, grid.CellToWorld(a.cell), Quaternion.identity);
                    t.Init(a.cell, a.number, GetSpriteForNumber(a.number));
                    animals[a.cell] = t;
                    dynamicObjects.Add(t.gameObject);
                }
            }

            if (goalNums != null)
                remaining.AddRange(goalNums);

            UpdateGoalAndProgressUI();
            snake.Init(snakeCellsTailToHead, snakeDir);
        }

        /// <summary>
        /// [Untuk apa] Mengambil sprite hewan yang sesuai untuk nilai angka kelipatan 2 (2 -> tier 0, 4 -> tier 1, ..., 2048 -> tier 10).
        /// [Untuk siapa] Dipanggil oleh SpawnState() dan SlideTiles() saat merge.
        /// [Caranya bagaimana] Menghitung indeks dengan Log2(number) - 1 lalu meng-clamp ke panjang array tierSprites.
        /// </summary>
        private Sprite GetSpriteForNumber(int number)
        {
            int idx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Log(number, 2)) - 1, 0, tierSprites.Length - 1);
            return tierSprites[idx];
        }

        /// <summary>
        /// [Untuk apa] Menghancurkan semua objek dinamis level (hewan, peti, lubang, kunci) dan mengosongkan seluruh Dictionary pelacak.
        /// [Untuk siapa] Dipanggil oleh LoadLevel() dan Undo().
        /// [Caranya bagaimana] Melakukan Destroy() pada setiap GameObject di dynamicObjects lalu memanggil Clear() pada semua koleksi.
        /// </summary>
        private void ClearLevelObjects()
        {
            foreach (GameObject go in dynamicObjects)
                if (go != null) Destroy(go);
            dynamicObjects.Clear();
            animals.Clear();
            crates.Clear();
            holes.Clear();
            keyholes.Clear();
            remaining.Clear();
        }

        /// <summary>
        /// [Untuk apa] Menyimpan kondisi papan saat ini ke undoStack sebelum ular bergerak atau tile digeser.
        /// [Untuk siapa] Dipanggil oleh LevelManager.SlideTiles() dan SnakeController.TryMove().
        /// [Caranya bagaimana] Membalik urutan sel ular menjadi tail-to-head lalu menyalin seluruh state papan ke UndoSnapshot baru dan melakukan Push().
        /// </summary>
        public void PushUndoSnapshot()
        {
            var headToTail = snake.Cells;
            var tailToHead = new Vector2Int[headToTail.Count];

            for (int i = 0; i < headToTail.Count; i++)
                tailToHead[i] = headToTail[headToTail.Count - 1 - i];

            var snap = new UndoSnapshot
            {
                snakeCells = tailToHead,
                snakeDir = snake.FacingDir,
                animals = new List<AnimalSpawn>(),
                crates = new List<CrateSpawn>(),
                holes = new List<Vector2Int>(holes.Keys),
                keyholes = new List<KeyholeSpawn>(),
                remaining = new List<int>(remaining),
                eaten = eaten,
                isCrushed = IsCrushed
            };

            foreach (var kv in animals)
                snap.animals.Add(new AnimalSpawn { cell = kv.Key, number = kv.Value.Number });
            foreach (var kv in crates)
                snap.crates.Add(new CrateSpawn { cell = kv.Key, number = kv.Value.Number });
            foreach (var kv in keyholes)
                snap.keyholes.Add(new KeyholeSpawn { cell = kv.Key, requiredEaten = kv.Value.RequiredEaten });

            undoStack.Push(snap);
        }

        /// <summary>
        /// [Untuk apa] Mengembalikan kondisi permainan tepat satu langkah ke belakang.
        /// [Untuk siapa] Dipanggil oleh LevelManager.Update() saat tombol Z ditekan.
        /// [Caranya bagaimana] Mengambil UndoSnapshot teratas dari undoStack, membersihkan objek papan saat ini, lalu memanggil SpawnState() dan memulihkan status crushed.
        /// </summary>
        public void Undo()
        {
            if (undoStack.Count == 0) return;

            PlaySfx(undoClip);

            UndoSnapshot snap = undoStack.Pop();
            ClearLevelObjects();
            IsFinished = false;
            IsCrushed = snap.isCrushed;
            eaten = snap.eaten;

            if (winPanel != null) winPanel.SetActive(false);
            if (crushPrompt != null) crushPrompt.SetActive(IsCrushed);

            SpawnState(snap.animals, snap.crates, snap.holes, snap.keyholes, snap.remaining, snap.snakeCells, snap.snakeDir);
            snake.SetCrushed(IsCrushed);
        }

        /// <summary>
        /// [Untuk apa] Menggeser semua tile hewan ke satu arah (gaya 2048), menggabungkan hewan bernilai sama, dan mendeteksi jika ular tergencet.
        /// [Untuk siapa] Dipanggil oleh LevelManager.Update() saat pemain menekan arah geser.
        /// [Caranya bagaimana] Melakukan iterasi grid dari sisi yang berlawanan dengan arah geser agar tile depan bergerak lebih dulu, mengecek batas/rintangan/merge satu kali per sel, memicu efek partikel & SFX, serta membatalkan snapshot Undo jika tidak ada tile yang bergerak.
        /// Animal Merge
        /// </summary>
        private void SlideTiles(Vector2Int dir)
        {
            PushUndoSnapshot();

            bool anyMoved = false;
            bool crushed = false;
            var merged = new HashSet<Vector2Int>();

            int startX = dir.x > 0 ? grid.Size.x - 1 : 0;
            int endX = dir.x > 0 ? -1 : grid.Size.x;
            int stepX = dir.x > 0 ? -1 : 1;

            int startY = dir.y > 0 ? grid.Size.y - 1 : 0;
            int endY = dir.y > 0 ? -1 : grid.Size.y;
            int stepY = dir.y > 0 ? -1 : 1;

            for (int x = startX; x != endX; x += stepX)
            {
                for (int y = startY; y != endY; y += stepY)
                {
                    var cell = new Vector2Int(x, y);

                    if (!animals.TryGetValue(cell, out AnimalTile tile)) continue;

                    Vector2Int cur = cell;
                    AnimalTile mergeTarget = null;

                    while (true)
                    {
                        Vector2Int next = cur + dir;

                        if (!grid.InBounds(next)) break;
                        if (holes.ContainsKey(next) || keyholes.ContainsKey(next) || crates.ContainsKey(next)) break;

                        if (animals.TryGetValue(next, out AnimalTile other))
                        {
                            if (other.Number == tile.Number && !merged.Contains(next))
                            {
                                cur = next;
                                mergeTarget = other;
                                if (snake.ContainsCell(next)) crushed = true;
                            }
                            else
                            {
                                Effects2D.SpawnBump(grid.CellToWorld(next) - (Vector3)(Vector2)dir * 0.4f);
                                PlaySfx(bumpClip);
                            }
                            break;
                        }

                        cur = next;
                        if (snake.ContainsCell(next)) crushed = true;
                    }

                    if (cur == cell) continue;
                    anyMoved = true;
                    animals.Remove(cell);

                    if (mergeTarget != null)
                    {
                        merged.Add(cur);

                        int newNumber = tile.Number * 2;
                        dynamicObjects.Remove(tile.gameObject);
                        Destroy(tile.gameObject);
                        mergeTarget.Upgrade(newNumber, GetSpriteForNumber(newNumber));
                        Effects2D.SpawnMerge(grid.CellToWorld(cur));
                        PlaySfx(mergeClip);
                    }
                    else
                    {
                        animals[cur] = tile;
                        tile.SlideTo(cur, grid.CellToWorld(cur));
                    }
                }
            }

            if (!anyMoved)
            {
                undoStack.Pop();
                return;
            }

            PlaySfx(slideClip);

            if (crushed)
            {
                IsCrushed = true;
                snake.SetCrushed(true);
                if (crushPrompt != null) crushPrompt.SetActive(true);
            }
        }

        public AnimalTile GetAnimalAt(Vector2Int c) => animals.TryGetValue(c, out AnimalTile t) ? t : null;

        public bool HasCrateAt(Vector2Int c) => crates.ContainsKey(c);

        public bool IsBlockedByHoleOrKeyhole(Vector2Int c) =>
            holes.ContainsKey(c) || keyholes.ContainsKey(c);

        public bool CanEat(int number) => remaining.Contains(number);

        /// <summary>
        /// [Untuk apa] Mendorong peti ke sel berikutnya; jika jatuh ke lubang (Hole), peti dan lubang sama-sama hilang membentuk jalan baru.
        /// [Untuk siapa] Dipanggil oleh SnakeController.TryMove() saat kepala ular menabrak peti.
        /// [Caranya bagaimana] Memvalidasi sel tujuan bebas dari batas, hewan, peti lain, kunci, dan tubuh ular; jika ada lubang, hapus keduanya dan munculkan partikel, selain itu pindahkan peti.
        /// </summary>
        public bool TryPushCrate(Vector2Int crateCell, Vector2Int dir, List<Vector2Int> snakeCells)
        {
            Vector2Int target = crateCell + dir;

            if (!grid.InBounds(target)) return false;
            if (animals.ContainsKey(target) || crates.ContainsKey(target) || keyholes.ContainsKey(target))
                return false;
            if (snakeCells.Contains(target)) return false;

            CrateTile crate = crates[crateCell];
            crates.Remove(crateCell);

            if (holes.TryGetValue(target, out GameObject holeGo))
            {
                holes.Remove(target);
                Destroy(holeGo);
                Destroy(crate.gameObject);
                Effects2D.SpawnMerge(grid.CellToWorld(target));
                return true;
            }

            crate.MoveTo(target, grid.CellToWorld(target));
            crates[target] = crate;
            return true;
        }

        /// <summary>
        /// [Untuk apa] Memproses hewan yang dimakan ular, membuka kunci (Keyhole) jika syarat terpenuhi, dan memicu kemenangan jika semua target habis.
        /// [Untuk siapa] Dipanggil oleh SnakeController.TryMove() saat ular memakan AnimalTile yang valid.
        /// [Caranya bagaimana] Memutar SFX & partikel makan, menghapus hewan dari papan dan list remaining, memperbarui semua KeyholeTile, memperbarui UI, lalu menampilkan winPanel jika remaining kosong.
        /// </summary>
        public void Eat(AnimalTile t)
        {
            PlaySfx(eatClip);
            Effects2D.SpawnEat(t.transform.position);
            remaining.Remove(t.Number);
            animals.Remove(t.Cell);
            dynamicObjects.Remove(t.gameObject);
            Destroy(t.gameObject);
            eaten++;

            var unlocked = new List<Vector2Int>();

            foreach (var kv in keyholes)
            {
                kv.Value.UpdateProgress(eaten);
                if (eaten >= kv.Value.RequiredEaten)
                    unlocked.Add(kv.Key);
            }
            foreach (Vector2Int cell in unlocked)
            {
                Destroy(keyholes[cell].gameObject);
                keyholes.Remove(cell);
            }

            UpdateGoalAndProgressUI();

            if (remaining.Count == 0)
            {
                IsFinished = true;

                bool hasNext = currentLevelIndex + 1 < levels.Length;

                if (winText != null)
                    winText.text = hasNext ? "Level Complete!" : "All Levels Complete!";
                if (nextLevelButtonText != null)
                    nextLevelButtonText.text = hasNext ? "Next Level" : "Play Again";
                if (winPanel != null)
                    winPanel.SetActive(true);
                    PlaySfx(winClip);
            }
        }

        /// <summary>
        /// [Untuk apa] Memperbarui seluruh tampilan kartu target ("Can eat these") dan bar segmen progres pada HUD.
        /// [Untuk siapa] Dipanggil oleh SpawnState() dan Eat().
        /// [Caranya bagaimana] Memanggil RebuildTargetPills() untuk menampilkan ikon angka unik yang masih perlu dimakan dan RebuildProgressSegments() untuk ikon progres.
        /// </summary>
        private void UpdateGoalAndProgressUI()
        {
            if (activeData == null) return;

            if (targetRow != null && targetPillSprite != null)
            {
                if (goalText != null) goalText.text = PlayerPrefs.GetInt("LanguageIndex", 0) == 1 ? "Bisa dimakan" : "Can eat these";
                RebuildTargetPills();
            }
            else if (goalText != null)
            {
                string header = PlayerPrefs.GetInt("LanguageIndex", 0) == 1 ? "Bisa dimakan\n" : "Can eat these\n";
                goalText.text = header + string.Join("  ", remaining);
            }

            if (progressSegmentsParent != null && segmentEmptySprite != null && segmentFilledSprite != null)
                RebuildProgressSegments();

            if (progressText != null)
            {
                progressText.text = eaten + "/" + activeData.goalNumbers.Length;
                progressText.color = remaining.Count == 0
                    ? new Color(0.22f, 0.55f, 0.22f, 1f)
                    : new Color(0.2f, 0.16f, 0.12f, 1f);
            }
        }

        /// <summary>
        /// [Untuk apa] Membangun ulang deretan pil angka target unik di HUD agar pemain tahu angka hewan apa saja yang bisa dimakan.
        /// [Untuk siapa] Dipanggil oleh UpdateGoalAndProgressUI().
        /// [Caranya bagaimana] Menghapus child lama di targetRow, menyaring angka unik dari remaining dan mengurutkannya, lalu membuat GameObject Image + TMP_Text berwarna sesuai tier.
        /// </summary>
        private void RebuildTargetPills()
        {
            for (int i = targetRow.childCount - 1; i >= 0; i--)
                Destroy(targetRow.GetChild(i).gameObject);

            var uniqueTargets = new List<int>();

            foreach (int num in remaining)
            {
                if (!uniqueTargets.Contains(num))
                    uniqueTargets.Add(num);
            }
            uniqueTargets.Sort();

            foreach (int num in uniqueTargets)
            {
                var pillGo = new GameObject("TargetPill_" + num);
                pillGo.transform.SetParent(targetRow, false);
                var rect = pillGo.AddComponent<RectTransform>();
                rect.sizeDelta = new Vector2(52f, 52f);

                var img = pillGo.AddComponent<Image>();
                img.sprite = targetPillSprite;
                img.color = GetTierColor(num);

                var txtGo = new GameObject("NumberText");
                txtGo.transform.SetParent(pillGo.transform, false);
                var txtRect = txtGo.AddComponent<RectTransform>();
                txtRect.anchorMin = Vector2.zero;
                txtRect.anchorMax = Vector2.one;
                txtRect.offsetMin = Vector2.zero;
                txtRect.offsetMax = Vector2.zero;

                var tmp = txtGo.AddComponent<TextMeshProUGUI>();

                if (goalText != null) tmp.font = goalText.font;
                tmp.fontSize = num >= 100 ? 20f : 26f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.23f, 0.15f, 0.09f, 1f);
                tmp.text = num.ToString();
            }
        }

        /// <summary>
        /// [Untuk apa] Membangun ulang kotak segmen progres makan di kartu target HUD.
        /// [Untuk siapa] Dipanggil oleh UpdateGoalAndProgressUI().
        /// [Caranya bagaimana] Menghapus segmen lama lalu membuat Image sebanyak total goalNumbers dengan sprite terisi untuk indeks < eaten.
        /// </summary>
        private void RebuildProgressSegments()
        {
            for (int i = progressSegmentsParent.childCount - 1; i >= 0; i--)
                Destroy(progressSegmentsParent.GetChild(i).gameObject);

            int total = activeData.goalNumbers.Length;

            for (int i = 0; i < total; i++)
            {
                var segGo = new GameObject("Segment_" + (i + 1));
                segGo.transform.SetParent(progressSegmentsParent, false);
                var rect = segGo.AddComponent<RectTransform>();
                rect.sizeDelta = new Vector2(26f, 26f);

                var img = segGo.AddComponent<Image>();
                img.sprite = i < eaten ? segmentFilledSprite : segmentEmptySprite;
                img.preserveAspect = true;
            }
        }

        /// <summary>
        /// [Untuk apa] Mengembalikan palet warna khas 2048 untuk tiap angka tier hewan pada pil target HUD.
        /// [Untuk siapa] Dipanggil oleh RebuildTargetPills().
        /// [Caranya bagaimana] Menggunakan switch-case dari angka 2 hingga 2048 untuk mengembalikan nilai Color32.
        /// </summary>
        private static Color GetTierColor(int number)
        {
            switch (number)
            {
                case 2: return new Color32(238, 228, 218, 255);
                case 4: return new Color32(230, 210, 181, 255);
                case 8: return new Color32(242, 177, 121, 255);
                case 16: return new Color32(245, 149, 99, 255);
                case 32: return new Color32(246, 124, 95, 255);
                case 64: return new Color32(246, 94, 59, 255);
                case 128: return new Color32(237, 207, 114, 255);
                case 256: return new Color32(237, 204, 97, 255);
                case 512: return new Color32(237, 200, 80, 255);
                case 1024: return new Color32(226, 108, 173, 255);
                default: return new Color32(237, 194, 46, 255);
            }
        }

        /// <summary>
        /// [Untuk apa] Berpindah ke level berikutnya atau mengulang dari Level 1 setelah semua level tamat.
        /// [Untuk siapa] Dipanggil saat tombol Next Level / Play Again di WinPanel diklik.
        /// [Caranya bagaimana] Menghitung currentLevelIndex + 1 dan memanggil LoadLevel() dengan fallback ke indeks 0.
        /// </summary>
        private void OnNextOrMenuClicked()
        {
            int nextIndex = currentLevelIndex + 1;
            LoadLevel(nextIndex < levels.Length ? nextIndex : 0);
        }
    }
}