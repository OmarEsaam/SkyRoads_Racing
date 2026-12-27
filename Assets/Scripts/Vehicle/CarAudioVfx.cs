using UnityEngine;
using SkyRoadsRacing.Core;

namespace SkyRoadsRacing.Vehicle
{
    /// <summary>
    /// Drives car sound effects (engine loop, jump, pickup, collision, respawn)
    /// and soft Unity Particle Systems (nitro flames, drift/tire smoke, power-up aura)
    /// from SkyCarController events.
    /// </summary>
    [RequireComponent(typeof(SkyCarController))]
    public class CarAudioVfx : MonoBehaviour
    {
        [Header("Audio Sources & Clips")]
        [SerializeField] private AudioSource engineSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip engineLoopClip;
        [SerializeField] private AudioClip jumpClip;
        [SerializeField] private AudioClip pickupClip;
        [SerializeField] private AudioClip collisionClip;
        [SerializeField] private AudioClip respawnClip;

        [Header("Engine Pitch")]
        [SerializeField] private float minEnginePitch = 0.72f;
        [SerializeField] private float maxEnginePitch = 1.80f;

        [Header("VFX Particle Systems")]
        [SerializeField] private ParticleSystem nitroFlameParticles;
        [SerializeField] private ParticleSystem tireSmokeParticles;
        [SerializeField] private ParticleSystem powerUpAuraParticles;
        [SerializeField] private GameObject shieldVisual;

        private SkyCarController car;

        private void Awake()
        {
            car = GetComponent<SkyCarController>();
            ConfigureEngineAudio();
        }

        private void OnEnable()
        {
            car.OnJumped += HandleJumped;
            car.OnLanded += HandleLanded;
            car.OnNitroChanged += HandleNitroChanged;
            car.OnShieldChanged += HandleShieldChanged;
            car.OnStoredPowerUpChanged += HandlePowerUpChanged;
            car.OnCollisionImpact += HandleCollision;
            car.OnRespawned += HandleRespawned;
        }

        private void OnDisable()
        {
            car.OnJumped -= HandleJumped;
            car.OnLanded -= HandleLanded;
            car.OnNitroChanged -= HandleNitroChanged;
            car.OnShieldChanged -= HandleShieldChanged;
            car.OnStoredPowerUpChanged -= HandlePowerUpChanged;
            car.OnCollisionImpact -= HandleCollision;
            car.OnRespawned -= HandleRespawned;
        }

        private void Update()
        {
            if (engineSource != null && engineSource.isPlaying)
            {
                float targetPitch = Mathf.Lerp(minEnginePitch, maxEnginePitch, car.SpeedNormalized);
                float targetVol = Mathf.Lerp(0.06f, 0.18f, car.SpeedNormalized);
                if (car.IsNitroActive)
                {
                    targetPitch += 0.25f;
                    targetVol = 0.24f;
                }
                engineSource.pitch = Mathf.Lerp(engineSource.pitch, targetPitch, Time.deltaTime * 8f);
                engineSource.volume = Mathf.Lerp(engineSource.volume, targetVol, Time.deltaTime * 6f);
            }

            UpdateTireSmoke();
            UpdateShieldPulse();
        }

        private void ConfigureEngineAudio()
        {
            if (engineSource == null || engineLoopClip == null) return;
            engineSource.clip = engineLoopClip;
            engineSource.loop = true;
            engineSource.spatialBlend = 0.45f;
            engineSource.volume = 0.08f;
            engineSource.Play();
        }

        private void UpdateTireSmoke()
        {
            if (tireSmokeParticles == null) return;

            bool emitSmoke = car.IsDrifting || (car.IsNitroActive && car.IsGrounded);
            if (emitSmoke && !tireSmokeParticles.isPlaying)
            {
                tireSmokeParticles.Play();
            }
            else if (!emitSmoke && tireSmokeParticles.isPlaying)
            {
                tireSmokeParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void UpdateShieldPulse()
        {
            if (shieldVisual == null || !shieldVisual.activeSelf) return;
            float pulse = 1f + Mathf.Sin(Time.time * 7f) * 0.04f;
            shieldVisual.transform.localScale = new Vector3(2.0f * pulse, 1.45f * pulse, 3.1f * pulse);
        }

        private void HandleJumped()
        {
            PlayOneShot(jumpClip, 0.72f);
            if (tireSmokeParticles != null) tireSmokeParticles.Emit(6);
        }

        private void HandleLanded()
        {
            if (tireSmokeParticles != null) tireSmokeParticles.Emit(12);
        }

        private void HandleNitroChanged(bool active)
        {
            if (nitroFlameParticles == null) return;
            if (active)
            {
                nitroFlameParticles.Play();
                PlayOneShot(jumpClip, 0.6f);
            }
            else
            {
                nitroFlameParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void HandleShieldChanged(bool active)
        {
            if (shieldVisual != null) shieldVisual.SetActive(active);
            if (powerUpAuraParticles != null)
            {
                if (active) powerUpAuraParticles.Play();
                else powerUpAuraParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void HandlePowerUpChanged(PowerUpType type)
        {
            if (type != PowerUpType.None)
            {
                PlayOneShot(pickupClip, 0.85f);
                if (powerUpAuraParticles != null) powerUpAuraParticles.Emit(18);
            }
        }

        private void HandleCollision(float impact)
        {
            float vol = Mathf.Clamp01(impact / 20f);
            PlayOneShot(collisionClip, Mathf.Max(0.35f, vol));
        }

        private void HandleRespawned() => PlayOneShot(respawnClip, 0.8f);

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, volume);
            }
        }
    }
}
