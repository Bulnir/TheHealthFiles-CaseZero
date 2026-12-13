using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Player settings shared by the Main Menu and the in-game Esc menu, saved in PlayerPrefs:
    /// Master / Music / Effects volume, Mute, Graphics (Low/Medium/High), Fullscreen, Large text.
    /// </summary>
    public static class GameSettings
    {
        private const string KMaster = "HF_Set_Master", KMusic = "HF_Set_Music", KSfx = "HF_Set_Sfx",
                             KMute = "HF_Set_Mute", KGfx = "HF_Set_Graphics", KLarge = "HF_Set_LargeText";

        public static float Master { get; private set; } = 1f;
        public static float Music { get; private set; } = 0.8f;
        public static float Sfx { get; private set; } = 1f;
        public static bool Muted { get; private set; }
        public static int GraphicsTier { get; private set; } = 2;
        public static bool LargeText { get; private set; }

        /// <summary>1.0 normally, 1.15 with "Large text".</summary>
        public static float UiScale => LargeText ? 1.15f : 1f;

        public static event Action Changed;
        private static bool loaded;

        public static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            Master = PlayerPrefs.GetFloat(KMaster, 1f);
            Music = PlayerPrefs.GetFloat(KMusic, 0.8f);
            Sfx = PlayerPrefs.GetFloat(KSfx, 1f);
            Muted = PlayerPrefs.GetInt(KMute, 0) == 1;
            GraphicsTier = Mathf.Clamp(PlayerPrefs.GetInt(KGfx, 2), 0, 2);
            LargeText = PlayerPrefs.GetInt(KLarge, 0) == 1;
            ApplyAudio();
            ApplyGraphics();
            UiScaleManager.Ensure();
        }

        public static void SetMaster(float v) { EnsureLoaded(); Master = Mathf.Clamp01(v); PlayerPrefs.SetFloat(KMaster, Master); ApplyAudio(); Notify(); }
        public static void SetMusic(float v) { EnsureLoaded(); Music = Mathf.Clamp01(v); PlayerPrefs.SetFloat(KMusic, Music); Notify(); }
        public static void SetSfx(float v) { EnsureLoaded(); Sfx = Mathf.Clamp01(v); PlayerPrefs.SetFloat(KSfx, Sfx); Notify(); }
        public static void SetMuted(bool m) { EnsureLoaded(); Muted = m; PlayerPrefs.SetInt(KMute, m ? 1 : 0); ApplyAudio(); Notify(); }
        public static void SetGraphics(int tier) { EnsureLoaded(); GraphicsTier = Mathf.Clamp(tier, 0, 2); PlayerPrefs.SetInt(KGfx, GraphicsTier); ApplyGraphics(); Notify(); }
        public static void SetLargeText(bool on) { EnsureLoaded(); LargeText = on; PlayerPrefs.SetInt(KLarge, on ? 1 : 0); UiScaleManager.Ensure(); Notify(); }

        public static void SetFullscreen(bool on)
        {
            EnsureLoaded();
            if (on)
            {
                Resolution r = Screen.currentResolution;
                Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(Mathf.RoundToInt(Screen.currentResolution.width * 0.75f), Mathf.RoundToInt(Screen.currentResolution.height * 0.75f), FullScreenMode.Windowed);
            }
            Notify();
        }

        public static bool IsFullscreen => Screen.fullScreenMode != FullScreenMode.Windowed;

        private static void Notify()
        {
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        private static void ApplyAudio()
        {
            AudioListener.volume = Muted ? 0f : Master;
        }

        private static void ApplyGraphics()
        {
            int maxLevels = Mathf.Max(1, QualitySettings.names.Length);
            int targetIdx = GraphicsTier == 0 ? 0 : (GraphicsTier == 1 ? maxLevels / 2 : maxLevels - 1);
            QualitySettings.SetQualityLevel(targetIdx, true);
            QualitySettings.vSyncCount = 1;
            Case01PerformanceOptimizer.OptimizeSceneLights();
            if (Camera.main != null)
            {
                var urp = Camera.main.GetComponent<UniversalAdditionalCameraData>();
                if (urp != null)
                {
                    urp.antialiasing = GraphicsTier == 0 ? AntialiasingMode.None : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                    urp.antialiasingQuality = GraphicsTier == 2 ? AntialiasingQuality.High : AntialiasingQuality.Low;
                }
            }
        }
    }

    /// <summary>
    /// Applies the "Large text" setting to every screen-space CanvasScaler (also ones created later):
    /// remembers each scaler's original reference resolution and divides it by GameSettings.UiScale.
    /// </summary>
    public class UiScaleManager : MonoBehaviour
    {
        private static UiScaleManager instance;
        private readonly Dictionary<CanvasScaler, Vector2> baseRes = new Dictionary<CanvasScaler, Vector2>();
        private float nextScan;
        private float appliedScale = -1f;

        public static void Ensure()
        {
            if (!Application.isPlaying) return;
            if (instance == null)
            {
                GameObject go = new GameObject("UiScaleManager");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<UiScaleManager>();
            }
            instance.appliedScale = -1f;
            instance.nextScan = 0f;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.75f;
            float scale = GameSettings.UiScale;
            bool force = !Mathf.Approximately(scale, appliedScale);
            appliedScale = scale;
            foreach (CanvasScaler cs in FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cs == null || cs.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) continue;
                Canvas c = cs.GetComponent<Canvas>();
                if (c == null || c.renderMode == RenderMode.WorldSpace) continue;
                if (cs.gameObject.name.Contains("IntroBriefing")) continue;
                bool isNew = !baseRes.ContainsKey(cs);
                if (isNew) baseRes[cs] = cs.referenceResolution;
                if (isNew || force) cs.referenceResolution = baseRes[cs] / scale;
            }
            ApplyTextFit(scale > 1.001f);
        }

        // With large text the canvas zooms in, but panels anchored to the screen get relatively smaller.
        // Bounded texts (fixed boxes, not sized by a layout/fitter) may then spill over neighbours.
        // While large text is on, let those texts shrink just enough to fit (never below 75 %).
        private readonly Dictionary<Text, (bool fit, int min, int max)> textBackup = new Dictionary<Text, (bool, int, int)>();

        private void ApplyTextFit(bool on)
        {
            if (!on)
            {
                if (textBackup.Count == 0) return;
                foreach (var kv in textBackup)
                {
                    if (kv.Key == null) continue;
                    kv.Key.resizeTextForBestFit = kv.Value.fit;
                    kv.Key.resizeTextMinSize = kv.Value.min;
                    kv.Key.resizeTextMaxSize = kv.Value.max;
                }
                textBackup.Clear();
                return;
            }
            foreach (Text t in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t == null || t.resizeTextForBestFit || textBackup.ContainsKey(t)) continue;
                Canvas c = t.canvas;
                if (c == null || c.renderMode == RenderMode.WorldSpace) continue;
                if (c.rootCanvas != null && c.rootCanvas.name.Contains("MainMenu")) continue;
                if (t.GetComponent<ContentSizeFitter>() != null) continue;
                HorizontalOrVerticalLayoutGroup lg = t.transform.parent != null ? t.transform.parent.GetComponent<HorizontalOrVerticalLayoutGroup>() : null;
                if (lg != null && lg.childControlHeight) continue;
                if (t.GetComponent<LayoutElement>() != null && t.GetComponent<LayoutElement>().flexibleHeight > 0f) continue;
                textBackup[t] = (t.resizeTextForBestFit, t.resizeTextMinSize, t.resizeTextMaxSize);
                t.resizeTextMaxSize = t.fontSize;
                t.resizeTextMinSize = Mathf.Max(8, Mathf.RoundToInt(t.fontSize * 0.75f));
                t.resizeTextForBestFit = true;
            }
        }
    }
}
