using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HealthFiles.Day4.EditorTools
{
    /// <summary>
    /// Editor menu for the final day: HealthFiles > Day 4 (Final Day) > ...
    /// The test scene lives at Assets/_Game/Scenes/Day4_FinalDayTest.unity and never touches OfficeScene.unity.
    /// </summary>
    public static class FinalDayMenu
    {
        private const string ScenePath = "Assets/_Game/Scenes/Day4_FinalDayTest.unity";
        private const string OfficeScenePath = "Assets/_Game/Scenes/OfficeScene.unity";
        private const string Day4ScenePath = "Assets/_Game/Scenes/Day4_FinalDay.unity";

        /// <summary>
        /// Copies OfficeScene.unity to Day4_FinalDay.unity (the original is not changed) and adds a FinalDaySceneStarter:
        /// pressing Start on the main menu of the copy opens Day 4 directly. Run it again to refresh the copy after
        /// WP2 changes the office.
        /// </summary>
        [MenuItem("HealthFiles/Day 4 (Final Day)/Create or Refresh Stand-alone Day 4 Scene")]
        public static void CreateDay4Scene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Day4ScenePath) != null) AssetDatabase.DeleteAsset(Day4ScenePath);
            if (!AssetDatabase.CopyAsset(OfficeScenePath, Day4ScenePath))
            {
                Debug.LogError("[Day4] Could not copy " + OfficeScenePath);
                return;
            }
            var scene = EditorSceneManager.OpenScene(Day4ScenePath, OpenSceneMode.Single);
            new GameObject("Day 4 Scene Starter").AddComponent<FinalDaySceneStarter>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.Refresh();
            Debug.Log($"[Day4] Saved {Day4ScenePath}. Open it and press Play: Start on the main menu goes to Day 4.");
        }

        /// <summary>Batch mode: creates both Day 4 scenes (stand-alone office copy and light test scene).</summary>
        public static void CreateAllDay4ScenesBatch()
        {
            CreateDay4Scene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Day 4 Final Day Test").AddComponent<FinalDayTestBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("HealthFiles/Day 4 (Final Day)/Play Final Day in Office")]
        private static void PlayFinalDayInOffice()
        {
            if (EditorApplication.isPlaying)
            {
                SkipToFinalDay();
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(OfficeScenePath, OpenSceneMode.Single);
            SessionState.SetBool(FinalDayController.AutoStartSessionKey, true);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("HealthFiles/Day 4 (Final Day)/Skip to Final Day (Play mode)")]
        private static void SkipToFinalDay()
        {
            if (MissionManager.Instance == null)
            {
                Debug.LogWarning("[Day4] Open OfficeScene and press Play first, then use this menu.");
                return;
            }
            FinalDayController.SkipToFinalDay();
            Debug.Log("[Day4] Skipped to Day 4 (FinalBoard_Ready) with the evidence of Days 1-3.");
        }

        [MenuItem("HealthFiles/Day 4 (Final Day)/Skip to Final Day (Play mode)", true)]
        private static bool SkipToFinalDayValidate()
        {
            return Application.isPlaying;
        }

        [MenuItem("HealthFiles/Day 4 (Final Day)/Create Final Day Test Scene")]
        private static void CreateTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new GameObject("Day 4 Final Day Test");
            root.AddComponent<FinalDayTestBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Selection.activeGameObject = root;
            Debug.Log($"[Day4] Created {ScenePath}. Press Play to test the final day.");
        }

        [MenuItem("HealthFiles/Day 4 (Final Day)/Open Final Day Test Scene")]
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
