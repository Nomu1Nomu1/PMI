using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snake2048
{
    public class LevelManager : MonoBehaviour
    {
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
        [SerializeField] private GameObject crushPrompt;
        [SerializeField] private GameObject winPanel;
        [SerializeField] private TMP_Text winText;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private TMP_Text nextLevelButtonText;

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

        private void Start()
        {
            if (nextLevelButton != null)
                nextLevelButton.onClick.AddListener(OnNextOrMenuClicked);

            if (levels != null && levels.Length > 0)
                LoadLevel(0);
        }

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

        private static Vector2Int ReadSlideInput()
        {
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.I)) return Vector2Int.up;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.K)) return Vector2Int.down;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.J)) return Vector2Int.left;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.L)) return Vector2Int.right;
            return Vector2Int.zero;
        }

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

        private Sprite GetSpriteForNumber(int number)
        {
            int idx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Log(number, 2)) - 1, 0, tierSprites.Length - 1);
            return tierSprites[idx];
        }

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

        public void Undo()
        {
            if (undoStack.Count == 0) return;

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

        public void Eat(AnimalTile t)
        {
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
            }
        }

        private void UpdateGoalAndProgressUI()
        {
            if (goalText != null && activeData != null)
                goalText.text = "Can eat these\n" + string.Join("  ", remaining);
            if (progressText != null && activeData != null)
            {
                progressText.text = eaten + "/" + activeData.goalNumbers.Length;
                progressText.color = remaining.Count == 0
                    ? new Color(0.22f, 0.55f, 0.22f, 1f)
                    : new Color(0.2f, 0.16f, 0.12f, 1f);
            }
        }

        private void OnNextOrMenuClicked()
        {
            int nextIndex = currentLevelIndex + 1;
            LoadLevel(nextIndex < levels.Length ? nextIndex : 0);
        }
    }
}
