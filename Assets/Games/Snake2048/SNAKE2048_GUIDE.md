# Panduan Lengkap Project Game Snake2048 (2048Snake)

Dokumen ini menjelaskan seluruh struktur, aset, prefab, scene, UI, audio, sistem partikel, serta cara membangun ulang project **Snake2048** di Unity dari awal.

---

## 1. Struktur Folder Project

Seluruh file game berada di `Assets/Games/Snake2048/`:

- `Art/`
  - `Animals/` — 11 sprite hewan berurutan untuk kelipatan 2 (`tier_01_n2_squirrel.png` s.d. `tier_11_n2048_dragon.png`)
  - `Board/` — `cell.png` (petak papan)
  - `Decor/` — `boulders.png`, `bush.png`, `butterfly.png`, `flower_pink.png`, `flower_white.png`, `grass_texture.png`, `grass_tuft.png`, `mushroom.png`, `tree.png`
  - `Later/` — `crate.png`, `hole.png`, `key.png`
  - `Snake/` — `snake_head.png`, `snake_body.png`, `snake_tail.png`
  - `UI/` — `logo_204snake.png`, `pill_button.png`, `button.png`, `card_bg.png`, `card_docked_right.png`, `edge_tab_left.png`, `frame_square.png`, `gear_icon.png`, `arrow_back_icon.png`, `keycap.png`, `target_pill_bg.png`, `progress_segment_empty.png`, `progress_segment_filled.png`, `slider_track.png`, `slider_handle.png`, `checkbox_box.png`, `checkbox_check.png`, `arrow_stepper.png`, `icon_heart.png`, `icon_globe.png`
- `Audio/`
  - `Music/bgm_meadow.wav`
  - `Ambient/amb_meadow.wav`
  - `SFX/` — `sfx_bump.wav`, `sfx_eat.wav`, `sfx_merge.wav`, `sfx_move.wav`, `sfx_slide.wav`, `sfx_ui_click.wav`, `sfx_undo.wav`, `sfx_win.wav`
- `Fonts/SnakeOutlineMat.mat` — Material TextMeshPro dengan outline & shadow cokelat tua
- `Levels/` — `Level01.asset`, `Level02.asset`, `Level03.asset` (`LevelData` ScriptableObject)
- `Prefabs/` — `Animal.prefab`, `Cell.prefab`, `Crate.prefab`, `Hole.prefab`, `Keyhole.prefab`, `SnakeBody.prefab`, `SnakeTail.prefab`
- `Scenes/` — `Snake2048Main.unity` (dan `Main.unity` saat di-generate ulang oleh `Snake2048SceneBuilder`)
- `Scripts/` — 9 script runtime + `Editor/Snake2048SceneBuilder.cs`

---

## 2. Sorting Layers (Wajib Sebelum Build)

Di Unity (`Edit > Project Settings > Tags and Layers > Sorting Layers`, atau `ProjectSettings/TagManager.asset`), harus ada 4 layer berikut secara berurutan:

1. `S2048_Background` — Dekorasi alam (pohon, semak, batu, rumput, bunga, jamur, kupu-kupu)
2. `S2048_Board` — Petak papan (`Cell`) dan lubang (`Hole`)
3. `S2048_Animals` — Hewan (`Animal`), peti (`Crate`), gerbang kunci (`Keyhole`), beserta label angkanya
4. `S2048_Snake` — Kepala ular (`Head`), tubuh ular (`LineRenderer`), dan efek partikel (`Effects2D`)

---

## 3. Cara Mengonfigurasi Asset Sprite & Font

### A. Import Settings Sprite
Semua file `.png` di `Art/` diatur ke:
- **Texture Type:** `Sprite (2D and UI)`
- **Sprite Mode:** `Single`
- **Mesh Type:** `Full Rect`
- **Filter Mode:** `Bilinear`
- **Compression:** `None` (`Uncompressed`)
- **Pixels Per Unit (PPU):**
  - `512` untuk folder `Art/Animals`, `Art/Snake`, `Art/Board`
  - `128` untuk folder `Art/Decor`, `Art/UI`, `Art/Later`

### B. 9-Slice Borders untuk UI (`Sprite Editor > Border`)
Agar tombol dan kartu UI tidak melar saat diubah ukurannya, atur `Border` (`Left, Bottom, Right, Top` dalam pixel):
- `card_docked_right.png` → `(32, 32, 4, 32)`
- `edge_tab_left.png` → `(4, 32, 32, 32)`
- `pill_button.png` → `(32, 24, 32, 24)`
- `slider_track.png` → `(24, 12, 24, 12)`
- `card_bg.png` → `(32, 32, 32, 32)`
- `checkbox_box.png` → `(24, 24, 24, 24)`
- `keycap.png` → `(24, 24, 24, 24)`

### C. Material Outline Teks (`Fonts/SnakeOutlineMat.mat`)
1. Pastikan **TMP Essential Resources** sudah di-import (`Window > TextMeshPro > Import TMP Essential Resources`).
2. Duplikat material font default TMP ke `Assets/Games/Snake2048/Fonts/SnakeOutlineMat.mat`.
3. Aktifkan shader keyword `OUTLINE_ON` dan `UNDERLAY_ON` dengan nilai:
   - `_OutlineColor`: `RGBA(58, 36, 16, 255)`
   - `_OutlineWidth`: `0.26`
   - `_UnderlayColor`: `RGBA(40, 24, 10, 200)`
   - `_UnderlayOffsetX`: `0.4`, `_UnderlayOffsetY`: `-0.6`, `_UnderlayDilate`: `0.25`

---

## 4. Cara Membuat Semua Prefab (`Assets/Games/Snake2048/Prefabs/`)

1. **`Cell.prefab`**
   - Root `Cell`: `SpriteRenderer` pakai `cell.png`, warna `#52371A`, layer `S2048_Board`, order `0`.
   - Child `DirtRim`: `Scale (1.18, 1.18, 1)`, `SpriteRenderer` pakai `cell.png`, warna `#6B4A26`, layer `S2048_Board`, order `-1`.
2. **`SnakeBody.prefab`**
   - `Scale (0.62, 0.62, 1)`, `SpriteRenderer` pakai `snake_body.png`, layer `S2048_Snake`, order `0`.
3. **`SnakeTail.prefab`**
   - `Scale (0.62, 0.62, 1)`, `SpriteRenderer` pakai `snake_tail.png`, layer `S2048_Snake`, order `0`.
4. **`Animal.prefab`**
   - Root `Animal`: `Scale (0.9, 0.9, 1)`, `SpriteRenderer` (kosong, diisi saat spawn), layer `S2048_Animals`, order `0`, + komponen `AnimalTile`.
   - Child `NumberPill`: posisi `(0, -0.32, 0)`, `Scale (0.11, 0.16, 1)`, `SpriteRenderer` pakai `pill_button.png`, warna putih, layer `S2048_Animals`, order `1`.
   - Child `Label`: posisi `(0, -0.32, 0)`, `TextMeshPro` (3D world), fontSize `3.2`, Bold, Center, warna `RGBA(0.18, 0.12, 0.08, 1)`, layer `S2048_Animals`, order `2`.
   - Hubungkan `label` dan `spriteRenderer` ke `AnimalTile`.
5. **`Crate.prefab`**
   - Root `Crate`: `Scale (0.24, 0.24, 1)`, `SpriteRenderer` pakai `crate.png`, layer `S2048_Animals`, order `0`, + komponen `CrateTile`.
   - Child `Label`: posisi `(0, 0, 0)`, `TextMeshPro`, fontSize `12`, Center, warna hitam, layer `S2048_Animals`, order `1`. Hubungkan ke `CrateTile.label`.
6. **`Hole.prefab`**
   - Root `Hole`: `Scale (0.24, 0.24, 1)`, `SpriteRenderer` pakai `hole.png`, layer `S2048_Board`, order `1`.
7. **`Keyhole.prefab`**
   - Root `Keyhole`: `Scale (0.24, 0.24, 1)`, `SpriteRenderer` pakai `key.png`, layer `S2048_Animals`, order `0`, + komponen `KeyholeTile`.
   - Child `Label`: posisi `(0, 2.1, 0)`, `TextMeshPro`, fontSize `11`, Center, warna putih, layer `S2048_Animals`, order `2`. Hubungkan ke `KeyholeTile.label`.

---

## 5. Cara Membuat Level (`LevelData` ScriptableObject)

Buat lewat `Assets > Create > 2048Snake > Level` di folder `Levels/`:

- **`Level01.asset`**:
  - `levelName`: `"Level 1"`, `size`: `(3, 3)`, `cameraSize`: `3.2`
  - `snakeStartCells`: `(1,2), (1,1)` (urutan tail ke head), `snakeStartDir`: `Down (0, -1)`
  - `animals`: `(2,2)->2`, `(2,0)->4` | `goalNumbers`: `[2, 4]`
- **`Level02.asset`**:
  - `levelName`: `"Level 2"`, `size`: `(3, 5)`, `cameraSize`: `4.0`
  - `snakeStartCells`: `(1,0), (1,1)`, `snakeStartDir`: `Up (0, 1)`
  - `animals`: `(1,4)->2`, `(0,3)->2`, `(2,3)->2`, `(1,2)->2` | `goalNumbers`: `[4, 4]`
  - `blockedCells`: `(0,0), (2,0), (0,1), (2,1)`
- **`Level03.asset`**:
  - `levelName`: `"Level 3"`, `size`: `(5, 4)`, `cameraSize`: `4.0`
  - `snakeStartCells`: `(0,0), (0,1)`, `snakeStartDir`: `Up (0, 1)`
  - `animals`: `(2,3)->2`, `(3,3)->2`, `(4,0)->4`, `(4,3)->8` | `goalNumbers`: `[4, 8]`
  - `crates`: `(1,1)` (`number: 1`) | `holes`: `(2,1)` | `keyholes`: `(4,2)` (`requiredEaten: 1`)

---

## 6. Cara Membuat Scene Utama

### Cara Otomatis (Direkomendasikan)
Di Unity Editor, jalankan menu: **`2048Snake > Build Scene`**. Script `Snake2048SceneBuilder.cs` akan otomatis mengonfigurasi seluruh sprite, membuat 7 prefab, membuat `Level01-03`, merakit seluruh scene beserta UI & dekorasi, dan menyimpannya.

### Susunan Objek Scene (Manual)
1. **`Main Camera`** (`Tag: MainCamera`, posisi `(0, 0, -10)`): `Camera` Orthographic, `orthographicSize = 3.2`, `Clear Flags = Solid Color`, warna latar `#6E8A42`, + `AudioListener`.
2. **`EventSystem`**: `EventSystem` + `StandaloneInputModule`.
3. **`AudioManager`**: 3 komponen `AudioSource` (`volume = 0.5`):
   - Music: `bgm_meadow.wav` (`loop = true`, `playOnAwake = true`)
   - Ambient: `amb_meadow.wav` (`loop = true`, `playOnAwake = true`)
   - SFX: tanpa clip (`loop = false`, `playOnAwake = false`)
4. **`Game`**: Pasang `GridManager` (`cellPrefab`, `cellSize = 1.1`), `LevelManager` (isi `levels`, prefab, 11 `tierSprites`, referensi UI, dan 6 klip SFX), serta `MainMenuController` (isi panel, tombol, slider, toggle, dan 3 `AudioSource` + `sfx_ui_click`).
5. **`Snake`**: Pasang `SnakeController` (`moveDuration = 0.10`, `sfx_move.wav`).
   - Child `Head`: `Scale (0.9, 0.9, 1)`, `SpriteRenderer` pakai `snake_head.png`, layer `S2048_Snake`, order `1`.
   - `LineRenderer` tubuh ular dibuat otomatis saat runtime oleh `SnakeController.EnsureBodyLine()` (lebar `0.62 -> 0.28`, cap/corner vertices `10`, gradasi hijau, layer `S2048_Snake`, order `0`).
6. **`Canvas`** (`Screen Space - Overlay`, `Scale With Screen Size`, `1920x1080`, `GraphicRaycaster`):
   - `HudPanel`: `LevelTitleText`, `GoalCard` (docked kanan: `GoalText`, `TargetRow` HorizontalLayoutGroup, `Divider`, `ProgressSegments`, `ProgressText`), 4 baris `KeyHintRow` (`WASD`, `IJKL`, `Z`, `R`), `HudMenuButton` (kiri tengah + `GearIcon`), `CrushPrompt` (`[Z] Undo  [R] Restart`), dan `WinPanel` (`WinText` + `NextLevelButton`).
   - `MenuPanel`: background `#6E8A42`, `LogoImage` (`logo_204snake.png`), `SubtitleText` (`DEMO`), `VersionText` (`0.5`), tombol `Play`, `Settings`, `Credits`, ikon `HeartButton` & `GlobeButton`, serta `CreditsPanel`.
   - `SettingsPanel`: tombol kembali di tepi kiri (`CloseSettingsButton`), kartu tengah `SettingsCard` berisi `SfxRow`, `MusicRow`, `AmbientRow` (masing-masing `Slider` + `ValueText`), `SwapControlsRow`, `RapidInputsRow`, `LanguageRow` (`Prev/Next` stepper), dan `FullscreenRow`.
   - `PausePanel`: `ClosePauseButton`, `ResumeButton`, `PauseSettingsButton`, `TitleScreenButton`.
7. **Dekorasi (`S2048_Background`, order `0`)**:
   - `Tree_Left` `(-4.8, 1.8)` skala `1.8`, `Bush_Left` `(-4.8, -1.8)` skala `1.5`, `Boulders_Right` `(4.8, 1.8)` skala `1.7`, `Tree_Right` `(4.8, -1.8)` skala `2.0`, serta rumput, bunga pink/putih, jamur, dan kupu-kupu di sekitar papan (`x: ±2.5..3.4`, `y: ±0.2..2.4`, skala `0.25..0.35`).

---

## 7. Cara Membuat Partikel (`Effects2D.cs`)

Game ini **tidak menggunakan prefab ParticleSystem**. Seluruh partikel dibuat secara prosedural lewat kode di `Effects2D.cs`:

1. **Pembuatan Objek & Sistem (`Effects2D.SpawnBurst`)**:
   - Membuat `GameObject("ParticleBurst")` di posisi kejadian (`pos`), lalu menambahkan `ParticleSystem`.
   - Menghentikan sistem (`StopEmittingAndClear`) sebelum konfigurasi.
   - **Modul `Main`**: `duration = 0.1f`, `loop = false`, `playOnAwake = false`, `simulationSpace = World`, serta `MinMaxCurve` acak untuk `startLifetime` (`0.7x–1x`), `startSpeed` (`0.5x–1x`), `startSize` (`0.6x–1x`), dan `MinMaxGradient(colorA, colorB)`.
   - **Modul `Emission`**: 1 burst pada waktu `0f` sebanyak `count` partikel.
   - **Modul `Shape`**: `Circle` dengan `radius = 0.12f`.
   - **Modul `Size over Lifetime`**: `AnimationCurve` mengecil dari `1f` ke `0f` hingga partikel hilang halus.
   - **Renderer (`ParticleSystemRenderer`)**: `sortingLayerName = "S2048_Snake"`, `sortingOrder = 5` (tampil di atas ular dan hewan).
   - Memanggil `ps.Play()` lalu menjadwalkan `Object.Destroy(go, lifetime + 0.25f)`.

2. **Membuat Bentuk Partikel Bulat (`Effects2D.GetParticleMaterial`)**:
   - Tanpa tekstur kustom, partikel default Unity berbentuk kotak.
   - `GetParticleMaterial()` membuat `Material` dengan shader `Sprites/Default` (fallback `Particles/Standard Unlit`) dan menempelkan `Texture2D(32, 32, RGBA32)` hasil loop piksel yang menghitung jarak dari pusat `(15.5, 15.5)` dengan `alpha = 1f - SmoothStep(0.75f, 1f, dist)`, lalu menyimpannya di cache `cachedParticleMat`.

3. **3 Preset Partikel yang Digunakan**:
   - **`SpawnEat(pos)`** (saat makan hewan): 16 partikel, hijau `(0.45, 0.82, 0.28)` ke kuning `(1, 0.92, 0.45)`, speed `3.6`, size `0.20`, lifetime `0.42s`, gravity `0.8` (jatuh ke bawah).
   - **`SpawnMerge(pos)`** (saat merge 2048 / peti menutup lubang): 18 partikel, emas `(1, 0.86, 0.30)` ke putih, speed `4.2`, size `0.22`, lifetime `0.38s`, gravity `0` (menyebar rata).
   - **`SpawnBump(pos)`** (saat benturan gagal): 8 partikel, krem `(0.92, 0.86, 0.72)` ke cokelat `(0.75, 0.65, 0.50)`, speed `2.2`, size `0.14`, lifetime `0.24s`, gravity `0`.

---

## 8. Ringkasan Alur Script Runtime

- `MainMenuController`: Mengatur `MenuPanel`, `HudPanel`, `PausePanel`, `SettingsPanel`, `CreditsPanel`, bahasa (EN/ID), dan penyimpanan `PlayerPrefs`.
- `LevelManager`: Memuat `LevelData`, men-spawn objek level, menjalankan geser & merge 2048 (`IJKL`/Arrow), sistem `Undo` (`Z`) & `Restart` (`R`), dorong peti (`CrateTile`), buka kunci (`KeyholeTile`), serta kondisi menang.
- `SnakeController`: Mengatur gerak ular (`WASD`), input buffering, animasi `LineRenderer`, dan memanggil `LevelManager` untuk makan hewan atau mendorong peti.
- `GridManager`: Mengonversi koordinat grid ke posisi dunia (`CellToWorld`) dan validasi batas papan (`InBounds`).
- `AnimalTile`, `CrateTile`, `KeyholeTile`: Komponen visual dan animasi per objek di atas papan.
- `Effects2D`: Generator efek partikel 2D prosedural.
