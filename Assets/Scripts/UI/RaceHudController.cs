using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SkyRoadsRacing.Core;
using SkyRoadsRacing.Vehicle;

namespace SkyRoadsRacing.UI
{
    /// <summary>
    /// Arcade split-screen HUD featuring color-coded player cards, animated speed gauges,
    /// active power-up bars, a live Start-to-Finish progress mini-map, countdown pop animation,
    /// pause overlay, and winner celebration screen.
    /// </summary>
    public class RaceHudController : MonoBehaviour
    {
        [Serializable]
        public struct PlayerHudRefs
        {
            public TMP_Text speedText;
            public Image speedBarFill;
            public TMP_Text lapText;
            public TMP_Text rankText;
            public TMP_Text powerUpText;
            public Image powerUpBarFill;
            public Color normalBarColor;
            public Color boostBarColor;
        }

        [Header("Player HUDs")]
        [SerializeField] private PlayerHudRefs player1Hud;
        [SerializeField] private PlayerHudRefs player2Hud;

        [Header("Mini-Map Progress Bar")]
        [SerializeField] private RectTransform progressBarTrack;
        [SerializeField] private RectTransform p1ProgressMarker;
        [SerializeField] private RectTransform p2ProgressMarker;

        [Header("Shared HUD & Overlays")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private GameObject controlsHintObject;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject winnerPanel;
        [SerializeField] private TMP_Text winnerTitleText;
        [SerializeField] private TMP_Text winnerTimeText;

        [Header("Buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseMenuButton;
        [SerializeField] private Button winnerRestartButton;
        [SerializeField] private Button winnerMenuButton;

        private RaceManager race;
        private float goBannerTimer;
        private float countdownPopTimer;
        private float p1DisplaySpeed;
        private float p2DisplaySpeed;

        private void Start()
        {
            race = RaceManager.Instance;
            if (race == null) return;

            race.OnStateChanged += HandleStateChanged;
            race.OnCountdownChanged += HandleCountdownChanged;
            race.OnRaceFinished += HandleRaceFinished;

            BindButtons();
            HandleStateChanged(race.State);
        }

        private void OnDestroy()
        {
            if (race == null) return;
            race.OnStateChanged -= HandleStateChanged;
            race.OnCountdownChanged -= HandleCountdownChanged;
            race.OnRaceFinished -= HandleRaceFinished;
        }

        private void Update()
        {
            if (race == null) return;

            UpdatePlayerHud(race.Player1Car, PlayerSlot.Player1, player1Hud, ref p1DisplaySpeed);
            UpdatePlayerHud(race.Player2Car, PlayerSlot.Player2, player2Hud, ref p2DisplaySpeed);
            UpdateProgressBar();

            if (timerText != null)
            {
                timerText.text = FormatTime(race.RaceElapsedTime);
            }

            if (controlsHintObject != null)
            {
                controlsHintObject.SetActive(race.State == RaceState.Countdown || (race.State == RaceState.Racing && race.RaceElapsedTime < 6.5f));
            }

            if (countdownText != null && countdownText.gameObject.activeSelf)
            {
                countdownPopTimer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(countdownPopTimer / 0.28f);
                float c1 = 1.70158f;
                float c3 = c1 + 1f;
                float scale = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                countdownText.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.65f, 1.0f, Mathf.Clamp01(scale));
            }

            if (goBannerTimer > 0f)
            {
                goBannerTimer -= Time.unscaledDeltaTime;
                if (goBannerTimer <= 0f && countdownText != null && race.State != RaceState.Countdown)
                {
                    countdownText.gameObject.SetActive(false);
                }
            }
        }

        private void BindButtons()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(() => race.SetPaused(false));
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(() => race.RestartRace());
            if (pauseMenuButton != null) pauseMenuButton.onClick.AddListener(() => race.LoadMainMenu());
            if (winnerRestartButton != null) winnerRestartButton.onClick.AddListener(() => race.RestartRace());
            if (winnerMenuButton != null) winnerMenuButton.onClick.AddListener(() => race.LoadMainMenu());
        }

        private void UpdatePlayerHud(SkyCarController car, PlayerSlot slot, PlayerHudRefs hud, ref float displaySpeed)
        {
            if (car == null) return;

            displaySpeed = Mathf.Lerp(displaySpeed, car.CurrentSpeed * 6.5f, Time.deltaTime * 12f);

            if (hud.speedText != null)
            {
                hud.speedText.text = $"{Mathf.RoundToInt(displaySpeed)}";
            }

            if (hud.speedBarFill != null)
            {
                hud.speedBarFill.fillAmount = Mathf.Lerp(hud.speedBarFill.fillAmount, car.SpeedNormalized, Time.deltaTime * 12f);
                hud.speedBarFill.color = car.IsNitroActive ? hud.boostBarColor : hud.normalBarColor;
            }

            if (hud.lapText != null)
            {
                int lap = race.GetLap(slot);
                hud.lapText.text = $"LAP {lap}/{race.TotalLaps}";
            }

            if (hud.rankText != null)
            {
                int rank = race.GetPositionRank(slot);
                hud.rankText.text = rank == 1 ? "1ST" : "2ND";
                hud.rankText.color = rank == 1
                    ? new Color(1.0f, 0.84f, 0.22f)
                    : new Color(0.76f, 0.82f, 0.90f);
            }

            if (hud.powerUpText != null)
            {
                hud.powerUpText.text = FormatPowerUpLabel(car, slot);
            }

            if (hud.powerUpBarFill != null)
            {
                float barVal = 0f;
                Color barCol = new Color(1f, 0.58f, 0.16f);
                if (car.IsNitroActive)
                {
                    barVal = car.NitroProgress;
                    barCol = new Color(1f, 0.62f, 0.16f);
                }
                else if (car.HasShield)
                {
                    barVal = car.ShieldProgress;
                    barCol = new Color(0.18f, 0.84f, 1f);
                }
                else if (car.IsSlowed)
                {
                    barVal = car.SlowProgress;
                    barCol = new Color(0.84f, 0.26f, 1f);
                }
                else if (car.StoredPowerUp != PowerUpType.None)
                {
                    barVal = 1f;
                    barCol = car.StoredPowerUp switch
                    {
                        PowerUpType.NitroBoost => new Color(1f, 0.5f, 0.15f),
                        PowerUpType.Shield => new Color(0.18f, 0.84f, 1f),
                        PowerUpType.SlowOpponent => new Color(0.82f, 0.26f, 1f),
                        _ => Color.white
                    };
                }
                hud.powerUpBarFill.fillAmount = barVal;
                hud.powerUpBarFill.color = barCol;
            }
        }

        private void UpdateProgressBar()
        {
            if (progressBarTrack == null) return;
            float halfW = progressBarTrack.rect.width * 0.5f - 10f;

            if (p1ProgressMarker != null)
            {
                float p1 = race.GetTrackProgress01(PlayerSlot.Player1);
                p1ProgressMarker.anchoredPosition = new Vector2(Mathf.Lerp(-halfW, halfW, p1), p1ProgressMarker.anchoredPosition.y);
            }
            if (p2ProgressMarker != null)
            {
                float p2 = race.GetTrackProgress01(PlayerSlot.Player2);
                p2ProgressMarker.anchoredPosition = new Vector2(Mathf.Lerp(-halfW, halfW, p2), p2ProgressMarker.anchoredPosition.y);
            }
        }

        private void HandleStateChanged(RaceState state)
        {
            if (pausePanel != null) pausePanel.SetActive(state == RaceState.Paused);
            if (winnerPanel != null) winnerPanel.SetActive(state == RaceState.Finished);
            if (countdownText != null)
            {
                bool show = state == RaceState.Countdown || (state == RaceState.Racing && goBannerTimer > 0f);
                countdownText.gameObject.SetActive(show);
            }
        }

        private void HandleCountdownChanged(int secondsLeft)
        {
            if (countdownText == null) return;
            countdownPopTimer = 0f;
            if (secondsLeft > 0)
            {
                countdownText.text = secondsLeft.ToString();
                countdownText.color = new Color(1f, 0.86f, 0.24f);
                countdownText.gameObject.SetActive(true);
            }
            else
            {
                countdownText.text = "GO!";
                countdownText.color = new Color(0.24f, 1f, 0.55f);
                goBannerTimer = 0.85f;
                countdownText.gameObject.SetActive(true);
            }
        }

        private void HandleRaceFinished(PlayerSlot winner)
        {
            if (winnerTitleText != null)
            {
                bool p1Won = winner == PlayerSlot.Player1;
                winnerTitleText.text = p1Won ? "PLAYER 1 WINS!" : "PLAYER 2 WINS!";
                winnerTitleText.color = p1Won ? new Color(1f, 0.42f, 0.25f) : new Color(0.20f, 0.84f, 1f);
            }

            if (winnerTimeText != null)
            {
                winnerTimeText.text = $"FINISH TIME  •  {FormatTime(race.RaceElapsedTime)}";
            }
        }

        private static string FormatPowerUpLabel(SkyCarController car, PlayerSlot slot)
        {
            string key = slot == PlayerSlot.Player1 ? "L-SHIFT" : "R-SHIFT";
            if (car.IsNitroActive) return "NITRO ACTIVE!";
            if (car.HasShield) return "SHIELD ACTIVE";
            if (car.IsSlowed) return "SLOWED!";

            return car.StoredPowerUp switch
            {
                PowerUpType.NitroBoost => $"NITRO  [{key}]",
                PowerUpType.Shield => $"SHIELD  [{key}]",
                PowerUpType.SlowOpponent => $"SLOW TRAP  [{key}]",
                _ => "NO ITEM"
            };
        }

        private static string FormatTime(float seconds)
        {
            int mins = Mathf.FloorToInt(seconds / 60f);
            float secs = seconds % 60f;
            return $"{mins:00}:{secs:00.0}";
        }
    }
}
