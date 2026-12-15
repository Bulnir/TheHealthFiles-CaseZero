#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HealthFiles.Day3.EditorTools
{
    /// <summary>
    /// Day 3 editor menu: HealthFiles > Play Day 3 (Daniel Shift).
    /// Opens OfficeScene, skips the menu and Days 0-2 (good outcomes, Day 2 evidence) and starts Day 3 morning.
    /// Nothing is saved and OfficeScene.unity is not changed.
    /// </summary>
    public static class DanielDayMenu
    {
        private const string OfficeScenePath = "Assets/_Game/Scenes/OfficeScene.unity";

        [MenuItem("HealthFiles/Play Day 3 (Daniel Shift)", priority = 45)]
        public static void PlayDay3()
        {
            if (EditorApplication.isPlaying)
            {
                if (MissionManager.Instance == null)
                {
                    Debug.LogWarning("[Day3] Open OfficeScene first to jump to Day 3 (Daniel).");
                    return;
                }
                DanielCaseController.SkipToDay3Morning();
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var active = EditorSceneManager.GetActiveScene();
            if (!active.IsValid() || active.path != OfficeScenePath)
                EditorSceneManager.OpenScene(OfficeScenePath, OpenSceneMode.Single);
            SessionState.SetBool(DanielCaseController.AutoDanielSessionKey, true);
            EditorApplication.EnterPlaymode();
        }
    }
}
#endif
