using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// WP2: Story-driven Daylight Progression (09:00 Morning -> 13:00 Afternoon -> 16:00 Sunset -> 18:00 Evening Twilight),
    /// automatic Corridor & Room 505 Meeting Room evening lights, Room 504 manual Ceiling Light Switch,
    /// plus subtle, soothing in-game Office Ambience audio (automatically muted on the Main Menu!).
    /// </summary>
    public class OfficeAtmosphereController : MonoBehaviour
    {
        public static OfficeAtmosphereController Instance { get; private set; }

        public bool IsOfficeCeilingLightOn { get; private set; }
        public bool IsEveningDim => currentDayProgress >= 0.65f;

        private Light sunLight;
        private Camera mainCam;
        private AudioSource ambienceSource;
        private AudioClip switchClip;

        // Room 504 Ceiling Lights (toggled manually by wall switch near Filing Cabinet)
        private readonly System.Collections.Generic.List<Light> officeCeilingLights = new System.Collections.Generic.List<Light>();
        private readonly System.Collections.Generic.List<Renderer> officeFixtureRenderers = new System.Collections.Generic.List<Renderer>();

        // Automatic Evening Lights (Corridor + Opposite Meeting Room 505)
        private Light corridorLightL;
        private Light corridorLightR;
        private Light meetingRoomLight;
        private readonly System.Collections.Generic.List<Renderer> extFixtureRenderers = new System.Collections.Generic.List<Renderer>();

        private Quaternion targetSunRot;
        private Color targetSunColor;
        private float targetSunIntensity;
        private Color targetSkyBg;
        private Color targetAmbientSky;
        private Color targetAmbientEquator;
        private Color targetAmbientGround;
        private float targetReflectionIntensity = 0.85f;
        private float currentDayProgress;
        private bool darkWarningShown;

        private void Awake()
        {
            Instance = this;
            switchClip = Resources.Load<AudioClip>("Audio/lamp_switch");
        }

        private void Start()
        {
            mainCam = Camera.main;
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional && sunLight == null)
                {
                    sunLight = l;
                }
                else if (l.gameObject.name == "CorridorLightL")
                {
                    corridorLightL = l;
                    corridorLightL.range = 5.4f;
                    corridorLightL.shadows = LightShadows.None;
                }
                else if (l.gameObject.name == "CorridorLightR")
                {
                    corridorLightR = l;
                    corridorLightR.range = 5.4f;
                    corridorLightR.shadows = LightShadows.None;
                }
                else if (l.gameObject.name == "AcrossRoomLight")
                {
                    meetingRoomLight = l;
                    meetingRoomLight.range = 5.2f;
                    meetingRoomLight.shadows = LightShadows.None;
                }
                else if (l.type == LightType.Point &&
                         l.transform.position.y > 2.4f &&
                         l.transform.position.z < 3.4f &&
                         l.gameObject.name != "DeskLampReadingLight" &&
                         l.gameObject.name != "PCBackInspectionLight" &&
                         l.gameObject.name != "DoorExitBeaconLight")
                {
                    // Catches BOTH CeilingGlow and the second unnamed Room 504 ceiling point light
                    officeCeilingLights.Add(l);
                    l.range = 6.0f;
                    l.shadows = LightShadows.None;
                }
            }

            CacheCeilingFixtureRenderers("CeilingFixtureA", officeFixtureRenderers);
            CacheCeilingFixtureRenderers("CeilingFixtureB", officeFixtureRenderers);
            CacheCeilingFixtureRenderers("Corr_LightL", extFixtureRenderers);
            CacheCeilingFixtureRenderers("Corr_LightR", extFixtureRenderers);

            // Opposite Conference Room 505 fallback light + glowing ceiling panel (auto-illuminates at dusk!)
            if (meetingRoomLight == null)
            {
                GameObject mrGo = new GameObject("MeetingRoom505Light");
                mrGo.transform.SetParent(transform, false);
                mrGo.transform.position = new Vector3(0.5f, 3.02f, 8.3f);
                meetingRoomLight = mrGo.AddComponent<Light>();
                meetingRoomLight.type = LightType.Point;
                meetingRoomLight.color = new Color(1.00f, 0.94f, 0.84f);
                meetingRoomLight.range = 5.2f;
                meetingRoomLight.intensity = 0.6f;
                meetingRoomLight.shadows = LightShadows.None;
            }

            GameObject acrossCeil = GameObject.Find("Across_Ceiling");
            if (acrossCeil != null)
            {
                GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "Across_CeilingFixture";
                strip.transform.position = new Vector3(0.5f, 3.27f, 8.3f);
                strip.transform.localScale = new Vector3(1.85f, 0.04f, 0.45f);
                Collider sc = strip.GetComponent<Collider>();
                if (sc != null) Destroy(sc);
                Renderer sr = strip.GetComponent<Renderer>();
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material m = new Material(sh);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.92f, 0.92f, 0.90f));
                m.EnableKeyword("_EMISSION");
                sr.sharedMaterial = m;
                extFixtureRenderers.Add(sr);
            }

            // Subtle office room tone + distant city breeze + faint clock tick (plays only after Main Menu!)
            ambienceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource.loop = true;
            ambienceSource.playOnAwake = false;
            ambienceSource.spatialBlend = 0f;
            ambienceSource.volume = 0f;
            AudioClip clip = Resources.Load<AudioClip>("Audio/office_ambience");
            if (clip != null)
            {
                ambienceSource.clip = clip;
                ambienceSource.Play();
            }

            SetOfficeCeilingLights(true, silent: true);
            ApplyLightingForState(MissionManager.Instance != null ? MissionManager.Instance.CurrentState : MissionState.Prologue_SupervisorCall);
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.OnMissionChanged += HandleMissionChanged;
            }
        }

        private static void CacheCeilingFixtureRenderers(string rootName, System.Collections.Generic.List<Renderer> list)
        {
            GameObject go = GameObject.Find(rootName);
            if (go == null) return;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null) list.Add(r);
            }
        }

        private void OnDestroy()
        {
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.OnMissionChanged -= HandleMissionChanged;
            }
        }

        private void HandleMissionChanged(MissionState state, string _)
        {
            ApplyLightingForState(state);
        }

        public void ToggleOfficeCeilingLights()
        {
            SetOfficeCeilingLights(!IsOfficeCeilingLightOn, silent: false);
        }

        public void SetOfficeCeilingLights(bool on, bool silent = false)
        {
            IsOfficeCeilingLightOn = on;

            if (!silent)
            {
                if (switchClip != null && ambienceSource != null)
                {
                    float master = SoundManager.Instance != null && !SoundManager.Instance.IsMuted ? SoundManager.Instance.MasterVolume : 0f;
                    if (master > 0.01f) ambienceSource.PlayOneShot(switchClip, 0.72f * master);
                }
                else
                {
                    SoundManager.Instance?.Play("ui_click", 0.55f);
                }
            }

            foreach (Light ceilLight in officeCeilingLights)
            {
                if (ceilLight == null) continue;
                ceilLight.enabled = on;
                ceilLight.intensity = on ? 6.8f : 0f;
                ceilLight.color = new Color(1.00f, 0.96f, 0.90f);
            }

            foreach (Renderer r in officeFixtureRenderers)
            {
                if (r == null || r.sharedMaterial == null) continue;
                Material mat = r.material;
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", on ? new Color(1.00f, 0.95f, 0.84f) * 1.4f : Color.black);
                }
            }

            OfficeWorldEnricher.Instance?.UpdateWallSwitchVisual(on, IsEveningDim);

            if (!silent)
            {
                if (on && IsEveningDim && Case01ShiftManager.Instance != null && Case01ShiftManager.Instance.ActivateWellLitOfficeBonus())
                {
                    int sec = Mathf.RoundToInt(Case01ShiftManager.Instance.OneInGameHourSeconds);
                    Case01AudioSynth.Instance?.PlayFocusBoost();
                    MissionManager.Instance?.NotifyStatus($"Office lights ON — Well-Lit Workspace! (+{sec}s Calm Focus & +3 Navigation DHLI)");
                }
                else
                {
                    MissionManager.Instance?.NotifyStatus(on ? "Room 504 ceiling lights switched ON." : "Room 504 ceiling lights switched OFF.");
                }
            }
        }

        public void SetMorningDaylightImmediate()
        {
            currentDayProgress = 0f;
            darkWarningShown = false;
            SetOfficeCeilingLights(true, silent: true);
            EvaluateDaylightTargets(0f);

            if (sunLight != null)
            {
                sunLight.transform.rotation = targetSunRot;
                sunLight.color = targetSunColor;
                sunLight.intensity = targetSunIntensity;
            }
            if (mainCam != null) mainCam.backgroundColor = targetSkyBg;
            RenderSettings.ambientSkyColor = targetAmbientSky;
            RenderSettings.ambientEquatorColor = targetAmbientEquator;
            RenderSettings.ambientGroundColor = targetAmbientGround;
            RenderSettings.reflectionIntensity = targetReflectionIntensity;
            UpdateAutomaticExternalLights(0f);
        }

        /// <summary>
        /// Day 4 (Final Day): sets the time of day directly, 0 = morning, 0.92 = evening dusk (as at the end of Day 1).
        /// immediate = jump there now (behind a fade), otherwise the light glides there as usual.
        /// </summary>
        public void SetDayProgress(float progress, bool immediate)
        {
            currentDayProgress = Mathf.Clamp01(progress);
            EvaluateDaylightTargets(currentDayProgress);
            if (!immediate) return;
            if (sunLight != null)
            {
                sunLight.transform.rotation = targetSunRot;
                sunLight.color = targetSunColor;
                sunLight.intensity = targetSunIntensity;
            }
            if (mainCam != null) mainCam.backgroundColor = targetSkyBg;
            RenderSettings.ambientSkyColor = targetAmbientSky;
            RenderSettings.ambientEquatorColor = targetAmbientEquator;
            RenderSettings.ambientGroundColor = targetAmbientGround;
            RenderSettings.reflectionIntensity = targetReflectionIntensity;
            UpdateAutomaticExternalLights(currentDayProgress);
        }

        private void ApplyLightingForState(MissionState state)
        {
            if (MissionManager.Instance != null && MissionManager.Instance.CurrentDay >= 2)
            {
                currentDayProgress = 0f;
                EvaluateDaylightTargets(0f);
                return;
            }
            if (state <= MissionState.Alex_AnswerFirstCall)
            {
                currentDayProgress = 0f;
            }
            else if (state <= MissionState.Alex_InspectBlogAndPolicy)
            {
                if (Case01ShiftManager.Instance == null || !Case01ShiftManager.Instance.IsShiftRunning)
                {
                    currentDayProgress = Mathf.Max(currentDayProgress, 0.35f);
                }
            }
            else
            {
                // End of Day 1 climax -> evening dusk
                currentDayProgress = 0.92f;
            }
            EvaluateDaylightTargets(currentDayProgress);
        }

        private void EvaluateDaylightTargets(float p)
        {
            p = Mathf.Clamp01(p);
            if (p < 0.45f)
            {
                float k = p / 0.45f;
                targetSunRot = Quaternion.Slerp(Quaternion.Euler(42f, -126f, 0f), Quaternion.Euler(28f, -116f, 0f), k);
                targetSunColor = Color.Lerp(new Color(1.00f, 0.97f, 0.90f), new Color(1.00f, 0.88f, 0.70f), k);
                targetSunIntensity = Mathf.Lerp(1.25f, 1.00f, k);
                targetSkyBg = Color.Lerp(new Color(0.55f, 0.76f, 0.95f), new Color(0.58f, 0.72f, 0.88f), k);
                targetAmbientSky = Color.Lerp(new Color(0.62f, 0.67f, 0.75f), new Color(0.52f, 0.54f, 0.60f), k);
                targetAmbientEquator = Color.Lerp(new Color(0.48f, 0.50f, 0.54f), new Color(0.40f, 0.41f, 0.45f), k);
                targetAmbientGround = Color.Lerp(new Color(0.28f, 0.26f, 0.23f), new Color(0.22f, 0.21f, 0.19f), k);
                targetReflectionIntensity = Mathf.Lerp(0.92f, 0.78f, k);
            }
            else if (p < 0.72f)
            {
                float k = (p - 0.45f) / 0.27f;
                targetSunRot = Quaternion.Slerp(Quaternion.Euler(28f, -116f, 0f), Quaternion.Euler(14f, -104f, 0f), k);
                targetSunColor = Color.Lerp(new Color(1.00f, 0.88f, 0.70f), new Color(1.00f, 0.62f, 0.34f), k);
                targetSunIntensity = Mathf.Lerp(0.92f, 0.42f, k);
                targetSkyBg = Color.Lerp(new Color(0.58f, 0.72f, 0.88f), new Color(0.68f, 0.38f, 0.28f), k);
                targetAmbientSky = Color.Lerp(new Color(0.46f, 0.48f, 0.54f), new Color(0.30f, 0.23f, 0.26f), k);
                targetAmbientEquator = Color.Lerp(new Color(0.35f, 0.36f, 0.40f), new Color(0.20f, 0.15f, 0.17f), k);
                targetAmbientGround = Color.Lerp(new Color(0.19f, 0.18f, 0.17f), new Color(0.10f, 0.08f, 0.09f), k);
                targetReflectionIntensity = Mathf.Lerp(0.72f, 0.42f, k);
            }
            else
            {
                float k = (p - 0.72f) / 0.28f;
                targetSunRot = Quaternion.Slerp(Quaternion.Euler(14f, -104f, 0f), Quaternion.Euler(4f, -94f, 0f), k);
                targetSunColor = Color.Lerp(new Color(1.00f, 0.62f, 0.34f), new Color(0.24f, 0.32f, 0.52f), k);
                targetSunIntensity = Mathf.Lerp(0.42f, 0.08f, k);
                targetSkyBg = Color.Lerp(new Color(0.68f, 0.38f, 0.28f), new Color(0.06f, 0.09f, 0.16f), k);
                targetAmbientSky = Color.Lerp(new Color(0.30f, 0.23f, 0.26f), new Color(0.06f, 0.08f, 0.14f), k);
                targetAmbientEquator = Color.Lerp(new Color(0.20f, 0.15f, 0.17f), new Color(0.04f, 0.05f, 0.09f), k);
                targetAmbientGround = Color.Lerp(new Color(0.10f, 0.08f, 0.09f), new Color(0.02f, 0.025f, 0.04f), k);
                targetReflectionIntensity = Mathf.Lerp(0.42f, 0.20f, k);
            }
        }

        private void UpdateAutomaticExternalLights(float p)
        {
            float dusk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p - 0.55f) / 0.22f));
            // Keep corridor & Meeting Room 505 brightly and warmly lit from frame 1 (boost slightly further at dusk)
            float corrInt = Mathf.Lerp(5.8f, 7.2f, dusk);
            float meetInt = Mathf.Lerp(9.2f, 11.2f, dusk);

            if (corridorLightL != null) corridorLightL.intensity = corrInt;
            if (corridorLightR != null) corridorLightR.intensity = corrInt;
            if (meetingRoomLight != null) meetingRoomLight.intensity = meetInt;

            Color extEmissive = Color.Lerp(new Color(0.96f, 0.94f, 0.88f) * 1.15f, new Color(1.00f, 0.94f, 0.80f) * 1.45f, dusk);
            foreach (Renderer r in extFixtureRenderers)
            {
                if (r == null || r.sharedMaterial == null) continue;
                Material mat = r.material;
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", extEmissive);
            }

            OfficeWorldEnricher.Instance?.UpdateCityEveningWindows(dusk);
        }

        private void Update()
        {
            if (Case01ShiftManager.Instance != null && Case01ShiftManager.Instance.IsShiftRunning)
            {
                currentDayProgress = Case01ShiftManager.Instance.NormalizedShiftProgress;
                EvaluateDaylightTargets(currentDayProgress);

                if (currentDayProgress >= 0.72f && !darkWarningShown && !IsOfficeCeilingLightOn)
                {
                    darkWarningShown = true;
                    OfficeWorldEnricher.Instance?.UpdateWallSwitchVisual(false, true);
                    MissionManager.Instance?.NotifyStatus("Room 504 is getting dark — flip the wall light switch near the Filing Cabinet!");
                }
            }

            UpdateAutomaticExternalLights(currentDayProgress);

            float dt = Time.deltaTime * 0.85f;
            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Slerp(sunLight.transform.rotation, targetSunRot, dt);
                sunLight.color = Color.Lerp(sunLight.color, targetSunColor, dt);
                sunLight.intensity = Mathf.Lerp(sunLight.intensity, targetSunIntensity, dt);
            }
            if (mainCam != null)
            {
                mainCam.backgroundColor = Color.Lerp(mainCam.backgroundColor, targetSkyBg, dt);
            }
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, targetAmbientSky, dt);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, targetAmbientEquator, dt);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, targetAmbientGround, dt);
            RenderSettings.reflectionIntensity = Mathf.Lerp(RenderSettings.reflectionIntensity, targetReflectionIntensity, dt);

            if (ambienceSource != null)
            {
                float targetVol = MainMenuOverlay.IsActive ? 0f : 0.24f;
                ambienceSource.volume = Mathf.MoveTowards(ambienceSource.volume, targetVol, Time.deltaTime * 0.4f);
            }
        }
    }
}
