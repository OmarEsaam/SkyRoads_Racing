using UnityEngine;
using SkyRoadsRacing.Core;
using SkyRoadsRacing.Vehicle;

namespace SkyRoadsRacing.Track
{
    /// <summary>
    /// Applies SkyRoads-inspired surface effects (boost, slow, slippery, hazard, recharge, or jump pad)
    /// to any car driving over or triggering this manually placed track tile.
    /// </summary>
    public class TrackTileEffect : MonoBehaviour
    {
        [SerializeField] private TrackSurfaceType surfaceType = TrackSurfaceType.Normal;
        [SerializeField] private bool isJumpPad;
        [SerializeField] private float jumpPadMultiplier = 1.45f;

        private void OnCollisionStay(Collision collision)
        {
            ApplyToCollider(collision.collider);
        }

        private void OnTriggerEnter(Collider other)
        {
            ApplyToCollider(other);
        }

        private void OnTriggerStay(Collider other)
        {
            ApplyToCollider(other);
        }

        private void ApplyToCollider(Collider other)
        {
            SkyCarController car = other.GetComponentInParent<SkyCarController>();
            if (car == null) return;

            if (surfaceType != TrackSurfaceType.Normal)
            {
                car.SetSurfaceType(surfaceType);
            }
            if (isJumpPad)
            {
                car.ApplyJumpPadImpulse(jumpPadMultiplier);
            }
        }
    }
}
