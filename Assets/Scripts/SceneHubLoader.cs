using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// [Untuk apa] Pengelola perpindahan scene (jembatan penghubung) antara Hub Menu Utama dan masing-masing game (Maze, AC_Snake2D, Snake2048), serta tombol keluar aplikasi.
/// [Untuk siapa] Dipasang pada GameObject "HubController" di scene HubMainMenu, lalu dipanggil melalui event OnClick() tombol-tombol UI (Card_Maze, Card_Snake2D, Card_Snake2048, Quit, dan tombol Back to Hub di tiap game).
/// [Caranya bagaimana] Menggunakan UnityEngine.SceneManagement.SceneManager untuk memuat scene berdasarkan nama yang terdaftar di Build Settings, sambil memastikan Time.timeScale di-reset ke 1f.
/// </summary>
public class SceneHubLoader : MonoBehaviour
{
    /// <summary>
    /// [Untuk apa] Membuka scene game tujuan sesuai nama scene yang dikirim dari tombol kartu game.
    /// [Untuk siapa] Dipanggil oleh event Button.onClick pada Card_Maze ("MazeMainMenu"), Card_Snake2D ("AC_Snake2D"), dan Card_Snake2048 ("Snake2048Main").
    /// [Caranya bagaimana] Mengembalikan Time.timeScale ke 1f (antisipasi jika game sebelumnya sempat di-pause) lalu memanggil SceneManager.LoadScene(sceneName).
    /// </summary>
    public void LoadSceneByName(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    /// <summary>
    /// [Untuk apa] Mengembalikan pemain dari scene game manapun kembali ke layar Hub Menu Utama.
    /// [Untuk siapa] Dipanggil oleh tombol "Back to Hub" / "Menu Utama" di dalam masing-masing game (jika dihubungkan ke SceneHubLoader).
    /// [Caranya bagaimana] Mereset Time.timeScale = 1f agar game tidak macet dalam kondisi pause, lalu memuat scene "HubMainMenu".
    /// </summary>
    public void BackToHub()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("HubMainMenu");
    }

    /// <summary>
    /// [Untuk apa] Menutup aplikasi game secara bersih.
    /// [Untuk siapa] Dipanggil oleh event Button.onClick pada tombol "Quit" di scene HubMainMenu.
    /// [Caranya bagaimana] Memanggil Application.Quit() (aktif pada hasil build standalone/mobile; di Unity Editor tidak menutup Editor).
    /// </summary>
    public void QuitGame()
    {
        Application.Quit();
    }
}