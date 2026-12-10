using System.Collections;
using UnityEngine;

namespace HealthFiles.Day4
{
    /// <summary>
    /// Makes a copy of the office scene a stand-alone "Day 4" scene (Assets/_Game/Scenes/Day4_FinalDay.unity).
    /// When the player presses Start on the main menu, the game jumps straight to the final day with the evidence of
    /// Days 1-3, instead of starting Day 0. It does not depend on Day 3 (Daniel): when Day 3 is ready, the normal
    /// OfficeScene reaches Day 4 by itself through MissionState.FinalBoard_Ready.
    /// </summary>
    public class FinalDaySceneStarter : MonoBehaviour
    {
        [Tooltip("Skip the main menu and start Day 4 at once when the scene plays.")]
        [SerializeField] private bool skipMainMenu = false;

        private bool wasMenuActive;
        private bool started;

        private IEnumerator Start()
        {
            yield return null; // let the office managers and the main menu finish their own Start
            FinalDayController.HoldDay0ForFinalDay(); // Start on the main menu must not begin Day 0 in this scene
            wasMenuActive = MainMenuOverlay.IsActive;
            if (skipMainMenu || !wasMenuActive)
            {
                if (MainMenuOverlay.IsActive) MainMenuOverlay.Instance.StartGame();
                yield return null;
                Go();
            }
        }

        private void Update()
        {
            if (started) return;
            bool menu = MainMenuOverlay.IsActive;
            if (wasMenuActive && !menu) StartCoroutine(GoNextFrame()); // "Start" was pressed on the main menu
            wasMenuActive = menu;
        }

        private IEnumerator GoNextFrame()
        {
            started = true;
            yield return null;
            Go();
        }

        private void Go()
        {
            started = true;
            FinalDayController.SkipToFinalDay();
            Debug.Log("[Day4] Stand-alone Day 4 scene: starting the final day with the evidence of Days 1-3.");
        }
    }
}
