# Panduan Lengkap Hub Penghubung Game (`HubMainMenu`)

Dokumen ini menjelaskan cara kerja, aset, struktur scene, pengaturan **Build Settings**, serta langkah membuat ulang bagian **Hub** yang menghubungkan seluruh game (**Maze**, **AC_Snake2D**, dan **Snake2048**) di project Unity ini.

---

## 1. Struktur File & Aset Hub

- **Script:** `Assets/Scripts/SceneHubLoader.cs`
- **Scene Utama Hub:** `Assets/Scenes/HubMainMenu.unity`
- **Aset UI Hub (`Assets/Art/HubUI/`):**
  - `hub_bg.png` — Gambar latar belakang layar Hub Menu Utama
  - `card_maze.png` — Thumbnail/kartu untuk game **Maze**
  - `card_snake2d.png` — Thumbnail/kartu untuk game **AC_Snake2D**
  - `card_snake2048.png` — Thumbnail/kartu untuk game **Snake2048**
  - `ui_button_panel.png` — Latar tombol (dipakai pada tombol `Quit`)
- **Konfigurasi Build:** `ProjectSettings/EditorBuildSettings.asset`

---

## 2. Pengaturan Build Settings (Wajib Agar Scene Bisa Dipanggil)

Agar `SceneManager.LoadScene(sceneName)` di `SceneHubLoader.cs` bisa membuka setiap game, semua scene **harus** didaftarkan di `File > Build Settings > Scenes In Build`:

| Index | Path Scene | Keterangan |
| :--- | :--- | :--- |
| `0` | `Assets/Scenes/HubMainMenu.unity` | Scene awal saat game dijalankan |
| `1` | `Assets/Games/Maze/Scenes/MazeMainMenu.unity` | Menu utama game Maze |
| `2` | `Assets/Games/Maze/Scenes/MazeMain.unity` | Gameplay game Maze |
| `3` | `Assets/Games/AC_Snake2D/Scenes/AC_Snake2D.unity` | Scene game AC_Snake2D |
| `4` | `Assets/Games/Snake2048/Scenes/Snake2048Main.unity` | Scene game Snake2048 |

> **Catatan:** Pastikan `HubMainMenu.unity` berada di **urutan ke-0 (paling atas)** supaya saat project di-build, aplikasi langsung membuka layar Hub terlebih dahulu.

---

## 3. Cara Kerja Script Penghubung (`SceneHubLoader.cs`)

Script `SceneHubLoader` dipasang pada GameObject `HubController` di scene `HubMainMenu.unity` dan menyediakan 3 fungsi `public` yang dihubungkan langsung lewat Inspector (`Button > On Click()`):

1. **`LoadSceneByName(string sceneName)`**
   - Mereset `Time.timeScale = 1f;` (menjaga agar waktu game tidak tetap membeku jika pemain baru keluar dari game yang sedang *Pause*).
   - Memanggil `SceneManager.LoadScene(sceneName);` sesuai parameter string pada tombol.
2. **`BackToHub()`**
   - Mereset `Time.timeScale = 1f;` lalu memanggil `SceneManager.LoadScene("HubMainMenu");` untuk kembali ke menu Hub.
3. **`QuitGame()`**
   - Memanggil `Application.Quit();` untuk menutup aplikasi pada hasil build.

---

## 4. Cara Membuat Scene `HubMainMenu.unity`

1. **Siapkan Aset Sprite (`Assets/Art/HubUI/`)**:
   - Import kelima file `.png` di `Assets/Art/HubUI/` dengan **Texture Type: `Sprite (2D and UI)`**.
2. **Buat Scene & Objek Dasar**:
   - Buat scene baru `Assets/Scenes/HubMainMenu.unity`.
   - Pastikan ada `Main Camera` dan `EventSystem`.
   - Buat GameObject kosong bernama **`HubController`**, lalu tambahkan komponen script **`SceneHubLoader`**.
3. **Buat `Canvas` UI**:
   - Tambahkan `Canvas` dengan `CanvasScaler` mode **`Scale With Screen Size`** dan **`Reference Resolution: 1920 x 1080`**.
4. **Susun Hierarki UI di dalam `Canvas`**:
   - **`Background`**: `Image` full-screen menggunakan sprite `hub_bg.png`.
   - **`PilihGame`**: `TextMeshProUGUI` sebagai judul/instruksi pemilihan game.
   - **`GameCardsRow`**: Container (misalnya dengan `HorizontalLayoutGroup`) berisi 3 kartu tombol:
     - **`Card_Maze`** (`Button` + `Image`): di dalamnya ada `Thumbnail` (`card_maze.png`) dan `Text (TMP)`.
       - `On Click()` → seret `HubController` → pilih `SceneHubLoader.LoadSceneByName` → isi parameter string: **`MazeMainMenu`**.
     - **`Card_Snake2D`** (`Button` + `Image`): di dalamnya ada `Thumbnail` (`card_snake2d.png`) dan `Text (TMP)`.
       - `On Click()` → seret `HubController` → pilih `SceneHubLoader.LoadSceneByName` → isi parameter string: **`AC_Snake2D`**.
     - **`Card_Snake2048`** (`Button` + `Image`): di dalamnya ada `Thumbnail` (`card_snake2048.png`) dan `Text (TMP)`.
       - `On Click()` → seret `HubController` → pilih `SceneHubLoader.LoadSceneByName` → isi parameter string: **`Snake2048Main`**.
   - **`Quit`**: `Button` + `Image` (`ui_button_panel.png`) dengan child `Text (TMP)`.
     - `On Click()` → seret `HubController` → pilih `SceneHubLoader.QuitGame`.

---

## 5. Cara Menghubungkan Tombol "Kembali ke Hub" dari Dalam Game

Jika ingin menambahkan tombol kembali ke Hub di scene game mana pun (`Maze`, `AC_Snake2D`, atau `Snake2048`):
1. Pastikan `HubMainMenu.unity` sudah terdaftar di **Build Settings**.
2. Tambahkan komponen `SceneHubLoader` ke salah satu GameObject manager di scene game tersebut (atau buat GameObject baru `HubReturner`).
3. Pada tombol UI "Back to Hub" / "Menu Hub", hubungkan `On Click()` ke `SceneHubLoader.BackToHub()` (atau `LoadSceneByName("HubMainMenu")`).
