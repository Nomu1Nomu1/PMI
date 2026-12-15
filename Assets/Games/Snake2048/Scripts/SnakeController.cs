using System.Collections.Generic;
using UnityEngine;

namespace Snake2048
{
    /// <summary>
    /// [Untuk apa] Mengatur pergerakan ular berbasis grid, antrean input (input buffering), tabrakan, makan hewan, dorong peti, dan render tubuh ular.
    /// [Untuk siapa] Dipakai oleh LevelManager untuk spawn/reset ular serta berinteraksi dengan GridManager dan LevelManager saat bergerak.
    /// [Caranya bagaimana] Menyimpan daftar sel ular dari kepala ke ekor (cells[0] = kepala), menganimasikan perpindahan dengan SmoothStep Lerp, dan menggambar tubuh mulus memakai LineRenderer.
    /// </summary>
    public class SnakeController : MonoBehaviour
    {
        [SerializeField] private GridManager grid;
        [SerializeField] private LevelManager level;
        [SerializeField] private Transform head;
        [SerializeField] private Transform bodyPrefab;
        [SerializeField] private Transform tailPrefab;

        [Header("Audio")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip moveClip;
        [SerializeField] private float moveDuration = 0.10f;

        private readonly List<Vector2Int> cells = new List<Vector2Int>();   // [0] = head
        private readonly List<Transform> segments = new List<Transform>();
        private readonly List<Vector3> fromPositions = new List<Vector3>();
        private readonly List<Vector3> toPositions = new List<Vector3>();

        private LineRenderer bodyLine;
        private Vector3 headBaseScale = Vector3.one;
        private Quaternion targetHeadRot = Quaternion.identity;
        private Quaternion startHeadRot = Quaternion.identity;
        private Vector2Int facingDir = Vector2Int.down;
        private float moveTimer;
        private bool isMoving;
        private Vector2Int? queuedDir;
        private float punchTimer;

        public bool IsMoving => isMoving;
        public Vector2Int FacingDir => facingDir;
        public List<Vector2Int> Cells => cells;





        /// <summary>
        /// [Untuk apa] Menyimpan skala awal kepala ular dan memastikan komponen LineRenderer tubuh siap dipakai.
        /// [Untuk siapa] Dipanggil otomatis oleh Unity saat objek Snake aktif.
        /// [Caranya bagaimana] Mencatat head.localScale ke headBaseScale lalu memanggil EnsureBodyLine().
        /// </summary>
        private void Awake()
        {
            if (head != null) headBaseScale = head.localScale;
            EnsureBodyLine();
        }





        /// <summary>
        /// [Untuk apa] Membuat dan mengonfigurasi LineRenderer agar tubuh ular tampil menyambung mulus dengan gradasi warna hijau.
        /// [Untuk siapa] Dipanggil oleh Awake() dan Init().
        /// [Caranya bagaimana] Mengatur lebar awal/akhir (0.62 -> 0.28), sudut membulat (numCapVertices/numCornerVertices = 10), sorting layer S2048_Snake, material Sprites/Default, dan gradasi warna hijau.
        /// </summary>
        private void EnsureBodyLine()
        {
            if (bodyLine != null) return;
            bodyLine = GetComponent<LineRenderer>();
            if (bodyLine == null) bodyLine = gameObject.AddComponent<LineRenderer>();

            bodyLine.useWorldSpace = true;
            bodyLine.numCapVertices = 10;
            bodyLine.numCornerVertices = 10;
            bodyLine.startWidth = 0.62f;
            bodyLine.endWidth = 0.28f;
            bodyLine.sortingLayerName = "S2048_Snake";
            bodyLine.sortingOrder = 0;





            Shader shader = Shader.Find("Sprites/Default");




            if (shader != null) bodyLine.material = new Material(shader);





            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.41f, 0.64f, 0.20f), 0f),
                    new GradientColorKey(new Color(0.32f, 0.54f, 0.16f), 0.5f),
                    new GradientColorKey(new Color(0.41f, 0.64f, 0.20f), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            bodyLine.colorGradient = grad;
        }





        /// <summary>
        /// [Untuk apa] Mereset dan menempatkan ular di papan sesuai konfigurasi level atau snapshot Undo.
        /// [Untuk siapa] Dipanggil oleh LevelManager.SpawnState().
        /// [Caranya bagaimana] Menghancurkan segmen lama, mengisi list cells (dibalik dari tail-to-head menjadi head-to-tail), merotasi kepala ke startDir, membuat anchor segmen, lalu memperbarui LineRenderer.
        /// </summary>
        public void Init(Vector2Int[] startCells, Vector2Int startDir)
        {
            EnsureBodyLine();

            foreach (Transform seg in segments)
                if (seg != null) Destroy(seg.gameObject);
            segments.Clear();
            fromPositions.Clear();
            toPositions.Clear();
            cells.Clear();

            for (int i = startCells.Length - 1; i >= 0; i--)
                cells.Add(startCells[i]);

            isMoving = false;
            queuedDir = null;
            punchTimer = 0f;

            facingDir = startDir == Vector2Int.zero ? Vector2Int.down : startDir;




            float angle = DirectionToAngle(facingDir);
            targetHeadRot = Quaternion.Euler(0f, 0f, angle);
            startHeadRot = targetHeadRot;

            head.gameObject.SetActive(true);
            head.rotation = targetHeadRot;
            head.localScale = headBaseScale;
            head.position = grid.CellToWorld(cells[0]);

            for (int i = 1; i < cells.Count; i++)
                segments.Add(CreateSegmentAnchor(grid.CellToWorld(cells[i])));

            UpdateBodyLine();
        }





        /// <summary>
        /// [Untuk apa] Membuat Transform jangkar tak terlihat untuk melacak posisi dunia tiap segmen tubuh ular selama animasi.
        /// [Untuk siapa] Dipanggil oleh Init() dan TryMove() saat ular memanjang.
        /// [Caranya bagaimana] Membuat GameObject kosong "SegAnchor" sebagai child Snake di posisi dunia tertentu.
        /// </summary>
        private Transform CreateSegmentAnchor(Vector3 pos)
        {
            var go = new GameObject("SegAnchor");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            return go.transform;
        }





        /// <summary>
        /// [Untuk apa] Mengecek apakah suatu sel grid sedang ditempati oleh bagian tubuh ular.
        /// [Untuk siapa] Dipanggil oleh LevelManager.SlideTiles() untuk mendeteksi apakah ular tergencet tile yang bergeser.
        /// [Caranya bagaimana] Memeriksa keberadaan koordinat c di dalam list cells.
        /// </summary>
        public bool ContainsCell(Vector2Int c) => cells.Contains(c);





        /// <summary>
        /// [Untuk apa] Menyembunyikan atau menampilkan kembali kepala dan garis tubuh ular saat status tergencet (Crushed) berubah.
        /// [Untuk siapa] Dipanggil oleh LevelManager.SlideTiles() dan LevelManager.Undo().
        /// [Caranya bagaimana] Mengatur SetActive pada head dan enabled pada bodyLine berlawanan dengan nilai crushed.
        /// </summary>
        public void SetCrushed(bool crushed)
        {
            head.gameObject.SetActive(!crushed);
            if (bodyLine != null) bodyLine.enabled = !crushed;
        }





        /// <summary>
        /// [Untuk apa] Membaca input gerak ular, menginterpolasi animasi langkah ular, dan menjalankan efek punch kepala setelah makan.
        /// [Untuk siapa] Dipanggil otomatis oleh Unity setiap frame.
        /// [Caranya bagaimana] Menampung input ke queuedDir jika sedang bergerak, melakukan Lerp posisi & Slerp rotasi kepala memakai kurva SmoothStep selama moveDuration, lalu memicu TryMove() untuk input antrean berikutnya.
        /// </summary>
        private void Update()
        {
            if (level.IsInputBlocked || level.IsCrushed) return;





            Vector2Int input = ReadSnakeInput();




            if (input != Vector2Int.zero)
            {
                if (isMoving) queuedDir = input;
                else TryMove(input);
            }

            if (isMoving)
            {
                moveTimer += Time.deltaTime;




                float t = Mathf.Clamp01(moveTimer / moveDuration);
                float eased = t * t * (3f - 2f * t);

                head.position = Vector3.Lerp(fromPositions[0], toPositions[0], eased);
                head.rotation = Quaternion.Slerp(startHeadRot, targetHeadRot, Mathf.Clamp01(t * 2f));

                for (int i = 0; i < segments.Count; i++)
                    segments[i].position = Vector3.Lerp(fromPositions[i + 1], toPositions[i + 1], eased);

                UpdateBodyLine();

                if (t >= 1f)
                {
                    isMoving = false;
                    if (queuedDir.HasValue)
                    {
                        Vector2Int nextDir = queuedDir.Value;
                        queuedDir = null;
                        TryMove(nextDir);
                    }
                }
            }

            if (punchTimer > 0f)
            {
                punchTimer = Mathf.Max(0f, punchTimer - Time.deltaTime);
                float p = punchTimer / 0.16f;
                head.localScale = headBaseScale * (1f + Mathf.Sin(p * Mathf.PI) * 0.18f);
            }
            else if (head.localScale != headBaseScale)
            {
                head.localScale = headBaseScale;
            }
        }





        /// <summary>
        /// [Untuk apa] Menyinkronkan titik-titik vertex LineRenderer dengan posisi kepala dan semua anchor segmen saat ini.
        /// [Untuk siapa] Dipanggil oleh Init() dan Update() selama ular bergerak.
        /// [Caranya bagaimana] Mengatur positionCount = 1 + segments.Count lalu menyalin posisi head dan tiap segmen ke LineRenderer.
        /// </summary>
        private void UpdateBodyLine()
        {
            if (bodyLine == null || cells.Count == 0) return;
            bodyLine.enabled = true;
            bodyLine.positionCount = 1 + segments.Count;
            bodyLine.SetPosition(0, head.position);
            for (int i = 0; i < segments.Count; i++)
                bodyLine.SetPosition(i + 1, segments[i].position);
        }





        /// <summary>
        /// [Untuk apa] Membaca tombol arah gerak ular dari keyboard (W/A/S/D).
        /// [Untuk siapa] Dipanggil oleh SnakeController.Update().
        /// [Caranya bagaimana] Mengembalikan vektor arah satuan Vector2Int sesuai tombol WASD yang ditekan pada frame ini.
        /// </summary>
        private static Vector2Int ReadSnakeInput()
        {
            if (Input.GetKeyDown(KeyCode.W)) return Vector2Int.up;
            if (Input.GetKeyDown(KeyCode.S)) return Vector2Int.down;
            if (Input.GetKeyDown(KeyCode.A)) return Vector2Int.left;
            if (Input.GetKeyDown(KeyCode.D)) return Vector2Int.right;
            return Vector2Int.zero;
        }





        /// <summary>
        /// [Untuk apa] Memvalidasi dan mengeksekusi satu langkah gerakan ular ke arah dir.
        /// [Untuk siapa] Dipanggil oleh SnakeController.Update() baik langsung maupun dari antrean input.
        /// [Caranya bagaimana] Mengecek batas papan, lubang/kunci, hewan (boleh dimakan atau bump), tubuh sendiri, dan peti yang didorong; jika valid, menyimpan UndoSnapshot, memanjangkan/menggeser list cells, dan memulai animasi gerak + SFX.
        /// </summary>
        private void TryMove(Vector2Int dir)
        {
            if (level.IsFinished || level.IsInputBlocked || level.IsCrushed) return;





            Vector2Int next = cells[0] + dir;




            if (!grid.InBounds(next)) return;
            if (level.IsBlockedByHoleOrKeyhole(next)) return;





            AnimalTile animal = level.GetAnimalAt(next);
            bool grow = animal != null;




            if (grow && !level.CanEat(animal.Number))
            {
                Effects2D.SpawnBump(grid.CellToWorld(next));
                return;
            }





            int solid = grow ? cells.Count : cells.Count - 1;




            for (int i = 0; i < solid; i++)
                if (cells[i] == next) return;

            if (level.HasCrateAt(next) && !level.TryPushCrate(next, dir, cells))
                return;

            level.PushUndoSnapshot();

            fromPositions.Clear();
            fromPositions.Add(head.position);
            for (int i = 0; i < segments.Count; i++)
                fromPositions.Add(segments[i].position);

            if (grow)
            {
                level.Eat(animal);
                punchTimer = 0.16f;




                Vector3 tailStart = segments.Count > 0 ? segments[segments.Count - 1].position : head.position;
                segments.Add(CreateSegmentAnchor(tailStart));
                fromPositions.Add(tailStart);
            }

            cells.Insert(0, next);
            if (!grow) cells.RemoveAt(cells.Count - 1);

            toPositions.Clear();
            for (int i = 0; i < cells.Count; i++)
                toPositions.Add(grid.CellToWorld(cells[i]));

            facingDir = dir;
            startHeadRot = head.rotation;
            targetHeadRot = Quaternion.Euler(0f, 0f, DirectionToAngle(dir));
            moveTimer = 0f;
            isMoving = true;
            if (sfxSource != null && moveClip != null)
                sfxSource.PlayOneShot(moveClip);
        }





        /// <summary>
        /// [Untuk apa] Mengonversi arah grid 2D menjadi sudut rotasi Z sprite kepala ular.
        /// [Untuk siapa] Dipanggil oleh Init() dan TryMove().
        /// [Caranya bagaimana] Memetakan arah bawah ke 0° (orientasi default sprite), kanan 90°, atas 180°, dan kiri -90°.
        /// </summary>
        private static float DirectionToAngle(Vector2Int dir)
        {
            if (dir == Vector2Int.down) return 0f;
            if (dir == Vector2Int.right) return 90f;
            if (dir == Vector2Int.up) return 180f;
            if (dir == Vector2Int.left) return -90f;
            return 0f;
        }
    }
}