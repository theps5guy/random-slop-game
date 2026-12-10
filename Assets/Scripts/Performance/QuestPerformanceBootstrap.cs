using UnityEngine;

namespace HorrorTag.Performance
{
    /// Conservative baseline for Quest 2/3/3S. Tune per scene after profiling on real headsets.
    /// Does not force texture sizes, render scale, shadows, or foveation because those depend on your art.
    public class QuestPerformanceBootstrap : MonoBehaviour
    {
        [Range(72, 90)] public int targetFrameRate = 72;
        [Range(4, 12)] public int physicsSolverIterations = 6;
        public bool keepScreenAwake = true;

        void Awake()
        {
            Application.targetFrameRate = targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Physics.defaultSolverIterations = physicsSolverIterations;
            if (keepScreenAwake) Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}