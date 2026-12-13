using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// WP2: Visually vibrates the 3D desk telephone and plays a periodic ring sound whenever
    /// a phone call is waiting for the player (Supervisor, Alex, or Sofia).
    /// </summary>
    public class RingingPhoneEffect : MonoBehaviour
    {
        public static RingingPhoneEffect Instance { get; private set; }

        [SerializeField] private float ringIntervalSeconds = 4.2f;
        [SerializeField] private float ringDurationSeconds = 1.0f;
        [SerializeField] private float shakeAngle = 6f;

        private Quaternion baseRotation;
        private float timer;
        private bool isRingingNow;
        private bool shouldRing;
        private Renderer phoneLedRenderer;

        private void Awake()
        {
            Instance = this;
            baseRotation = transform.localRotation;
        }

        public void TriggerImmediateRing()
        {
            if (shouldRing)
            {
                timer = ringIntervalSeconds - 0.05f;
            }
        }

        private void Start()
        {
            Transform ledTf = transform.Find("ConsoleSloped/IPPhone_LED");
            if (ledTf != null) phoneLedRenderer = ledTf.GetComponent<Renderer>();

            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.OnMissionChanged += HandleMissionChanged;
                HandleMissionChanged(MissionManager.Instance.CurrentState, string.Empty);
            }
            if (Case01ShiftManager.Instance != null)
            {
                Case01ShiftManager.Instance.OnShiftStateChanged += HandleShiftChanged;
            }
            RefreshPhoneLcdDisplay();
        }

        private void OnDestroy()
        {
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.OnMissionChanged -= HandleMissionChanged;
            }
            if (Case01ShiftManager.Instance != null)
            {
                Case01ShiftManager.Instance.OnShiftStateChanged -= HandleShiftChanged;
            }
        }

        private void HandleShiftChanged()
        {
            if (MissionManager.Instance != null)
            {
                HandleMissionChanged(MissionManager.Instance.CurrentState, string.Empty);
            }
        }

        private void HandleMissionChanged(MissionState state, string _)
        {
            bool supPending = Case01ShiftManager.Instance != null && Case01ShiftManager.Instance.HasPendingSupervisorCall;
            shouldRing = state == MissionState.Prologue_SupervisorCall
                      || state == MissionState.Alex_AnswerFirstCall
                      || state == MissionState.Alex_ObjectionCall
                      || (state == MissionState.Sofia_Ready && (CampaignStateManager.Instance == null || CampaignStateManager.Instance.ActiveDay >= 2))
                      || state == MissionState.Daniel_Ready
                      || state == MissionState.FinalBoard_Ready
                      || supPending;

            if (shouldRing)
            {
                timer = ringIntervalSeconds - 0.6f; // Ring almost immediately when state starts
            }
            else
            {
                isRingingNow = false;
                transform.localRotation = baseRotation;
            }
        }

        private void Update()
        {
            RefreshPhoneLcdDisplay();

            bool blocked = MainMenuOverlay.IsActive ||
                           (Day1IntroController.Instance != null && Day1IntroController.Instance.IsBlockingPhone) ||
                           IsBeforeTodaysBrief();

            // WP4 (Sofia, Case 02): in Sofia_Ready the phone rings only while Sofia's case has a call waiting.
            bool ringNow = shouldRing;
            if (MissionManager.Instance != null && MissionManager.Instance.CurrentState == MissionState.Sofia_Ready)
                ringNow = HealthFiles.WP4.SofiaCaseController.Instance != null && HealthFiles.WP4.SofiaCaseController.Instance.IsPhoneRinging;

            // WP5 (Daniel, Case 03): in Daniel_Ready the phone rings only while Daniel's case has a call waiting.
            if (MissionManager.Instance != null && MissionManager.Instance.CurrentState == MissionState.Daniel_Ready)
                ringNow = HealthFiles.WP5.DanielCaseController.Instance != null && HealthFiles.WP5.DanielCaseController.Instance.IsPhoneRinging;

            // Day 4 (Final Day): ring only while the final day has a call waiting (morning calls, epilogue).
            if (MissionManager.Instance != null && MissionManager.Instance.CurrentState == MissionState.FinalBoard_Ready)
                ringNow = HealthFiles.Day4.FinalDayController.Instance != null && HealthFiles.Day4.FinalDayController.Instance.IsPhoneRinging;

            // Day 0 (Monday Tutorial): ring only for Ferretti's Manual Pop Quiz and Final Call.
            if (Day0TutorialController.Instance != null && Day0TutorialController.Instance.IsActive)
            {
                ringNow = Day0TutorialController.Instance.IsPhoneRinging;
                blocked = MainMenuOverlay.IsActive ||
                          (DayBriefingAndTvOverlay.Instance != null && DayBriefingAndTvOverlay.Instance.IsOpen);
            }

            if (!ringNow || blocked)
            {
                transform.localRotation = baseRotation;
                UpdatePhoneLed(false);
                return;
            }

            timer += Time.deltaTime;
            if (timer >= ringIntervalSeconds)
            {
                timer = 0f;
                isRingingNow = true;
                SoundManager.Instance?.Play("phone_ring", 0.55f);
            }

            if (isRingingNow)
            {
                if (timer < ringDurationSeconds)
                {
                    float wobble = Mathf.Sin(Time.time * 48f) * shakeAngle;
                    transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, wobble);
                }
                else
                {
                    isRingingNow = false;
                    transform.localRotation = baseRotation;
                }
            }
            UpdatePhoneLed(true);
        }

        /// <summary>
        /// Days 1-4 before the player has read the Daily Brief (walking in, or the clipboard still unread):
        /// nobody calls yet. Alex rings only after GOT IT on the brief.
        /// </summary>
        private static bool IsBeforeTodaysBrief()
        {
            if (DailyBriefClipboard.IsPending) return true;
            if (DayTransitionController.Instance != null && DayTransitionController.Instance.IsPlaying) return true;
            var cs = CampaignStateManager.Instance;
            var mm = MissionManager.Instance;
            return cs != null && cs.ActiveDay >= 1 && mm != null &&
                   (mm.CurrentState == MissionState.Prologue_SupervisorCall || mm.CurrentState == MissionState.Prologue_FindManual);
        }

        private void UpdatePhoneLed(bool incoming)
        {
            if (phoneLedRenderer == null || phoneLedRenderer.sharedMaterial == null) return;
            Material m = phoneLedRenderer.material;
            m.EnableKeyword("_EMISSION");
            if (incoming)
            {
                bool blink = Mathf.FloorToInt(Time.unscaledTime * 3.5f) % 2 == 0;
                Color c = blink ? new Color(1f, 0.22f, 0.22f) : new Color(0.35f, 0.08f, 0.08f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * (blink ? 1.8f : 0.25f));
            }
            else
            {
                Color idle = new Color(0.18f, 0.45f, 0.26f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", idle);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", idle * 0.25f);
            }
        }

        private void RefreshPhoneLcdDisplay()
        {
            if (OfficeWorldEnricher.Instance == null) return;

            string clock = Case01ShiftManager.Instance != null ? Case01ShiftManager.Instance.ShiftClockFormatted : "09:00";
            bool blocked = (Day1IntroController.Instance != null && Day1IntroController.Instance.IsBlockingPhone) || IsBeforeTodaysBrief();
            if (!shouldRing || blocked)
            {
                OfficeWorldEnricher.Instance.UpdatePhoneLcd(false, "DHIO · EXT. 504", clock, "LINE 1 · READY", clock);
                return;
            }

            var (tag, number, sub) = GetActiveCallerDirectoryEntry();
            bool pulse = Mathf.FloorToInt(Time.unscaledTime * 2.2f) % 2 == 0;
            string topTag = pulse ? tag : "RINGING...";
            OfficeWorldEnricher.Instance.UpdatePhoneLcd(true, topTag, number, sub, clock);
        }

        public static (string tag, string number, string label) GetActiveCallerDirectoryEntry()
        {
            var mm = MissionManager.Instance;
            var sm = Case01ShiftManager.Instance;
            if (sm != null && sm.HasPendingSupervisorCall)
            {
                return ("INCOMING · INT.", "EXT. 5001", "DIR. E. FERRETTI");
            }
            if (mm == null) return ("DHIO · EXT. 504", "09:00", "LINE 1 · READY");

            switch (mm.CurrentState)
            {
                case MissionState.Prologue_SupervisorCall:
                    return ("INCOMING · INT.", "EXT. 5001", "DIR. E. FERRETTI");
                case MissionState.Alex_AnswerFirstCall:
                    return ("INCOMING · EXT.", "+39 347 812 4092", "EXTERNAL CALL");
                case MissionState.Alex_ObjectionCall:
                    return ("INCOMING · EXT.", "+39 347 812 4092", "A. MORETTI");
                case MissionState.Sofia_Ready when CampaignStateManager.Instance == null || CampaignStateManager.Instance.ActiveDay >= 2:
                    return ("INCOMING · EXT.", "+39 339 604 1825", "EXTERNAL CALL");
                case MissionState.FinalBoard_Ready:
                    return ("INCOMING · EXT.", "MEDORA", "CITIZEN LINE");
                case MissionState.Daniel_Ready:
                    return ("INCOMING · EXT.", "+39 02 8941 3318", "EXTERNAL CALL");
                default:
                    return ("DHIO · EXT. 504", sm != null ? sm.ShiftClockFormatted : "09:00", "LINE 1 · READY");
            }
        }
    }
}
