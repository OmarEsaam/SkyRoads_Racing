using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SkyRoadsRacing.UI
{
    /// <summary>
    /// Controls the Main Menu, Track Selection (World 5-2 & World 6-2),
    /// and the mandatory "How to Play / Controls" screen.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Menu Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject trackSelectPanel;
        [SerializeField] private GameObject howToPlayPanel;

        [Header("Scene Names")]
        [SerializeField] private string track1SceneName = "Track1_Misty_5_2";
        [SerializeField] private string track2SceneName = "Track2_AsteroidBelt_6_2";

        [Header("Main Menu Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button howToPlayButton;
        [SerializeField] private Button quitButton;

        [Header("Sub-Panel Buttons")]
        [SerializeField] private Button track1Button;
        [SerializeField] private Button track2Button;
        [SerializeField] private Button trackBackButton;
        [SerializeField] private Button howToBackButton;

        private void Start()
        {
            Time.timeScale = 1f;
            ShowMainPanel();

            if (playButton != null) playButton.onClick.AddListener(ShowTrackSelect);
            if (howToPlayButton != null) howToPlayButton.onClick.AddListener(ShowHowToPlay);
            if (quitButton != null) quitButton.onClick.AddListener(QuitGame);

            if (track1Button != null) track1Button.onClick.AddListener(() => LoadTrack(track1SceneName));
            if (track2Button != null) track2Button.onClick.AddListener(() => LoadTrack(track2SceneName));
            if (trackBackButton != null) trackBackButton.onClick.AddListener(ShowMainPanel);
            if (howToBackButton != null) howToBackButton.onClick.AddListener(ShowMainPanel);
        }

        public void ShowMainPanel() => SetActivePanel(mainPanel);
        public void ShowTrackSelect() => SetActivePanel(trackSelectPanel);
        public void ShowHowToPlay() => SetActivePanel(howToPlayPanel);

        public void LoadTrack(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetActivePanel(GameObject target)
        {
            if (mainPanel != null) mainPanel.SetActive(mainPanel == target);
            if (trackSelectPanel != null) trackSelectPanel.SetActive(trackSelectPanel == target);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(howToPlayPanel == target);
        }
    }
}
