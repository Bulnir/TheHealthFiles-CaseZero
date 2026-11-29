using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// Runtime performance & 1080p display optimizer for The Health Files: Case Zero.
    /// Eliminates URP additional punctual light shadow atlas overflow (25 shadow maps in 2048x2048),
    /// stabilizes frame pacing, and applies native 1080p resolution in standalone builds.
    /// </summary>
    public class Case01PerformanceOptimizer : MonoBehaviour
    {
        public static Case01PerformanceOptimizer Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ApplyOptimizations();
        }

        private void Start()
        {
            // Re-run after scene objects finish Start() in case lights were spawned dynamically
            OptimizeSceneLights();
        }

        public void ApplyOptimizations()
        {
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = 60;

#if !UNITY_EDITOR
            if (Display.main != null && Display.main.systemWidth >= 1920 && Display.main.systemHeight >= 1080)
            {
                if (Screen.width < 1920 || Screen.height < 1080)
                {
                    Screen.SetResolution(1920, 1080, FullScreenMode.FullScreenWindow);
                }
            }
#endif
            OptimizeSceneLights();
        }

        public static void OptimizeSceneLights()
        {
            Light[] allLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (Light l in allLights)
            {
                if (l == null) continue;
                if (l.type == LightType.Directional) continue;

                // Keep crisp shadow on the main DeskLampReadingLight; disable extra punctual shadow maps
                // to prevent URP 2048x2048 shadow atlas overflow and reduce GPU shadow pass cost.
                if (l.gameObject.name == "DeskLampReadingLight") continue;

                if (l.shadows != LightShadows.None)
                {
                    l.shadows = LightShadows.None;
                }
            }
        }
    }
}
