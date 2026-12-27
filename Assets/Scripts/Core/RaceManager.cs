using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using SkyRoadsRacing.Track;
using SkyRoadsRacing.Vehicle;

namespace SkyRoadsRacing.Core
{
    /// <summary>
    /// Single owner of race lifecycle, lap/checkpoint validation, live player rankings,
    /// pause handling, and win/restart flow.
    /// </summary>
    public class RaceManager : MonoBehaviour
    {
        public static RaceManager Instance { get; private set; }

        [Header("Race Configuration")]
        [SerializeField] private int totalLaps = 2;
        [SerializeField] private float countdownDuration = 3f;
        [SerializeField] private float carGravityScale = 1.0f;
        [SerializeField] private SkyCarController player1Car;
        [SerializeField] private SkyCarController player2Car;
        [SerializeField] private List<RaceCheckpoint> orderedCheckpoints = new List<RaceCheckpoint>();

        public event Action<RaceState> OnStateChanged;
        public event Action<int> OnCountdownChanged;
        public event Action<PlayerSlot> OnRaceFinished;

        private sealed class PlayerProgress
        {
            public SkyCarController Car;
            public int CurrentLap = 1;
            public int NextCheckpointIndex;
            public int CheckpointsClearedTotal;
        }

        private readonly Dictionary<PlayerSlot, PlayerProgress> progressBySlot = new Dictionary<PlayerSlot, PlayerProgress>();

        private RaceState state = RaceState.Countdown;
        private float countdownTimer;
        private int lastAnnouncedSecond = -1;
        private float raceElapsedTime;
        private PlayerSlot? winnerSlot;

        public RaceState State => state;
        public int TotalLaps => totalLaps;
        public float RaceElapsedTime => raceElapsedTime;
        public PlayerSlot? WinnerSlot => winnerSlot;
        public SkyCarController Player1Car => player1Car;
        public SkyCarController Player2Car => player2Car;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            InitializePlayers();
            StartCountdown();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            bool pausePressed = kb != null && kb.escapeKey.wasPressedThisFrame;
            if (!pausePressed)
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    if (Gamepad.all[i].startButton.wasPressedThisFrame) { pausePressed = true; break; }
                }
            }
            if (pausePressed)
            {
                if (state == RaceState.Racing) SetPaused(true);
                else if (state == RaceState.Paused) SetPaused(false);
            }

            if (state == RaceState.Countdown)
            {
                countdownTimer -= Time.deltaTime;
                int ceilSec = Mathf.CeilToInt(countdownTimer);
                if (ceilSec != lastAnnouncedSecond && ceilSec >= 0)
                {
                    lastAnnouncedSecond = ceilSec;
                    OnCountdownChanged?.Invoke(ceilSec);
                }

                if (countdownTimer <= 0f)
                {
                    BeginRace();
                }
            }
            else if (state == RaceState.Racing)
            {
                raceElapsedTime += Time.deltaTime;
            }
        }

        private void InitializePlayers()
        {
            progressBySlot.Clear();

            if (player1Car != null && player2Car != null)
            {
                player1Car.SetOpponent(player2Car);
                player2Car.SetOpponent(player1Car);
            }

            RegisterCar(player1Car, PlayerSlot.Player1);
            RegisterCar(player2Car, PlayerSlot.Player2);
        }

        private void RegisterCar(SkyCarController car, PlayerSlot slot)
        {
            if (car == null) return;
            car.SetGravityScale(carGravityScale);
            progressBySlot[slot] = new PlayerProgress
            {
                Car = car,
                CurrentLap = 1,
                NextCheckpointIndex = orderedCheckpoints.Count > 1 ? 1 : 0,
                CheckpointsClearedTotal = 0
            };
        }

        private void StartCountdown()
        {
            state = RaceState.Countdown;
            countdownTimer = countdownDuration;
            lastAnnouncedSecond = -1;
            raceElapsedTime = 0f;
            winnerSlot = null;

            SetCarsDrivable(false);
            OnStateChanged?.Invoke(state);
        }

        private void BeginRace()
        {
            state = RaceState.Racing;
            SetCarsDrivable(true);
            OnCountdownChanged?.Invoke(0);
            OnStateChanged?.Invoke(state);
        }

        private void SetCarsDrivable(bool drivable)
        {
            if (player1Car != null) player1Car.SetCanDrive(drivable);
            if (player2Car != null) player2Car.SetCanDrive(drivable);
        }

        public void NotifyCheckpointPassed(SkyCarController car, RaceCheckpoint checkpoint)
        {
            if (state != RaceState.Racing || car == null || checkpoint == null) return;
            if (!progressBySlot.TryGetValue(car.Slot, out PlayerProgress prog)) return;
            if (orderedCheckpoints.Count == 0) return;

            if (checkpoint.CheckpointIndex != prog.NextCheckpointIndex) return;

            car.SetCheckpoint(checkpoint.transform.position, checkpoint.transform.rotation);
            prog.CheckpointsClearedTotal++;

            bool isLapOrFinalGate = prog.NextCheckpointIndex == 0 || checkpoint.CheckpointIndex == orderedCheckpoints.Count - 1;
            if (checkpoint.IsFinishLine && isLapOrFinalGate)
            {
                if (prog.CurrentLap >= totalLaps)
                {
                    FinishRace(car.Slot);
                    return;
                }
                prog.CurrentLap++;
            }

            prog.NextCheckpointIndex = (prog.NextCheckpointIndex + 1) % orderedCheckpoints.Count;
        }

        public int GetLap(PlayerSlot slot)
        {
            return progressBySlot.TryGetValue(slot, out PlayerProgress prog) ? prog.CurrentLap : 1;
        }

        public int GetPositionRank(PlayerSlot slot)
        {
            if (!progressBySlot.TryGetValue(slot, out PlayerProgress self)) return 1;
            PlayerSlot otherSlot = slot == PlayerSlot.Player1 ? PlayerSlot.Player2 : PlayerSlot.Player1;
            if (!progressBySlot.TryGetValue(otherSlot, out PlayerProgress other)) return 1;

            if (self.CheckpointsClearedTotal != other.CheckpointsClearedTotal)
            {
                return self.CheckpointsClearedTotal > other.CheckpointsClearedTotal ? 1 : 2;
            }

            // Tie-breaker: closer to the next expected checkpoint is ahead.
            if (orderedCheckpoints.Count > 0 && self.NextCheckpointIndex < orderedCheckpoints.Count)
            {
                Vector3 nextPos = orderedCheckpoints[self.NextCheckpointIndex].transform.position;
                float selfDist = (self.Car.transform.position - nextPos).sqrMagnitude;
                float otherDist = (other.Car.transform.position - nextPos).sqrMagnitude;
                if (Mathf.Abs(selfDist - otherDist) < 0.05f) return slot == PlayerSlot.Player1 ? 1 : 2;
                return selfDist < otherDist ? 1 : 2;
            }

            return 1;
        }

        public float GetTrackProgress01(PlayerSlot slot)
        {
            if (!progressBySlot.TryGetValue(slot, out PlayerProgress prog) || prog.Car == null) return 0f;
            if (orderedCheckpoints == null || orderedCheckpoints.Count < 2) return 0f;

            float startZ = orderedCheckpoints[0].transform.position.z;
            float endZ = orderedCheckpoints[orderedCheckpoints.Count - 1].transform.position.z;
            if (Mathf.Abs(endZ - startZ) < 0.01f) return 0f;
            return Mathf.Clamp01((prog.Car.transform.position.z - startZ) / (endZ - startZ));
        }

        public void SetPaused(bool paused)
        {
            if (state == RaceState.Finished || state == RaceState.Countdown) return;

            state = paused ? RaceState.Paused : RaceState.Racing;
            Time.timeScale = paused ? 0f : 1f;
            SetCarsDrivable(!paused);
            OnStateChanged?.Invoke(state);
        }

        public void RestartRace()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void LoadMainMenu(string mainMenuSceneName = "MainMenu")
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void FinishRace(PlayerSlot winner)
        {
            if (state == RaceState.Finished) return;

            state = RaceState.Finished;
            winnerSlot = winner;
            SetCarsDrivable(false);
            OnStateChanged?.Invoke(state);
            OnRaceFinished?.Invoke(winner);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }
    }
}
