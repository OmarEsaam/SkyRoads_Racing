using UnityEngine;

namespace SkyRoadsRacing.UI
{
    /// <summary>
    /// Slowly orbits the Main Menu showcase camera around the live 3D cars and track centerpiece.
    /// </summary>
    public class MenuCameraOrbit : MonoBehaviour
    {
        [SerializeField] private Vector3 focusPoint = new Vector3(0f, 1.0f, 10f);
        [SerializeField] private float distance = 15f;
        [SerializeField] private float height = 5.5f;
        [SerializeField] private float degreesPerSecond = 5.5f;

        private float angle = 155f;

        private void LateUpdate()
        {
            angle += degreesPerSecond * Time.unscaledDeltaTime;
            float rad = angle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Sin(rad) * distance, height, Mathf.Cos(rad) * distance);
            transform.position = focusPoint + offset;
            transform.LookAt(focusPoint + Vector3.up * 0.6f);
        }
    }
}
