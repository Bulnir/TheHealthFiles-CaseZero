#if UNITY_EDITOR
using HealthFiles;
using HealthFiles.Day2;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HealthFiles.Editor
{
    /// <summary>
    /// Clean top-bar quick launchers under HealthFiles/ so you can jump straight into
    /// Main Menu, Day 0, Day 1 (Alex), or Day 2 (Sofia) without manual scene setup or sync clicks.
    /// </summary>
    [InitializeOnLoad]
    public static class HealthFilesDayLauncher
    {
        private const string OfficeScenePath = "Assets/_Game/Scenes/OfficeScene.unity";
        private const string PendingDaySessionKey = "HealthFiles_PendingQuickStartDay";

        private static int pendingDay = -1;
        private static int waitFrames;

        static HealthFilesDayLauncher()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("HealthFiles/Play Main Menu (Normal Start)", priority = 10)]
        public static void PlayMainMenu()
        {
            SessionState.EraseInt(PendingDaySessionKey);
            SessionState.SetBool(SofiaCaseController.AutoSofiaSessionKey, false);

            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                EditorApplication.delayCall += () => LaunchOfficeSceneInPlayMode(-1);
                return;
            }
            LaunchOfficeSceneInPlayMode(-1);
        }

        [MenuItem("HealthFiles/Play Day 0 (Tutorial & Ferretti)", priority = 20)]
        public static void PlayDay0()
        {
            SessionState.SetBool(SofiaCaseController.AutoSofiaSessionKey, false);
            if (EditorApplication.isPlaying)
            {
                ExecuteDayJump(0);
                return;
            }
            LaunchOfficeSceneInPlayMode(0);
        }

        [MenuItem("HealthFiles/Play Day 1 (Alex Shift)", priority = 30)]
        public static void PlayDay1()
        {
            SessionState.SetBool(SofiaCaseController.AutoSofiaSessionKey, false);
            if (EditorApplication.isPlaying)
            {
                ExecuteDayJump(1);
                return;
            }
            LaunchOfficeSceneInPlayMode(1);
        }

        [MenuItem("HealthFiles/Play Day 2 (Sofia Shift)", priority = 40)]
        public static void PlayDay2()
        {
            SessionState.EraseInt(PendingDaySessionKey);
            if (EditorApplication.isPlaying)
            {
                if (MissionManager.Instance == null)
                {
                    Debug.LogWarning("[HealthFiles] Open OfficeScene first to jump to Day 2 (Sofia).");
                    return;
                }
                SofiaCaseController.SkipToDay2Morning();
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureOfficeSceneOpen();
            SessionState.SetBool(SofiaCaseController.AutoSofiaSessionKey, true);
            EditorApplication.EnterPlaymode();
        }

        private static void LaunchOfficeSceneInPlayMode(int targetDay)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureOfficeSceneOpen();

            if (targetDay >= 0)
            {
                SessionState.SetInt(PendingDaySessionKey, targetDay);
            }
            else
            {
                SessionState.EraseInt(PendingDaySessionKey);
            }

            EditorApplication.EnterPlaymode();
        }

        private static void EnsureOfficeSceneOpen()
        {
            var active = EditorSceneManager.GetActiveScene();
            if (!active.IsValid() || active.path != OfficeScenePath)
            {
                EditorSceneManager.OpenScene(OfficeScenePath, OpenSceneMode.Single);
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                int requested = SessionState.GetInt(PendingDaySessionKey, -1);
                if (requested >= 0)
                {
                    SessionState.EraseInt(PendingDaySessionKey);
                    pendingDay = requested;
                    waitFrames = 3;
                    EditorApplication.update -= PollUntilRuntimeReady;
                    EditorApplication.update += PollUntilRuntimeReady;
                }
            }
            else if (state == PlayModeStateChange.ExitingPlayMode)
            {
                pendingDay = -1;
                EditorApplication.update -= PollUntilRuntimeReady;
            }
        }

        private static void PollUntilRuntimeReady()
        {
            if (!EditorApplication.isPlaying || pendingDay < 0)
            {
                pendingDay = -1;
                EditorApplication.update -= PollUntilRuntimeReady;
                return;
            }

            if (waitFrames > 0)
            {
                waitFrames--;
                return;
            }

            if (MissionManager.Instance == null || Day0TutorialController.Instance == null)
            {
                return;
            }

            int dayToRun = pendingDay;
            pendingDay = -1;
            EditorApplication.update -= PollUntilRuntimeReady;
            ExecuteDayJump(dayToRun);
        }

        private static void ExecuteDayJump(int day)
        {
            if (day == 0)
            {
                if (MainMenuOverlay.Instance != null)
                {
                    MainMenuOverlay.Instance.StartGame();
                }
                else
                {
                    Day0TutorialController.Instance?.BeginDay0();
                }
                Debug.Log("[HealthFiles] Quick-started Day 0 (Tutorial & Ferretti Interview).");
            }
            else if (day == 1)
            {
                if (MainMenuOverlay.Instance != null)
                {
                    MainMenuOverlay.Instance.StartGame();
                }
                if (DayBriefingAndTvOverlay.Instance != null)
                {
                    DayBriefingAndTvOverlay.Instance.StopAllCoroutines();
                }
                Day0TutorialController.Instance?.ForceSkipDay0();
                if (CameraViewpointController.Instance != null)
                {
                    CameraViewpointController.Instance.IsCameraLockedByModal = false;
                }
                MissionManager.Instance?.BeginDay1FromDay0();
                Debug.Log("[HealthFiles] Quick-started Day 1 (Alex Shift).");
            }
        }
    }
}
#endif
