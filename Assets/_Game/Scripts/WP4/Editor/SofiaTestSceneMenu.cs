using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HealthFiles.WP4.EditorTools
{
    /// <summary>
    /// WP4 editor menu: creates and opens the Sofia test scene with one click.
    /// Menu: HealthFiles > WP4 > ...
    /// The test scene lives at Assets/_Game/Scenes/WP4_SofiaTest.unity and never touches OfficeScene.unity.
    /// </summary>
    public static class SofiaTestSceneMenu
    {
        private const string ScenePath = "Assets/_Game/Scenes/WP4_SofiaTest.unity";

        [MenuItem("HealthFiles/WP4/Create Sofia Test Scene")]
        private static void CreateTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new GameObject("WP4 Sofia Test");
            root.AddComponent<SofiaTestBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Selection.activeGameObject = root;
            Debug.Log($"[WP4] Created {ScenePath}. Press Play to test Sofia's case.");
        }

        /// <summary>
        /// One click: opens OfficeScene, presses Play, skips the main menu and Alex's case, and starts Sofia's case
        /// in the real office. Nothing in the scene is changed or saved.
        /// </summary>
        [MenuItem("HealthFiles/WP4/Play Sofia in Office")]
        private static void PlaySofiaInOffice()
        {
            if (EditorApplication.isPlaying)
            {
                SkipToSofia();
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/OfficeScene.unity", OpenSceneMode.Single);
            SessionState.SetBool(SofiaCaseController.AutoSofiaSessionKey, true);
            EditorApplication.EnterPlaymode();
        }

        /// <summary>
        /// Play mode in OfficeScene: skips Alex's case and starts Sofia's case inside the real office.
        /// Gives the player Alex's evidence first so the "connect to Alex" step works. Nothing is saved.
        /// </summary>
        [MenuItem("HealthFiles/WP4/Skip to Sofia in Office (Play mode)")]
        private static void SkipToSofia()
        {
            if (MissionManager.Instance == null)
            {
                Debug.LogWarning("[WP4] Open OfficeScene and press Play first, then use this menu.");
                return;
            }
            if (EvidenceManager.Instance != null)
            {
                EvidenceManager.Instance.AddEvidence("letter_alex");
                EvidenceManager.Instance.AddEvidence("blog_unverified");
                EvidenceManager.Instance.AddEvidence("policy_42");
            }
            MissionManager.Instance.SetState(MissionState.Sofia_Ready);
            Debug.Log("[WP4] Skipped to Sofia_Ready. Sofia's case starts now.");
        }

        [MenuItem("HealthFiles/WP4/Skip to Sofia in Office (Play mode)", true)]
        private static bool SkipToSofiaValidate()
        {
            return Application.isPlaying;
        }

        [MenuItem("HealthFiles/WP4/Open Sofia Test Scene")]
        private static void OpenTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                CreateTestScene();
                return;
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
    }
}
