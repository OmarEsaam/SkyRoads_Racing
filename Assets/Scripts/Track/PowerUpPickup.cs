using UnityEngine;
using SkyRoadsRacing.Core;
using SkyRoadsRacing.Vehicle;

namespace SkyRoadsRacing.Track
{
    /// <summary>
    /// Collectible in-race power-up orb/crate that grants Nitro, Shield, or SlowOpponent
    /// and respawns after a cooldown so both players can use it across laps.
    /// </summary>
    public class PowerUpPickup : MonoBehaviour
    {
        [SerializeField] private PowerUpType powerUpType = PowerUpType.NitroBoost;
        [SerializeField] private float respawnDelay = 5f;
        [SerializeField] private float rotateSpeed = 90f;
        [SerializeField] private float bobAmplitude = 0.2f;
        [SerializeField] private float bobFrequency = 2.5f;

        private Vector3 startLocalPos;
        private Collider triggerCollider;
        private Renderer[] renderers;
        private float respawnTimer;
        private bool isAvailable = true;

        private void Awake()
        {
            startLocalPos = transform.localPosition;
            triggerCollider = GetComponent<Collider>();
            renderers = GetComponentsInChildren<Renderer>();
        }

        private void Update()
        {
            if (!isAvailable)
            {
                respawnTimer -= Time.deltaTime;
                if (respawnTimer <= 0f)
                {
                    SetAvailability(true);
                }
                return;
            }

            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            float yOffset = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
            transform.localPosition = startLocalPos + Vector3.up * yOffset;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isAvailable) return;

            SkyCarController car = other.GetComponentInParent<SkyCarController>();
            if (car == null) return;

            car.GrantPowerUp(powerUpType);
            respawnTimer = respawnDelay;
            SetAvailability(false);
        }

        private void SetAvailability(bool available)
        {
            isAvailable = available;
            if (triggerCollider != null) triggerCollider.enabled = available;
            foreach (Renderer r in renderers)
            {
                if (r != null) r.enabled = available;
            }
        }
    }
}
