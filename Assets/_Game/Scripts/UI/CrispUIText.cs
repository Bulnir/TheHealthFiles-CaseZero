using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// Keeps legacy uGUI text sharp. Panels centred on the screen often land on half pixels,
    /// and the glyphs are then sampled between two pixels, which makes them look blurry.
    /// This turns on Pixel Perfect for every Screen Space Overlay root canvas, including the
    /// ones the game builds in code at runtime. Uses no scene setup: it starts itself.
    /// </summary>
    public class CrispUIText : MonoBehaviour
    {
        private const float CheckInterval = 0.2f;
        private float nextCheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindAnyObjectByType<CrispUIText>() != null) return;
            GameObject go = new GameObject("CrispUIText");
            DontDestroyOnLoad(go);
            go.AddComponent<CrispUIText>();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckInterval;
            Apply();
        }

        public static void Apply()
        {
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (Canvas c in canvases)
            {
                if (c == null || !c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                if (!c.pixelPerfect) c.pixelPerfect = true;
            }
        }
    }
}
