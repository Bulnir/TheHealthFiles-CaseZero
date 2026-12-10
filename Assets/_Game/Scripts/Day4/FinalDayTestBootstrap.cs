using HealthFiles.WP4;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace HealthFiles.Day4
{
    /// <summary>
    /// Day 4 test scene: plays the final day alone, without the 3D office and without Days 0-3.
    /// Menu "HealthFiles > Day 4 (Final Day) > Create Final Day Test Scene", then press Play.
    ///
    /// Creates only what Day 4 needs (camera, EventSystem, shared managers), fills the inventory with the week's
    /// evidence and sets the citizens' outcomes, so every branch of the final day can be tried from the Inspector.
    /// </summary>
    public class FinalDayTestBootstrap : MonoBehaviour
    {
        public enum TestProfile { Guided, Balanced, Independent }
        public enum MartaReply { NotPlayed, A_DeleteQuietly, B_ReplyKindly, C_Scold }

        [Tooltip("Which kind of player to simulate (DHLI self-check).")]
        [SerializeField] private TestProfile profile = TestProfile.Balanced;

        [Tooltip("Give the player every evidence card of Days 1-3.")]
        [SerializeField] private bool giveWeekEvidence = true;

        [Tooltip("Rumor Meter at the start of Day 4 (screenplay: whatever the player earned on Day 3, 30% if done well).")]
        [Range(0f, 100f)] [SerializeField] private float startRumor = 30f;

        [Header("How the earlier days went (callbacks and epilogue lines)")]
        [SerializeField] private bool lucaGood = true;
        [SerializeField] private bool danielGood = true;
        [SerializeField] private bool sofiaGood = true;
        [SerializeField] private MartaReply martaReply = MartaReply.B_ReplyKindly;
        [Tooltip("Takeaway cups left from the cafe (extra Focus).")]
        [Range(0, 2)] [SerializeField] private int takeawayCups = 1;

        [Tooltip("Shorter clock while testing: real seconds from 09:00 to 12:00. 0 = normal (about 4.5 minutes).")]
        [SerializeField] private float testShiftSeconds = 0f;

        private void Awake()
        {
            EnsureCamera();
            EnsureEventSystem();

            if (SoundManager.Instance == null) gameObject.AddComponent<SoundManager>();
            if (EvidenceManager.Instance == null) gameObject.AddComponent<EvidenceManager>();
            if (DialogueManager.Instance == null) gameObject.AddComponent<DialogueManager>();
            if (PersonalizationManager.Instance == null) gameObject.AddComponent<PersonalizationManager>();
            if (CampaignStateManager.Instance == null) gameObject.AddComponent<CampaignStateManager>();
            if (WP4Audio.Instance == null) gameObject.AddComponent<WP4Audio>();

            if (FinalDayController.Instance == null)
                new GameObject("Day4_FinalDay").AddComponent<FinalDayController>();
        }

        private void Start()
        {
            int level = profile == TestProfile.Guided ? 1 : (profile == TestProfile.Independent ? 3 : 2);
            PersonalizationManager.Instance.ApplyOnboardingSelfCheck(level, level, level);

            if (giveWeekEvidence) FinalDayController.GrantWeekEvidence();

            CampaignStateManager cs = CampaignStateManager.Instance;
            cs.SetActiveDay(4);
            cs.SetRumor(startRumor);
            cs.SetNpcOutcome("luca", lucaGood);
            cs.SetNpcOutcome("daniel", danielGood);
            cs.SetNpcOutcome("sofia", sofiaGood);
            switch (martaReply)
            {
                case MartaReply.A_DeleteQuietly: cs.SetMartaReplyChoice("A"); break;
                case MartaReply.B_ReplyKindly: cs.SetMartaReplyChoice("B"); break;
                case MartaReply.C_Scold: cs.SetMartaReplyChoice("C"); break;
            }
            for (int i = 0; i < takeawayCups; i++) cs.GrantCafeTakeawayCup();

            if (testShiftSeconds > 0f) FinalDayController.Instance.OverrideShiftSeconds = testShiftSeconds;

            Debug.Log($"[Day4 TEST] Profile {profile} ({PersonalizationManager.Instance.GetAssignedModeLabel()}), " +
                      $"rumor {startRumor}%, Marta {martaReply}. Starting the final day.");
            FinalDayController.Instance.Begin();
        }

        private static void EnsureCamera()
        {
            if (Camera.main != null) return;
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.18f, 0.14f, 0.12f, 1f);
            camGo.AddComponent<AudioListener>();
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }
    }
}
