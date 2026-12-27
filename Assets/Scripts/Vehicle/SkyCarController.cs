using System;
using UnityEngine;
using SkyRoadsRacing.Core;

namespace SkyRoadsRacing.Vehicle
{
    /// <summary>
    /// Smooth SkyRoads-inspired arcade racing controller:
    /// track-aligned self-centering steering (prevents accidental 90-degree spinouts on narrow tracks),
    /// responsive coyote-time + buffered jumps, mid-air lane control, squash/stretch feedback,
    /// special track surfaces, power-ups, and safe respawn offsets.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(PlayerKeyboardInput))]
    public class SkyCarController : MonoBehaviour
    {
        [Header("Movement & SkyRoads Steering")]
        [SerializeField] private float acceleration = 46f;
        [SerializeField] private float reverseAcceleration = 26f;
        [SerializeField] private float brakeDeceleration = 55f;
        [SerializeField] private float maxForwardSpeed = 34f;
        [SerializeField] private float maxReverseSpeed = 12f;
        [SerializeField] private float maxSteerHeadingAngle = 28f;
        [SerializeField] private float headingTurnSpeed = 140f;
        [SerializeField] private float headingReturnSpeed = 110f;
        [SerializeField] private float lateralStrafeSpeed = 13.5f;
        [SerializeField] private float steerResponse = 14f;
        [SerializeField] private float normalLateralGrip = 14f;
        [SerializeField] private float slipperyLateralGrip = 3.2f;
        [SerializeField] private float airLateralGrip = 7f;
        [SerializeField] private float coastDrag = 10f;

        [Header("Jump & Gravity (SkyRoads Gaps)")]
        [SerializeField] private float jumpImpulse = 13.8f;
        [SerializeField] private float extraFallGravity = 20f;
        [SerializeField] private float gravityScale = 1.0f;
        [SerializeField] private float airForwardControl = 14f;
        [SerializeField] private float airStrafeMultiplier = 0.72f;
        [SerializeField] private float groundCheckDistance = 0.85f;
        [SerializeField] private float coyoteTime = 0.16f;
        [SerializeField] private float jumpBufferTime = 0.16f;
        [SerializeField] private LayerMask groundMask = ~0;

        [Header("Power-Ups & Respawn")]
        [SerializeField] private float nitroSpeedMultiplier = 1.48f;
        [SerializeField] private float nitroDuration = 3.0f;
        [SerializeField] private float shieldDuration = 5.0f;
        [SerializeField] private float slowDuration = 3.0f;
        [SerializeField] private float fallDeathY = -12f;
        [SerializeField] private Transform visualModel;

        public event Action OnJumped;
        public event Action OnLanded;
        public event Action<bool> OnNitroChanged;
        public event Action<bool> OnShieldChanged;
        public event Action<PowerUpType> OnStoredPowerUpChanged;
        public event Action<float> OnCollisionImpact;
        public event Action OnRespawned;

        private Rigidbody rb;
        private PlayerKeyboardInput input;
        private SkyCarController opponentCar;

        private Vector3 checkpointPosition;
        private Quaternion checkpointRotation;
        private float trackForwardYaw;
        private float currentHeadingOffset;

        private bool canDrive = true;
        private bool isGrounded;
        private bool wasGrounded;
        private float airborneTimer;
        private float coyoteTimer;
        private float jumpBufferTimer;

        private TrackSurfaceType currentSurface = TrackSurfaceType.Normal;
        private PowerUpType storedPowerUp = PowerUpType.None;

        private float nitroTimer;
        private float shieldTimer;
        private float shieldGraceTimer;
        private float slowedTimer;
        private float surfaceBoostTimer;
        private float surfaceSlowTimer;
        private float surfaceContactTimer;
        private float jumpPadCooldown;

        private float smoothedSteer;
        private float visualRoll;
        private float visualPitch;
        private Vector3 baseVisualScale = Vector3.one;
        private Vector3 currentVisualScale = Vector3.one;

        public PlayerSlot Slot => input != null ? input.Slot : PlayerSlot.Player1;
        public float CurrentSpeed => new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude;
        public float SignedForwardSpeed => Vector3.Dot(new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z), TrackForward);
        public float SpeedNormalized => Mathf.Clamp01(CurrentSpeed / (maxForwardSpeed * nitroSpeedMultiplier));
        public float SteerNormalized => smoothedSteer;
        public bool IsGrounded => isGrounded;
        public bool IsSlippery => currentSurface == TrackSurfaceType.Slippery;
        public bool IsDrifting => isGrounded && (Mathf.Abs(smoothedSteer) > 0.65f || IsSlippery) && CurrentSpeed > 12f;
        public bool IsNitroActive => nitroTimer > 0f || surfaceBoostTimer > 0f;
        public bool HasShield => shieldTimer > 0f;
        public bool IsSlowed => slowedTimer > 0f || surfaceSlowTimer > 0f;
        public PowerUpType StoredPowerUp => storedPowerUp;

        private Vector3 TrackForward => Quaternion.Euler(0f, trackForwardYaw, 0f) * Vector3.forward;
        private Vector3 TrackRight => Quaternion.Euler(0f, trackForwardYaw, 0f) * Vector3.right;

        public float NitroProgress => nitroTimer > 0f ? Mathf.Clamp01(nitroTimer / nitroDuration) : (surfaceBoostTimer > 0f ? Mathf.Clamp01(surfaceBoostTimer / 0.6f) : 0f);
        public float ShieldProgress => shieldTimer > 0f ? Mathf.Clamp01(shieldTimer / shieldDuration) : 0f;
        public float SlowProgress => slowedTimer > 0f ? Mathf.Clamp01(slowedTimer / slowDuration) : (surfaceSlowTimer > 0f ? 0.5f : 0f);

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            input = GetComponent<PlayerKeyboardInput>();

            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY | RigidbodyConstraints.FreezeRotationZ;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            if (visualModel != null)
            {
                baseVisualScale = visualModel.localScale;
                currentVisualScale = baseVisualScale;
            }

            checkpointPosition = transform.position;
            checkpointRotation = transform.rotation;
            trackForwardYaw = transform.eulerAngles.y;
        }

        private void Update()
        {
            if (!canDrive)
            {
                smoothedSteer = Mathf.Lerp(smoothedSteer, 0f, Time.deltaTime * steerResponse);
                UpdateVisualFeedback(Time.deltaTime);
                return;
            }

            smoothedSteer = Mathf.Lerp(smoothedSteer, input.Steer, Time.deltaTime * steerResponse);

            if (input.JumpPressed)
            {
                jumpBufferTimer = jumpBufferTime;
            }
            else if (jumpBufferTimer > 0f)
            {
                jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);
            }

            if (input.PowerUpPressed && storedPowerUp != PowerUpType.None)
            {
                ActivateStoredPowerUp();
            }

            TickTimers(Time.deltaTime);
            UpdateVisualFeedback(Time.deltaTime);

            if (transform.position.y < fallDeathY)
            {
                RespawnAtCheckpoint();
            }
        }

        private void FixedUpdate()
        {
            UpdateGroundCheck();

            if (!canDrive)
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                return;
            }

            ApplySteering();
            ApplyAccelerationAndGrip();
            ApplyJumpAndGravity();

            // Prevent tiny PhysX seam micro-pops while grounded and not jumping
            if (isGrounded && jumpPadCooldown <= 0f && airborneTimer <= 0f && rb.linearVelocity.y > 0f && rb.linearVelocity.y < 1.5f)
            {
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            }
        }

        public void SetCanDrive(bool enabled) => canDrive = enabled;

        public void SetGravityScale(float scale) => gravityScale = Mathf.Clamp(scale, 0.4f, 1.5f);

        public void SetOpponent(SkyCarController opponent) => opponentCar = opponent;

        public void SetCheckpoint(Vector3 position, Quaternion rotation)
        {
            checkpointPosition = position;
            checkpointRotation = rotation;
            trackForwardYaw = rotation.eulerAngles.y;
        }

        public void SetSurfaceType(TrackSurfaceType surface)
        {
            if (surface == TrackSurfaceType.Normal) return;

            currentSurface = surface;
            surfaceContactTimer = 0.2f;

            if (surface == TrackSurfaceType.SpeedBoost)
            {
                bool wasBoosting = IsNitroActive;
                surfaceBoostTimer = 0.6f;
                if (!wasBoosting)
                {
                    rb.AddForce(TrackForward * 8f, ForceMode.VelocityChange);
                    OnNitroChanged?.Invoke(true);
                }
            }
            else if (surface == TrackSurfaceType.SlowTrap)
            {
                if (!HasShield) surfaceSlowTimer = 0.5f;
            }
            else if (surface == TrackSurfaceType.Recharge)
            {
                if (storedPowerUp == PowerUpType.None)
                {
                    GrantPowerUp(PowerUpType.NitroBoost);
                }
            }
            else if (surface == TrackSurfaceType.Hazard)
            {
                if (shieldGraceTimer > 0f) return;

                if (HasShield)
                {
                    shieldTimer = 0f;
                    shieldGraceTimer = 0.9f;
                    OnShieldChanged?.Invoke(false);
                    OnCollisionImpact?.Invoke(12f);
                }
                else
                {
                    RespawnAtCheckpoint();
                }
            }
        }

        public void GrantPowerUp(PowerUpType type)
        {
            storedPowerUp = type;
            currentVisualScale = new Vector3(baseVisualScale.x * 1.12f, baseVisualScale.y * 1.12f, baseVisualScale.z * 1.12f);
            OnStoredPowerUpChanged?.Invoke(storedPowerUp);
        }

        public void ApplyExternalSlow(float duration)
        {
            if (HasShield) return;
            slowedTimer = Mathf.Max(slowedTimer, duration);
        }

        public void ApplyJumpPadImpulse(float impulseMultiplier = 1.42f)
        {
            if (jumpPadCooldown > 0f) return;

            jumpPadCooldown = 0.35f;
            Vector3 vel = rb.linearVelocity;
            vel.y = jumpImpulse * impulseMultiplier;
            rb.linearVelocity = vel;
            isGrounded = false;
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            currentVisualScale = new Vector3(baseVisualScale.x * 0.92f, baseVisualScale.y * 1.18f, baseVisualScale.z * 0.92f);
            OnJumped?.Invoke();
        }

        public void RespawnAtCheckpoint()
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            float laneOffset = Slot == PlayerSlot.Player1 ? -2.4f : 2.4f;
            Vector3 spawnPos = checkpointPosition + checkpointRotation * Vector3.right * laneOffset + Vector3.up * 0.65f;
            transform.SetPositionAndRotation(spawnPos, checkpointRotation);
            trackForwardYaw = checkpointRotation.eulerAngles.y;
            currentHeadingOffset = 0f;
            currentSurface = TrackSurfaceType.Normal;
            surfaceContactTimer = 0f;
            surfaceBoostTimer = 0f;
            surfaceSlowTimer = 0f;
            slowedTimer = 0f;
            jumpPadCooldown = 0f;
            jumpBufferTimer = 0f;
            smoothedSteer = 0f;
            OnRespawned?.Invoke();
        }

        private void ActivateStoredPowerUp()
        {
            PowerUpType used = storedPowerUp;
            storedPowerUp = PowerUpType.None;
            OnStoredPowerUpChanged?.Invoke(storedPowerUp);

            switch (used)
            {
                case PowerUpType.NitroBoost:
                    bool wasBoosting = IsNitroActive;
                    nitroTimer = nitroDuration;
                    rb.AddForce(TrackForward * 10f, ForceMode.VelocityChange);
                    if (!wasBoosting) OnNitroChanged?.Invoke(true);
                    break;
                case PowerUpType.Shield:
                    shieldTimer = shieldDuration;
                    OnShieldChanged?.Invoke(true);
                    break;
                case PowerUpType.SlowOpponent:
                    if (opponentCar != null) opponentCar.ApplyExternalSlow(slowDuration);
                    break;
            }
        }

        private void TickTimers(float dt)
        {
            bool wasBoosting = IsNitroActive;
            bool hadShield = HasShield;

            if (nitroTimer > 0f) nitroTimer = Mathf.Max(0f, nitroTimer - dt);
            if (surfaceBoostTimer > 0f) surfaceBoostTimer = Mathf.Max(0f, surfaceBoostTimer - dt);
            if (shieldTimer > 0f) shieldTimer = Mathf.Max(0f, shieldTimer - dt);
            if (shieldGraceTimer > 0f) shieldGraceTimer = Mathf.Max(0f, shieldGraceTimer - dt);
            if (slowedTimer > 0f) slowedTimer = Mathf.Max(0f, slowedTimer - dt);
            if (surfaceSlowTimer > 0f) surfaceSlowTimer = Mathf.Max(0f, surfaceSlowTimer - dt);
            if (jumpPadCooldown > 0f) jumpPadCooldown = Mathf.Max(0f, jumpPadCooldown - dt);

            if (surfaceContactTimer > 0f)
            {
                surfaceContactTimer = Mathf.Max(0f, surfaceContactTimer - dt);
                if (surfaceContactTimer <= 0f) currentSurface = TrackSurfaceType.Normal;
            }

            if (wasBoosting && !IsNitroActive) OnNitroChanged?.Invoke(false);
            if (hadShield && !HasShield) OnShieldChanged?.Invoke(false);
        }

        private void UpdateGroundCheck()
        {
            wasGrounded = isGrounded;
            Vector3 origin = transform.position + Vector3.up * 0.45f;
            isGrounded = Physics.SphereCast(origin, 0.36f, Vector3.down, out _, groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore);

            if (isGrounded)
            {
                coyoteTimer = coyoteTime;
                if (!wasGrounded && airborneTimer > 0.14f && rb.linearVelocity.y <= -2.0f)
                {
                    currentVisualScale = new Vector3(baseVisualScale.x * 1.12f, baseVisualScale.y * 0.82f, baseVisualScale.z * 1.06f);
                    OnLanded?.Invoke();
                }
                airborneTimer = 0f;
            }
            else
            {
                airborneTimer += Time.fixedDeltaTime;
                coyoteTimer = Mathf.Max(0f, coyoteTimer - Time.fixedDeltaTime);
            }
        }

        private void ApplySteering()
        {
            // Self-centering track-aligned heading: tilts smoothly into lanes when steering,
            // and automatically straightens back to track forward when released!
            float targetHeading = smoothedSteer * maxSteerHeadingAngle;
            float rate = Mathf.Abs(smoothedSteer) > 0.05f ? headingTurnSpeed : headingReturnSpeed;
            currentHeadingOffset = Mathf.MoveTowards(currentHeadingOffset, targetHeading, rate * Time.fixedDeltaTime);

            rb.MoveRotation(Quaternion.Euler(0f, trackForwardYaw + currentHeadingOffset, 0f));
        }

        private void ApplyAccelerationAndGrip()
        {
            Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            float forwardVel = Vector3.Dot(flatVel, TrackForward);
            float rightVel = Vector3.Dot(flatVel, TrackRight);

            float speedMultiplier = 1f;
            if (IsNitroActive) speedMultiplier *= nitroSpeedMultiplier;
            if (IsSlowed) speedMultiplier *= 0.56f;

            if (isGrounded)
            {
                if (input.Throttle > 0.01f)
                {
                    float accel = forwardVel < -0.5f ? brakeDeceleration : acceleration;
                    if (IsNitroActive) accel *= 1.45f;
                    forwardVel += input.Throttle * accel * Time.fixedDeltaTime;
                }
                else if (input.Throttle < -0.01f)
                {
                    float accel = forwardVel > 0.5f ? brakeDeceleration : reverseAcceleration;
                    forwardVel += input.Throttle * accel * Time.fixedDeltaTime;
                }
                else
                {
                    forwardVel = Mathf.MoveTowards(forwardVel, 0f, coastDrag * Time.fixedDeltaTime);
                }

                if (IsNitroActive && forwardVel < maxForwardSpeed * 1.15f)
                {
                    forwardVel = Mathf.MoveTowards(forwardVel, maxForwardSpeed * nitroSpeedMultiplier, acceleration * 1.2f * Time.fixedDeltaTime);
                }
            }
            else if (Mathf.Abs(input.Throttle) > 0.01f)
            {
                forwardVel += input.Throttle * airForwardControl * Time.fixedDeltaTime;
            }

            float topForward = maxForwardSpeed * speedMultiplier;
            forwardVel = Mathf.Clamp(forwardVel, -maxReverseSpeed, topForward);

            // Responsive lateral lane carving (SkyRoads feel!)
            float slipMod = currentSurface == TrackSurfaceType.Slippery ? 1.25f : 1f;
            float airMod = isGrounded ? 1f : airStrafeMultiplier;
            float desiredRightVel = smoothedSteer * lateralStrafeSpeed * slipMod * airMod;

            float grip = isGrounded
                ? (currentSurface == TrackSurfaceType.Slippery ? slipperyLateralGrip : normalLateralGrip)
                : airLateralGrip;
            rightVel = Mathf.Lerp(rightVel, desiredRightVel, grip * Time.fixedDeltaTime);

            Vector3 newFlat = TrackForward * forwardVel + TrackRight * rightVel;
            rb.linearVelocity = new Vector3(newFlat.x, rb.linearVelocity.y, newFlat.z);
        }

        private void ApplyJumpAndGravity()
        {
            if (jumpBufferTimer > 0f && coyoteTimer > 0f)
            {
                Vector3 vel = rb.linearVelocity;
                vel.y = jumpImpulse;
                rb.linearVelocity = vel;
                coyoteTimer = 0f;
                jumpBufferTimer = 0f;
                isGrounded = false;
                currentVisualScale = new Vector3(baseVisualScale.x * 0.93f, baseVisualScale.y * 1.14f, baseVisualScale.z * 0.93f);
                OnJumped?.Invoke();
            }

            if (!isGrounded)
            {
                rb.AddForce(Vector3.down * (extraFallGravity * gravityScale), ForceMode.Acceleration);
            }
        }

        private void UpdateVisualFeedback(float dt)
        {
            if (visualModel == null) return;

            float targetRoll = -smoothedSteer * (isGrounded ? 8.5f : 11f) * Mathf.Clamp01(CurrentSpeed / 8f + 0.25f);
            float targetPitch = isGrounded
                ? (-input.Throttle * 3.8f + (IsNitroActive ? -3.5f : 0f))
                : Mathf.Clamp(-rb.linearVelocity.y * 1.5f, -16f, 16f);

            visualRoll = Mathf.Lerp(visualRoll, targetRoll, dt * 11f);
            visualPitch = Mathf.Lerp(visualPitch, targetPitch, dt * 10f);
            visualModel.localRotation = Quaternion.Euler(visualPitch, 0f, visualRoll);

            currentVisualScale = Vector3.Lerp(currentVisualScale, baseVisualScale, dt * 12f);
            visualModel.localScale = currentVisualScale;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.contactCount == 0) return;

            // Ignore flat floor tile transitions; only trigger impact on walls, obstacles, or other cars
            Vector3 normal = collision.GetContact(0).normal;
            if (normal.y > 0.55f) return;

            float impact = collision.relativeVelocity.magnitude;
            if (impact > 4.5f)
            {
                OnCollisionImpact?.Invoke(impact);
            }
        }
    }
}
