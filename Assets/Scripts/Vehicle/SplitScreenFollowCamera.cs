using UnityEngine;
using SkyRoadsRacing.Core;

namespace SkyRoadsRacing.Vehicle
{
    /// <summary>
    /// Ultra-smooth split-screen follow camera with independent vertical damping
    /// (prevents any micro-jitter across track seams), dynamic speed FOV, and subtle turn banking.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class SplitScreenFollowCamera : MonoBehaviour
    {
        [Header("Target & Split-Screen")]
        [SerializeField] private SkyCarController targetCar;
        [SerializeField] private bool verticalSplit = true;

        [Header("Framing")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 3.4f, -7.0f);
        [SerializeField] private Vector3 lookOffset = new Vector3(0f, 1.0f, 7.5f);
        [SerializeField] private float horizontalSmooth = 16f;
        [SerializeField] private float verticalSmooth = 7f;
        [SerializeField] private float rotationSmooth = 10f;
        [SerializeField] private float steerBankAngle = 2.5f;

        [Header("Speed Feel")]
        [SerializeField] private float baseFov = 62f;
        [SerializeField] private float speedFovBonus = 9f;
        [SerializeField] private float boostFov = 80f;

        private Camera cam;
        private float shakeStrength;
        private float smoothedY;
        private bool hasInitialized;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            ApplySplitScreenViewport();
        }

        private void OnEnable() => SubscribeTarget(true);
        private void OnDisable() => SubscribeTarget(false);

        public void SetTarget(SkyCarController car)
        {
            SubscribeTarget(false);
            targetCar = car;
            hasInitialized = false;
            SubscribeTarget(true);
            ApplySplitScreenViewport();
        }

        public void ApplySplitScreenViewport()
        {
            if (cam == null || targetCar == null) return;

            bool isPlayer1 = targetCar.Slot == PlayerSlot.Player1;
            if (verticalSplit)
            {
                cam.rect = isPlayer1
                    ? new Rect(0f, 0f, 0.5f, 1f)
                    : new Rect(0.5f, 0f, 0.5f, 1f);
            }
            else
            {
                cam.rect = isPlayer1
                    ? new Rect(0f, 0.5f, 1f, 0.5f)
                    : new Rect(0f, 0f, 1f, 0.5f);
            }
        }

        private void SubscribeTarget(bool subscribe)
        {
            if (targetCar == null) return;
            if (subscribe)
            {
                targetCar.OnCollisionImpact += HandleImpact;
                targetCar.OnRespawned += HandleRespawned;
            }
            else
            {
                targetCar.OnCollisionImpact -= HandleImpact;
                targetCar.OnRespawned -= HandleRespawned;
            }
        }

        private void HandleImpact(float impact)
        {
            if (impact > 9f)
            {
                shakeStrength = Mathf.Max(shakeStrength, Mathf.Clamp(impact / 45f, 0.08f, 0.24f));
            }
        }

        private void HandleRespawned()
        {
            if (targetCar != null)
            {
                smoothedY = targetCar.transform.position.y;
            }
            shakeStrength = 0f;
        }

        private void LateUpdate()
        {
            if (targetCar == null) return;

            Vector3 carPos = targetCar.transform.position;
            if (!hasInitialized)
            {
                smoothedY = carPos.y;
                hasInitialized = true;
            }

            float dt = Time.deltaTime;
            smoothedY = Mathf.Lerp(smoothedY, carPos.y, 1f - Mathf.Exp(-verticalSmooth * dt));

            // Keep camera orientation gently aligned without amplifying car micro-rotations
            Vector3 desiredOffset = offset + (targetCar.IsNitroActive ? new Vector3(0f, -0.15f, -0.55f) : Vector3.zero);
            Vector3 basePos = new Vector3(carPos.x, smoothedY, carPos.z);
            Vector3 desiredPos = basePos + desiredOffset;

            float xzT = 1f - Mathf.Exp(-horizontalSmooth * dt);
            float x = Mathf.Lerp(transform.position.x, desiredPos.x, xzT);
            float z = Mathf.Lerp(transform.position.z, desiredPos.z, xzT);
            float y = desiredPos.y;

            Vector3 shakeOffset = Vector3.zero;
            if (shakeStrength > 0.005f)
            {
                shakeOffset = Random.insideUnitSphere * shakeStrength;
                shakeStrength = Mathf.Lerp(shakeStrength, 0f, dt * 10f);
            }

            transform.position = new Vector3(x, y, z) + shakeOffset;

            Vector3 lookTarget = basePos + lookOffset + new Vector3(targetCar.SteerNormalized * 1.1f, 0f, 0f);
            Quaternion lookRot = Quaternion.LookRotation((lookTarget - transform.position).normalized, Vector3.up);
            float bank = -targetCar.SteerNormalized * steerBankAngle * targetCar.SpeedNormalized;
            Quaternion desiredRot = lookRot * Quaternion.Euler(0f, 0f, bank);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, 1f - Mathf.Exp(-rotationSmooth * dt));

            float targetFov = targetCar.IsNitroActive
                ? boostFov
                : Mathf.Lerp(baseFov, baseFov + speedFovBonus, targetCar.SpeedNormalized);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 1f - Mathf.Exp(-6.5f * dt));
        }
    }
}
