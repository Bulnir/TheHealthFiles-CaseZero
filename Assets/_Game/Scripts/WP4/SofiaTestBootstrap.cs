using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace HealthFiles.WP4
{
    /// <summary>
    /// WP4 test scene: lets you play Sofia's case alone, without the 3D office and without Alex's case.
    ///
    /// How to use: menu "HealthFiles > WP4 > Create Sofia Test Scene", then press Play.
    /// (Or add this component to an empty GameObject in an empty scene.)
    ///
    /// It creates only what Sofia's case needs: a camera, an EventSystem for clicks, and the shared
    /// managers (Sound, Evidence, Dialogue, Personalization). It puts Alex's evidence in the inventory
    /// so the "connect to Alex" step works, and applies a test DHLI profile.
    /// </summary>
    public class SofiaTestBootstrap : MonoBehaviour
    {
        public enum TestProfile
        {
            Guided,       // low self-check answers: longer timer, concrete hints
            Balanced,
            Independent   // high self-check answers: shorter timer, short hints
        }

        [Tooltip("Which kind of player to simulate. Change it, then press Play again.")]
        [SerializeField] private TestProfile profile = TestProfile.Balanced;

        [Tooltip("Pretend Alex's case is finished (adds letter_alex, blog_unverified, policy_42, affiliate_link).")]
        [SerializeField] private bool giveAlexEvidence = true;

        [Tooltip("Pretend Alex's Day 1 went well (Alex's callback_good) or badly (callback_bad).")]
        [SerializeField] private bool alexWentWell = true;

        [Tooltip("Shorter shift while testing (seconds). 0 = normal DHLI-adaptive length (6 to 10 minutes).")]
        [SerializeField] private float testShiftSeconds = 0f;

        private void Awake()
        {
            EnsureCamera();
            EnsureEventSystem();

            // Shared managers from WP3 (only if the scene does not have them yet)
            if (SoundManager.Instance == null) gameObject.AddComponent<SoundManager>();
            if (EvidenceManager.Instance == null) gameObject.AddComponent<EvidenceManager>();
            if (DialogueManager.Instance == null) gameObject.AddComponent<DialogueManager>();
            if (PersonalizationManager.Instance == null) gameObject.AddComponent<PersonalizationManager>();
            if (CampaignStateManager.Instance == null) gameObject.AddComponent<CampaignStateManager>();

            if (SofiaCaseController.Instance == null)
                new GameObject("WP4_SofiaCase").AddComponent<SofiaCaseController>();
        }

        private void Start()
        {
            // 1 = Low, 2 = Medium, 3 = High confidence (same scale as the DHLI onboarding self-check)
            int level = profile == TestProfile.Guided ? 1 : (profile == TestProfile.Independent ? 3 : 2);
            PersonalizationManager.Instance.ApplyOnboardingSelfCheck(level, level, level);

            if (giveAlexEvidence)
            {
                EvidenceManager.Instance.AddEvidence("letter_alex");
                EvidenceManager.Instance.AddEvidence("blog_unverified");
                EvidenceManager.Instance.AddEvidence("policy_42");
                EvidenceManager.Instance.AddEvidence("affiliate_link");
            }

            // Shared week state: Day 2 (Rumor Meter on, café cup allowed) and how Alex's day went.
            CampaignStateManager.Instance.SetActiveDay(2);
            CampaignStateManager.Instance.SetNpcOutcome("alex", alexWentWell);

            if (testShiftSeconds > 0f)
                SofiaCaseController.Instance.Shift.OverrideTotalSeconds = testShiftSeconds;

            Debug.Log($"[WP4 TEST] Profile: {profile} ({PersonalizationManager.Instance.GetAssignedModeLabel()}). Starting Sofia's case.");
            SofiaCaseController.Instance.Begin();
        }

        private static void EnsureCamera()
        {
            if (Camera.main != null) return;
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.18f, 0.22f, 1f);
            camGo.AddComponent<AudioListener>(); // needed to hear the sounds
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
