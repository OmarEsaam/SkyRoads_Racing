using UnityEngine;
using SkyRoadsRacing.Core;
using SkyRoadsRacing.Vehicle;

namespace SkyRoadsRacing.Track
{
    /// <summary>
    /// Checkpoint or Start/Finish gate placed along a track scene.
    /// Reports passes to RaceManager and updates the car's respawn point.
    /// </summary>
    public class RaceCheckpoint : MonoBehaviour
    {
        [SerializeField] private int checkpointIndex;
        [SerializeField] private bool isFinishLine;

        public int CheckpointIndex => checkpointIndex;
        public bool IsFinishLine => isFinishLine;

        public void Configure(int index, bool finishLine)
        {
            checkpointIndex = index;
            isFinishLine = finishLine;
        }

        private void OnTriggerEnter(Collider other)
        {
            SkyCarController car = other.GetComponentInParent<SkyCarController>();
            if (car == null) return;

            RaceManager manager = RaceManager.Instance;
            if (manager != null)
            {
                manager.NotifyCheckpointPassed(car, this);
            }
        }
    }
}
