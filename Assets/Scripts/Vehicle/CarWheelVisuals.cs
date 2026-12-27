using UnityEngine;

namespace SkyRoadsRacing.Vehicle
{
    /// <summary>
    /// Animates wheel child meshes for both Kenney CarKit and ToyCarKit models:
    /// spins all four wheels based on car speed and turns the front wheels with steering.
    /// </summary>
    [RequireComponent(typeof(SkyCarController))]
    public class CarWheelVisuals : MonoBehaviour
    {
        [SerializeField] private float wheelRadius = 0.30f;
        [SerializeField] private float maxSteerAngle = 26f;

        private SkyCarController car;
        private Transform frontLeft;
        private Transform frontRight;
        private Transform backLeft;
        private Transform backRight;
        private float spinSign = 1f;
        private float spinAngle;

        private void Awake()
        {
            car = GetComponent<SkyCarController>();
            Transform model = transform.Find("CarModel");
            if (model == null) return;

            frontLeft = FindDeep(model, "wheel-front-left") ?? FindDeep(model, "wheel-fl");
            frontRight = FindDeep(model, "wheel-front-right") ?? FindDeep(model, "wheel-fr");
            backLeft = FindDeep(model, "wheel-back-left") ?? FindDeep(model, "wheel-bl");
            backRight = FindDeep(model, "wheel-back-right") ?? FindDeep(model, "wheel-br");

            // ToyCarKit models are rotated 180 deg around Y to face +Z, so local X spin sign flips
            if (FindDeep(model, "wheel-fl") != null)
            {
                spinSign = -1f;
            }
        }

        private void LateUpdate()
        {
            float angularDeg = (car.SignedForwardSpeed / Mathf.Max(0.05f, wheelRadius)) * Mathf.Rad2Deg * Time.deltaTime * spinSign;
            spinAngle = Mathf.Repeat(spinAngle + angularDeg, 360f);

            float steerYaw = car.SteerNormalized * maxSteerAngle;
            Quaternion frontRot = Quaternion.Euler(spinAngle, steerYaw, 0f);
            Quaternion backRot = Quaternion.Euler(spinAngle, 0f, 0f);

            if (frontLeft != null) frontLeft.localRotation = frontRot;
            if (frontRight != null) frontRight.localRotation = frontRot;
            if (backLeft != null) backLeft.localRotation = backRot;
            if (backRight != null) backRight.localRotation = backRot;
        }

        private static Transform FindDeep(Transform root, string targetName)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == targetName) return t;
            }
            return null;
        }
    }
}
