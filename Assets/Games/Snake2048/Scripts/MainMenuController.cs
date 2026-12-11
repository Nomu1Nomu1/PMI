using UnityEngine;
using UnityEngine.UI;

namespace Snake2048
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button hudSettingsButton;
        [SerializeField] private Button closeSettingsButton;
        [SerializeField] private Button closeCreditsButton;

        private void Start()
        {
            ShowMenu(true);
            if (playButton != null) playButton.onClick.AddListener(OnPlay);
            if (settingsButton != null) settingsButton.onClick.AddListener(() => TogglePanel(settingsPanel));
            if (creditsButton != null) creditsButton.onClick.AddListener(() => TogglePanel(creditsPanel));
            if (hudSettingsButton != null) hudSettingsButton.onClick.AddListener(() => ShowMenu(true));
            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(() => settingsPanel.SetActive(false));
            if (closeCreditsButton != null) closeCreditsButton.onClick.AddListener(() => creditsPanel.SetActive(false));
        }

        private void OnPlay()
        {
            ShowMenu(false);
            if (levelManager != null) levelManager.LoadLevel(0);
        }

        private void ShowMenu(bool open)
        {
            if (menuPanel != null) menuPanel.SetActive(open);
            if (hudPanel != null) hudPanel.SetActive(!open);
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
