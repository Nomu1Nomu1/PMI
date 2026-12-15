using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snake2048
{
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

        private static readonly string[] Languages = { "English", "Indonesia" };
        private int languageIndex;

        private void Start()
        {
            ShowMenu(true);
            if (playButton != null) playButton.onClick.AddListener(OnPlay);
            if (settingsButton != null) settingsButton.onClick.AddListener(() => TogglePanel(settingsPanel));
            if (creditsButton != null) creditsButton.onClick.AddListener(() => TogglePanel(creditsPanel));
            if (hudSettingsButton != null) hudSettingsButton.onClick.AddListener(() => TogglePause(true));
            if (closePauseButton != null) closePauseButton.onClick.AddListener(() => TogglePause(false));
            if (resumeButton != null) resumeButton.onClick.AddListener(() => TogglePause(false));
            if (pauseSettingsButton != null) pauseSettingsButton.onClick.AddListener(() => TogglePanel(settingsPanel));
            if (titleScreenButton != null) titleScreenButton.onClick.AddListener(() => ShowMenu(true));
            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(() => settingsPanel.SetActive(false));
            if (closeCreditsButton != null) closeCreditsButton.onClick.AddListener(() => creditsPanel.SetActive(false));

            InitSlider(sfxSlider, sfxValueText, "SfxVolume", 0.5f);
            InitSlider(musicSlider, musicValueText, "MusicVolume", 0.5f);
            InitSlider(ambientSlider, ambientValueText, "AmbientVolume", 0.5f);

            if (sfxSource != null) sfxSource.volume = sfxSlider != null ? sfxSlider.value : 0.5f;
            if (musicSource != null) musicSource.volume = musicSlider != null ? musicSlider.value : 0.5f;
            if (ambientSource != null) ambientSource.volume = ambientSlider != null ? ambientSlider.value : 0.5f;

            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v => { if (sfxSource != null) sfxSource.volume = v; });
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => { if (musicSource != null) musicSource.volume = v; });
            if (ambientSlider != null) ambientSlider.onValueChanged.AddListener(v => { if (ambientSource != null) ambientSource.volume = v; });

            if (swapControlsToggle != null)
            {
                swapControlsToggle.isOn = PlayerPrefs.GetInt("SwapControls", 0) == 1;
                swapControlsToggle.onValueChanged.AddListener(v => PlayerPrefs.SetInt("SwapControls", v ? 1 : 0));
            }
            if (rapidInputsToggle != null)
            {
                rapidInputsToggle.isOn = PlayerPrefs.GetInt("RapidInputs", 0) == 1;
                rapidInputsToggle.onValueChanged.AddListener(v => PlayerPrefs.SetInt("RapidInputs", v ? 1 : 0));
            }
            if (fullscreenToggle != null)
            {
                fullscreenToggle.isOn = Screen.fullScreen;
                fullscreenToggle.onValueChanged.AddListener(v => Screen.fullScreen = v);
            }

            languageIndex = Mathf.Clamp(PlayerPrefs.GetInt("LanguageIndex", 0), 0, Languages.Length - 1);
            UpdateLanguageText();
            if (prevLanguageButton != null) prevLanguageButton.onClick.AddListener(() => StepLanguage(-1));
            if (nextLanguageButton != null) nextLanguageButton.onClick.AddListener(() => StepLanguage(1));
        }

        private static void InitSlider(Slider slider, TMP_Text valueText, string prefsKey, float defaultVal)
        {
            if (slider == null) return;

            float saved = PlayerPrefs.GetFloat(prefsKey, defaultVal);
            slider.value = saved;
            if (valueText != null) valueText.text = Mathf.RoundToInt(saved * 100f).ToString();
            slider.onValueChanged.AddListener(val =>
            {
                PlayerPrefs.SetFloat(prefsKey, val);
                if (valueText != null) valueText.text = Mathf.RoundToInt(val * 100f).ToString();
            });
        }

        private void StepLanguage(int delta)
        {
            languageIndex = (languageIndex + delta + Languages.Length) % Languages.Length;
            PlayerPrefs.SetInt("LanguageIndex", languageIndex);
            UpdateLanguageText();
        }

        private void UpdateLanguageText()
        {
            if (languageText != null)
                languageText.text = Languages[languageIndex];
        }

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

        private void OnPlay()
        {
            ShowMenu(false);
            if (levelManager != null) levelManager.LoadLevel(0);
        }

        private void TogglePause(bool pause)
        {
            if (pausePanel != null) pausePanel.SetActive(pause);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (levelManager != null) levelManager.IsInputBlocked = pause;
        }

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