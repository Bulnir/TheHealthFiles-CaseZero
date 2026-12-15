using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HealthFiles.Day4.EditorTools
{
    /// <summary>
    /// Editor menu for the final day: HealthFiles > Play Day 4 (Final Day).
    /// </summary>
    public static class FinalDayMenu
    {
        private const string OfficeScenePath = "Assets/_Game/Scenes/OfficeScene.unity";

        [MenuItem("HealthFiles/Play Day 4 (Final Day)", priority = 50)]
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

        [MenuItem("HealthFiles/Skip to Day 4 (Play mode)", priority = 51)]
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

        [MenuItem("HealthFiles/Skip to Day 4 (Play mode)", true)]
        private static bool SkipToFinalDayValidate()
        {
            return Application.isPlaying;
        }
    }
}
