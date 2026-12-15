using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snake2048
{
    /// <summary>
    /// [Untuk apa] Mengatur seluruh alur UI menu utama, HUD, pause, pengaturan (audio/kontrol/bahasa/fullscreen), dan panel kredit.
    /// [Untuk siapa] Dipakai oleh tombol-tombol UI Canvas dan berkoordinasi dengan LevelManager untuk memblokir input saat menu terbuka.
    /// [Caranya bagaimana] Menghubungkan listener tombol/slider/toggle di Start(), menyimpan preferensi ke PlayerPrefs, serta menerjemahkan teks UI antara Inggris dan Indonesia.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button hudSettingsButton;
        [SerializeField] private Button closePauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseSettingsButton;
        [SerializeField] private Button titleScreenButton;
        [SerializeField] private Button closeSettingsButton;
        [SerializeField] private Button closeCreditsButton;

        [Header("Settings Controls")]
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider ambientSlider;
        [SerializeField] private TMP_Text sfxValueText;
        [SerializeField] private TMP_Text musicValueText;
        [SerializeField] private TMP_Text ambientValueText;
        [SerializeField] private Toggle swapControlsToggle;
        [SerializeField] private Toggle rapidInputsToggle;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Button prevLanguageButton;
        [SerializeField] private Button nextLanguageButton;
        [SerializeField] private TMP_Text languageText;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource ambientSource;
        [SerializeField] private AudioClip uiClickClip;

        private static readonly string[] Languages = { "English", "Indonesia" };
        private int languageIndex;

        /// <summary>
        /// [Untuk apa] Menginisialisasi tampilan menu awal, mengaitkan semua event tombol, slider volume, toggle pengaturan, dan bahasa tersimpan.
        /// [Untuk siapa] Dipanggil otomatis oleh Unity saat scene dimulai.
        /// [Caranya bagaimana] Membuka menu utama via ShowMenu(true), lalu memanggil WireButton(), InitSlider(), InitToggle(), dan ApplyLanguage().
        /// </summary>
        private void Start()
        {
            ShowMenu(true);
            WireButton(playButton, OnPlay);
            WireButton(settingsButton, () => TogglePanel(settingsPanel));
            WireButton(creditsButton, () => TogglePanel(creditsPanel));
            WireButton(hudSettingsButton, () => TogglePause(true));
            WireButton(closePauseButton, () => TogglePause(false));
            WireButton(resumeButton, () => TogglePause(false));
            WireButton(pauseSettingsButton, () => TogglePanel(settingsPanel));
            WireButton(titleScreenButton, () => ShowMenu(true));
            WireButton(closeSettingsButton, () => { if (settingsPanel != null) settingsPanel.SetActive(false); });
            WireButton(closeCreditsButton, () => { if (creditsPanel != null) creditsPanel.SetActive(false); });

            InitSlider(sfxSlider, sfxValueText, sfxSource, "SfxVolume", 0.5f);
            InitSlider(musicSlider, musicValueText, musicSource, "MusicVolume", 0.5f);
            InitSlider(ambientSlider, ambientValueText, ambientSource, "AmbientVolume", 0.5f);

            InitToggle(swapControlsToggle, "SwapControls", false, null);
            InitToggle(rapidInputsToggle, "RapidInputs", false, null);
            InitToggle(fullscreenToggle, "Fullscreen", Screen.fullScreen, v => Screen.fullScreen = v);

            languageIndex = Mathf.Clamp(PlayerPrefs.GetInt("LanguageIndex", 0), 0, Languages.Length - 1);
            ApplyLanguage();
            WireButton(prevLanguageButton, () => StepLanguage(-1));
            WireButton(nextLanguageButton, () => StepLanguage(1));
        }

        /// <summary>
        /// [Untuk apa] Helper untuk memasang aksi klik tombol sekaligus memutar efek suara klik UI.
        /// [Untuk siapa] Dipanggil oleh MainMenuController.Start() untuk setiap tombol UI.
        /// [Caranya bagaimana] Menambahkan listener ke btn.onClick yang memutar uiClickClip via sfxSource lalu mengeksekusi action.
        /// </summary>
        private void WireButton(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.AddListener(() =>
            {
                if (sfxSource != null && uiClickClip != null) sfxSource.PlayOneShot(uiClickClip);
                action?.Invoke();
            });
        }

        /// <summary>
        /// [Untuk apa] Menginisialisasi slider volume audio (SFX/Music/Ambient) dan menyinkronkannya dengan PlayerPrefs serta AudioSource.
        /// [Untuk siapa] Dipanggil oleh MainMenuController.Start().
        /// [Caranya bagaimana] Memuat nilai tersimpan, mengatur volume awal dan teks persen (0-100), lalu menyimpan perubahan setiap slider digeser.
        /// </summary>
        private static void InitSlider(Slider slider, TMP_Text valueText, AudioSource source, string prefsKey, float defaultVal)
        {
            if (slider == null) return;

            float saved = PlayerPrefs.GetFloat(prefsKey, defaultVal);
            slider.value = saved;
            if (source != null) source.volume = saved;
            if (valueText != null) valueText.text = Mathf.RoundToInt(saved * 100f).ToString();

            slider.onValueChanged.AddListener(val =>
            {
                PlayerPrefs.SetFloat(prefsKey, val);
                if (source != null) source.volume = val;
                if (valueText != null) valueText.text = Mathf.RoundToInt(val * 100f).ToString();
            });
        }

        /// <summary>
        /// [Untuk apa] Menginisialisasi checkbox/toggle pengaturan (SwapControls, RapidInputs, Fullscreen) dan menyimpannya ke PlayerPrefs.
        /// [Untuk siapa] Dipanggil oleh MainMenuController.Start().
        /// [Caranya bagaimana] Membaca nilai integer 0/1 dari PlayerPrefs, menerapkan kondisi awal, lalu mendengarkan perubahan nilai toggle.
        /// </summary>
        private static void InitToggle(Toggle toggle, string prefsKey, bool defaultVal, UnityEngine.Events.UnityAction<bool> onChanged)
        {
            if (toggle == null) return;
            bool saved = PlayerPrefs.GetInt(prefsKey, defaultVal ? 1 : 0) == 1;
            toggle.isOn = saved;
            onChanged?.Invoke(saved);
            toggle.onValueChanged.AddListener(v =>
            {
                PlayerPrefs.SetInt(prefsKey, v ? 1 : 0);
                onChanged?.Invoke(v);
            });
        }

        /// <summary>
        /// [Untuk apa] Mengganti bahasa UI maju atau mundur secara melingkar (English <-> Indonesia).
        /// [Untuk siapa] Dipanggil oleh tombol panah bahasa (prevLanguageButton & nextLanguageButton).
        /// [Caranya bagaimana] Menggeser languageIndex dengan modulo jumlah bahasa, menyimpannya ke PlayerPrefs, lalu memanggil ApplyLanguage().
        /// </summary>
        private void StepLanguage(int delta)
        {
            languageIndex = (languageIndex + delta + Languages.Length) % Languages.Length;
            PlayerPrefs.SetInt("LanguageIndex", languageIndex);
            ApplyLanguage();
        }

        /// <summary>
        /// [Untuk apa] Memperbarui seluruh label tombol, judul panel pengaturan, dan teks HUD sesuai bahasa aktif.
        /// [Untuk siapa] Dipanggil oleh Start() dan StepLanguage().
        /// [Caranya bagaimana] Mengecek languageIndex == 1 (Indonesia) lalu memperbarui teks melalui SetButtonText() dan SetChildText().
        /// </summary>
        private void ApplyLanguage()
        {
            if (languageText != null)
                languageText.text = Languages[languageIndex];

            bool id = languageIndex == 1;
            SetButtonText(playButton, id ? "Main" : "Play");
            SetButtonText(settingsButton, id ? "Pengaturan" : "Settings");
            SetButtonText(creditsButton, id ? "Kredit" : "Credits");
            SetButtonText(resumeButton, id ? "Lanjut" : "Resume");
            SetButtonText(pauseSettingsButton, id ? "Pengaturan" : "Settings");
            SetButtonText(titleScreenButton, id ? "Menu Utama" : "Title screen");

            if (settingsPanel != null)
            {
                SetChildText(settingsPanel.transform, "SettingsCard/SettingsTitle", id ? "Pengaturan" : "Settings");
                SetChildText(settingsPanel.transform, "SettingsCard/SfxRow/Label", id ? "Volume SFX" : "SFX volume");
                SetChildText(settingsPanel.transform, "SettingsCard/MusicRow/Label", id ? "Volume Musik" : "Music volume");
                SetChildText(settingsPanel.transform, "SettingsCard/AmbientRow/Label", id ? "Volume Alam" : "Ambient volume");
                SetChildText(settingsPanel.transform, "SettingsCard/SwapControlsRow/Label", id ? "Tukar kontrol" : "Swap controls");
                SetChildText(settingsPanel.transform, "SettingsCard/RapidInputsRow/Label", id ? "Input cepat" : "Allow rapid inputs");
                SetChildText(settingsPanel.transform, "SettingsCard/LanguageRow/Label", id ? "Bahasa" : "Language");
                SetChildText(settingsPanel.transform, "SettingsCard/FullscreenRow/Label", id ? "Layar penuh" : "Fullscreen");
            }

            if (hudPanel != null)
                SetChildText(hudPanel.transform, "GoalCard/GoalText", id ? "Bisa dimakan" : "Can eat these");
        }

        private static void SetButtonText(Button btn, string text)
        {
            if (btn == null) return;
            var tmp = btn.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) tmp.text = text;
        }

        private static void SetChildText(Transform root, string path, string text)
        {
            Transform t = root.Find(path);
            if (t == null) return;
            var tmp = t.GetComponent<TMP_Text>();
            if (tmp != null) tmp.text = text;
        }

        /// <summary>
        /// [Untuk apa] Menangani tombol Escape untuk menutup panel Kredit/Settings atau membuka/menutup menu Pause saat bermain.
        /// [Untuk siapa] Dipanggil otomatis oleh Unity setiap frame.
        /// [Caranya bagaimana] Memeriksa prioritas panel aktif dari paling atas (Credits -> Settings -> Pause).
        /// </summary>
        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;

            if (creditsPanel != null && creditsPanel.activeSelf)
            {
                creditsPanel.SetActive(false);
                return;
            }
            if (settingsPanel != null && settingsPanel.activeSelf)
            {
                settingsPanel.SetActive(false);
                return;
            }
            if (menuPanel != null && !menuPanel.activeSelf && pausePanel != null)
            {
                TogglePause(!pausePanel.activeSelf);
            }
        }

        /// <summary>
        /// [Untuk apa] Memulai permainan dari Menu Utama dan memuat Level 1.
        /// [Untuk siapa] Dipanggil saat tombol Play diklik.
        /// [Caranya bagaimana] Menutup MenuPanel via ShowMenu(false) dan memanggil levelManager.LoadLevel(0).
        /// </summary>
        private void OnPlay()
        {
            ShowMenu(false);
            if (levelManager != null) levelManager.LoadLevel(0);
        }

        /// <summary>
        /// [Untuk apa] Menampilkan atau menyembunyikan layar Pause dan memblokir input gameplay saat game dijeda.
        /// [Untuk siapa] Dipanggil oleh tombol Gear HUD, Resume, ClosePause, dan tombol Escape.
        /// [Caranya bagaimana] Mengatur aktif/tidaknya pausePanel, menutup settingsPanel, dan menyetel levelManager.IsInputBlocked.
        /// </summary>
        private void TogglePause(bool pause)
        {
            if (pausePanel != null) pausePanel.SetActive(pause);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (levelManager != null) levelManager.IsInputBlocked = pause;
        }

        /// <summary>
        /// [Untuk apa] Beralih antara tampilan Menu Utama dan tampilan HUD gameplay.
        /// [Untuk siapa] Dipanggil oleh Start(), OnPlay(), dan tombol Title Screen di menu Pause.
        /// [Caranya bagaimana] Mengaktifkan menuPanel atau hudPanel secara berlawanan, menutup semua modal, dan memblokir input level saat di menu.
        /// </summary>
        private void ShowMenu(bool open)
        {
            if (menuPanel != null) menuPanel.SetActive(open);
            if (hudPanel != null) hudPanel.SetActive(!open);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (levelManager != null) levelManager.IsInputBlocked = open;
        }

        private static void TogglePanel(GameObject panel)
        {
            if (panel != null) panel.SetActive(!panel.activeSelf);
        }
    }
}