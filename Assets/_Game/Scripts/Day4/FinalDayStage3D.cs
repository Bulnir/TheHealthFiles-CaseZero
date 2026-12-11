using System;
using System.Collections;
using System.Collections.Generic;
using HealthFiles.WP4;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day4
{
    /// <summary>
    /// Day 4 in 3D (Screenplay 4.1 - 4.7). Everything the final day shows in the office, built by code
    /// (zero edits to the scene), with the same tools as Day 0 (camera walks), WP4 (Sofia's 3D visit) and the office
    /// walkers (OfficeHumanModelBuilder, OfficeNpcLocomotion doors):
    ///
    ///   4.1  The player walks into Meeting Room 505 and sits down. Ferretti comes in with her coffee and stands.
    ///        Afterwards she walks back to her office and the player walks across to the Room 504 desk.
    ///   4.3  Ferretti comes to the Room 504 doorway (coffee in hand) after connection D.
    ///   4.4  The player walks to Meeting Room 505: the report is written on the meeting-room screen.
    ///   4.5  The meeting-room screen flickers, Vito fills it (tiny tie included), and at the end it goes dark.
    ///   4.6  Medora Live plays on the meeting-room screen.
    ///   4.7  Evening: the light drops, colleagues leave down the corridor, the office empties. Ferretti in the doorway.
    ///        The player walks out; the hallway TV shows the weather for the first time all week. Fade out, credits.
    ///
    /// Without the 3D office (the Day 4 test scene) every scene just runs its callback, so the day stays playable.
    /// </summary>
    public class FinalDayStage3D : MonoBehaviour
    {
        public static FinalDayStage3D Instance { get; private set; }

        /// <summary>True while a cinematic runs: the clock waits and office clicks are ignored.</summary>
        public bool IsBusy { get; private set; }

        /// <summary>True while the player sits in Meeting Room 505 (report, Vito, publish, Medora Live).</summary>
        public bool InMeetingRoom { get; private set; }

        public bool HasOffice =>
            Camera.main != null && CameraViewpointController.Instance != null && OfficeWorldEnricher.Instance != null;

        // ---- layout (same numbers as Day0TutorialController, SofiaVisitor3D and OfficeNpcLocomotion)
        private static readonly Vector3 CorridorCamStart = new Vector3(-3.65f, 1.62f, 5.02f);
        private static readonly Vector3 MeetingDoorHall = new Vector3(-1.65f, 0f, 5.0f);
        private static readonly Vector3 MeetingThreshold = new Vector3(-1.65f, 0f, 6.48f);
        private static readonly Vector3 MeetingInside = new Vector3(-1.65f, 0f, 7.25f);
        private static readonly Vector3 MeetingBackLeft = new Vector3(-1.45f, 0f, 9.12f);
        private static readonly Vector3 FerrettiBriefSpot = new Vector3(-0.30f, 0f, 9.16f);
        private static readonly Vector3 Room504Outside = new Vector3(-1.75f, 0f, 4.85f);
        private static readonly Vector3 Room504Doorway = new Vector3(-1.75f, 0f, 3.30f);
        private static readonly Vector3 CorridorEast = new Vector3(3.1f, 0f, 4.95f);
        private static readonly Vector3 TvPosition = new Vector3(4.5f, 1.95f, 6.37f);

        private const float FerrettiSpeed = 1.25f;
        private const float Room504DoorOpen = -80f;

        // ---- people
        private Transform ferretti;
        private OfficeHumanModelBuilder.Rig ferrettiRig;
        private OfficeNpcLocomotion ferrettiLoco;
        private bool ferrettiWalking;
        private bool ferrettiTalking;
        private Vector3 ferrettiLookAt;
        private OfficeNpcLocomotion playerDoorToken;
        private readonly List<OfficeHumanModelBuilder.Rig> leavers = new List<OfficeHumanModelBuilder.Rig>();

        // ---- screens
        private MeetingScreen screen;
        private HallwayTv tv;

        // ---- overlay (fade, captions, subtitles, credits)
        private Canvas overlay;
        private Image fade;
        private Text captionTitle;
        private Text captionSub;
        private Text subtitle;
        private float subtitleHide;
        private GameObject credits;
        private RectTransform creditsRoll;
        private Text creditsText;
        private bool creditsSkip;

        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();

        // ------------------------------------------------------------------ setup

        public static FinalDayStage3D Ensure()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("Day4_Stage3D");
            Instance = go.AddComponent<FinalDayStage3D>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildOverlay();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            OfficeNpcActivityCoordinator.MeetingRoomReserved = false;
            ferrettiRig?.Release();
            foreach (OfficeHumanModelBuilder.Rig r in leavers) r?.Release();
            foreach (UnityEngine.Object o in owned) OfficeHumanModelBuilder.DestroyOwned(o);
            owned.Clear();
        }

        /// <summary>Day 4 starts: Room 505 is ours today, Day 0's seated Ferretti is gone, the hallway TV shows the news.</summary>
        public void PrepareDay()
        {
            if (!HasOffice) return;
            DirectorFerretti3D dir = DirectorFerretti3D.Instance;
            if (dir != null)
            {
                dir.EnsureBuilt();
                dir.HideImmediately();
            }
            OfficeNpcActivityCoordinator.MeetingRoomReserved = true;
            // Anyone still sitting in a meeting gets up and goes back to their room.
            foreach (HallwayWalker w in FindObjectsByType<HallwayWalker>(FindObjectsSortMode.None))
            {
                if (OfficeNpcActivityCoordinator.Instance != null && OfficeNpcActivityCoordinator.Instance.GetSeat(w) != null)
                {
                    w.enabled = false;
                    w.enabled = true;
                }
            }
            OfficeNpcLocomotion.GetDoors();
            if (screen == null) screen = MeetingScreen.Build(this);
            if (tv == null) tv = HallwayTv.Build(this);
            tv?.ShowNews();
            BuildFerrettiIfNeeded();
        }

        private void Update()
        {
            OfficeNpcLocomotion.TickDoors(Time.deltaTime); // doors also swing when no office walker is left
            AnimateFerretti();
            screen?.Tick();
            tv?.Tick();
            if (subtitle != null && subtitle.gameObject.activeSelf && Time.unscaledTime > subtitleHide)
                subtitle.gameObject.SetActive(false);
        }

        // ================================================================== 4.1  morning briefing

        /// <summary>Before the day card: stand in the corridor so the game never flashes the desk first.</summary>
        public void PlaceInCorridor()
        {
            if (!HasOffice) return;
            CameraViewpointController cam = CameraViewpointController.Instance;
            cam.IsCameraLockedByModal = true;
            Quaternion rot = Quaternion.LookRotation(MeetingSeatLookAhead() - CorridorCamStart);
            cam.SetTemporaryOverridePose(CorridorCamStart, rot);
            Camera.main.transform.SetPositionAndRotation(CorridorCamStart, rot);
        }

        /// <summary>INT. MEETING ROOM - 8:55. Walk in, sit down, Ferretti comes in with her coffee and stands. Then onReady.</summary>
        public void PlayBriefingArrival(Action onReady) => Run(BriefingArrival(onReady), onReady);

        private IEnumerator BriefingArrival(Action onReady)
        {
            IsBusy = true;
            InMeetingRoom = true;
            ShowCaption("MEETING ROOM 505", "Friday  ·  08:55");

            Vector3 seat = MeetingSeat();
            Vector3 approach = MeetingApproach();
            OfficeNpcLocomotion.Doorway door = MeetingDoor();
            yield return OpenDoor(PlayerToken(), door);
            yield return WalkCamera(new[] { CorridorCamStart, new Vector3(-1.68f, 1.62f, 5.42f), new Vector3(-1.58f, 1.60f, 7.12f), approach },
                                    3.6f, ScreenCenter(), 0.35f, 0.95f);
            ReleaseDoor(PlayerToken());
            yield return MoveCamera(approach, seat, LookRot(seat, ScreenCenter()), 0.75f);
            HideCaption();

            // Ferretti comes in from the corridor, coffee in hand, and stops at the head of the table.
            ShowFerretti(CorridorEast + Vector3.left * 0.6f);
            yield return FerrettiWalk(new[] { MeetingDoorHall }, seat, true);
            yield return OpenDoor(ferrettiLoco, door);
            yield return FerrettiWalk(new[] { MeetingThreshold, MeetingInside }, seat, true);
            ReleaseDoor(ferrettiLoco);
            yield return FerrettiWalk(new[] { MeetingBackLeft, FerrettiBriefSpot }, seat, true);
            yield return FerrettiTurn(seat, 0.4f);
            ferrettiLookAt = seat;
            yield return MoveCamera(seat, seat, LookRot(seat, FerrettiHead()), 0.8f);

            IsBusy = false;
            onReady?.Invoke();
        }

        public void SetFerrettiTalking(bool talking) => ferrettiTalking = talking;

        /// <summary>After the briefing: Ferretti goes back to her office, the player crosses to the Room 504 desk.</summary>
        public void PlayBriefingExit(Action onAtDesk) => Run(BriefingExit(onAtDesk), onAtDesk);

        private IEnumerator BriefingExit(Action onAtDesk)
        {
            IsBusy = true;
            ferrettiTalking = false;
            StartCoroutine(FerrettiBackToOffice(true));
            yield return new WaitForSeconds(0.6f);
            yield return WalkMeetingRoomToDesk();
            InMeetingRoom = false;
            IsBusy = false;
            onAtDesk?.Invoke();
        }

        /// <summary>Stand up in Room 505, out through its glass door, across the corridor, into Room 504, sit at the desk.</summary>
        private IEnumerator WalkMeetingRoomToDesk()
        {
            CameraViewpointController.Instance.IsCameraLockedByModal = true;
            Vector3 deskCam = DeskPose(out Quaternion deskRot);
            Vector3 start = Camera.main.transform.position;
            Vector3 stand = new Vector3(0.32f, 1.60f, 7.20f);
            Vector3[] path =
            {
                stand,
                new Vector3(-1.60f, 1.61f, 7.05f),
                new Vector3(-1.70f, 1.62f, 5.10f),
                new Vector3(-1.72f, 1.61f, 3.05f),
                new Vector3(-1.52f, 1.59f, 0.85f),
                new Vector3(deskCam.x - 0.52f, deskCam.y + 0.14f, deskCam.z)
            };
            SoundManager.Instance?.Play("drawer_slide", 0.3f); // the chair
            yield return MoveCamera(start, stand, LookRot(stand, path[1] + Vector3.up * 0.0f), 0.7f);
            yield return OpenDoor(PlayerToken(), MeetingDoor());
            bool doorTimed = false;
            yield return WalkCamera(path, 4.8f, null, 0f, 0f, u =>
            {
                if (!doorTimed && u > 0.30f)
                {
                    doorTimed = true;
                    ReleaseDoor(PlayerToken()); // Room 505 closes behind us
                    StartCoroutine(SwingRoom504Door(0f, Room504DoorOpen, 0.5f));
                }
                if (u > 0.78f) Room504DoorPivotTowards(0f);
            });
            Room504DoorPivot(0f);
            yield return MoveCamera(path[path.Length - 1], deskCam, deskRot, 0.85f);
            ReleaseCameraToDesk(true);
        }

        // ================================================================== 4.3  Ferretti in the Room 504 doorway

        /// <summary>FERRETTI (from the doorway). She walks up the corridor, opens the glass door and stops in it.</summary>
        public void PlayFerrettiAtDoorway(Action onThere) => Run(FerrettiAtDoorway(onThere), onThere);

        private IEnumerator FerrettiAtDoorway(Action onThere)
        {
            IsBusy = true;
            Vector3 deskCam = DeskPose(out Quaternion deskRot);
            CameraViewpointController.Instance.IsCameraLockedByModal = true;
            yield return MoveCamera(Camera.main.transform.position, deskCam, deskRot, 0.6f);

            ShowFerretti(CorridorEast);
            SoundManager.Instance?.Play("drawer_slide", 0.2f);
            yield return FerrettiWalk(new[] { Room504Outside }, deskCam, false);
            yield return SwingRoom504Door(0f, Room504DoorOpen, 0.6f);
            yield return FerrettiWalk(new[] { Room504Doorway }, deskCam, false);
            yield return FerrettiTurn(deskCam, 0.35f);
            ferrettiLookAt = deskCam;
            yield return MoveCamera(deskCam, deskCam, LookRot(deskCam, FerrettiHead()), 0.7f);
            IsBusy = false;
            onThere?.Invoke();
        }

        /// <summary>Ferretti leaves the doorway and walks back down the corridor.</summary>
        public void FerrettiLeavesDoorway(bool returnCameraToDesk)
        {
            if (!HasOffice || ferrettiRig == null || !ferrettiRig.Visual.gameObject.activeSelf) return;
            ferrettiTalking = false;
            StartCoroutine(FerrettiLeaveDoorwayRoutine());
            if (returnCameraToDesk) ReleaseCameraToDesk();
        }

        /// <summary>Evening: Ferretti steps into Room 504, out of the doorway, so the player can walk out past her.</summary>
        public void FerrettiStepAside()
        {
            if (!HasOffice || ferrettiRig == null || !ferrettiRig.Visual.gameObject.activeSelf) return;
            ferrettiTalking = false;
            StartCoroutine(FerrettiStepAsideRoutine());
        }

        private IEnumerator FerrettiStepAsideRoutine()
        {
            Vector3 aside = new Vector3(-0.85f, 0f, 2.70f);
            yield return FerrettiWalk(new[] { aside }, Vector3.zero, false);
            yield return FerrettiTurn(Room504Doorway, 0.4f);
        }

        private IEnumerator FerrettiLeaveDoorwayRoutine()
        {
            yield return FerrettiWalk(new[] { Room504Outside }, Vector3.zero, false);
            StartCoroutine(SwingRoom504Door(Room504DoorOpen, 0f, 0.8f));
            yield return FerrettiWalk(new[] { CorridorEast, CorridorEast + Vector3.right * 1.6f }, Vector3.zero, false);
            HideFerretti();
        }

        // ================================================================== 4.4 - 4.6  Meeting Room 505

        /// <summary>INT. MEETING ROOM. The player walks from the desk to Room 505 and sits facing the screen.</summary>
        public void PlayWalkToMeetingRoom(Action onSeated) => Run(WalkToMeetingRoom(onSeated), onSeated);

        private IEnumerator WalkToMeetingRoom(Action onSeated)
        {
            IsBusy = true;
            CameraViewpointController.Instance.IsCameraLockedByModal = true;
            Vector3 deskCam = DeskPose(out Quaternion _);
            Vector3 seat = MeetingSeat();
            Vector3 approach = MeetingApproach();
            Vector3 start = Camera.main.transform.position;
            Vector3[] path =
            {
                start,
                new Vector3(deskCam.x - 0.52f, deskCam.y + 0.14f, deskCam.z),
                new Vector3(-1.52f, 1.59f, 0.85f),
                new Vector3(-1.72f, 1.61f, 3.05f),
                new Vector3(-1.70f, 1.62f, 5.10f),
                new Vector3(-1.60f, 1.61f, 7.05f),
                approach
            };
            StartCoroutine(SwingRoom504Door(0f, Room504DoorOpen, 0.6f));
            yield return OpenDoor(PlayerToken(), MeetingDoor());
            screen?.ShowReportDraft();
            yield return WalkCamera(path, 6.2f, ScreenCenter(), 0.75f, 1f);
            StartCoroutine(SwingRoom504Door(Room504DoorOpen, 0f, 0.8f));
            ReleaseDoor(PlayerToken());
            yield return MoveCamera(approach, seat, LookRot(seat, ScreenLookPoint()), 0.75f);
            InMeetingRoom = true;
            IsBusy = false;
            onSeated?.Invoke();
        }

        public void ScreenReportDraft(string footer = null) { screen?.ShowReportDraft(footer); }
        public void ScreenStatement(string body) { screen?.ShowStatement(body); }

        /// <summary>The meeting-room screen flickers, then Vito fills it. onOn runs when he is there.</summary>
        public void PlayVitoFlickerOn(string claim, Action onOn)
        {
            if (!HasOffice || screen == null)
            {
                onOn?.Invoke();
                return;
            }
            StartCoroutine(VitoOnRoutine(claim, onOn));
        }

        private IEnumerator VitoOnRoutine(string claim, Action onOn)
        {
            IsBusy = true;
            SoundManager.Instance?.Play("wrong_buzz", 0.4f);
            ShowSubtitle("The meeting-room screen flickers.", 2.4f);
            yield return screen.Static(1.5f);
            screen.ShowVito(claim);
            SoundManager.Instance?.Play("evidence_unlock", 0.45f);
            yield return new WaitForSeconds(0.9f);
            IsBusy = false;
            onOn?.Invoke();
        }

        public void ScreenVitoClaim(string claim) { screen?.ShowVito(claim); }
        public void ScreenObjection() { if (screen != null) StartCoroutine(screen.Objection()); }

        /// <summary>"The screen goes dark." Then onDark.</summary>
        public void PlayScreenGoesDark(Action onDark)
        {
            if (!HasOffice || screen == null)
            {
                onDark?.Invoke();
                return;
            }
            StartCoroutine(ScreenDarkRoutine(onDark));
        }

        private IEnumerator ScreenDarkRoutine(Action onDark)
        {
            IsBusy = true;
            yield return screen.Static(0.6f);
            screen.ShowDark();
            SoundManager.Instance?.Play("drawer_slide", 0.25f);
            ShowSubtitle("The screen goes dark.", 2.6f);
            yield return new WaitForSeconds(2.4f);
            IsBusy = false;
            onDark?.Invoke();
        }

        /// <summary>Scene 4.6: Medora Live on the meeting-room screen, with the ending's headline and ticker.</summary>
        public void PlayMedoraLive(string tag, string headline, string ticker, Action onDone)
        {
            if (!HasOffice || screen == null)
            {
                onDone?.Invoke();
                return;
            }
            StartCoroutine(MedoraLiveRoutine(tag, headline, ticker, onDone));
        }

        private IEnumerator MedoraLiveRoutine(string tag, string headline, string ticker, Action onDone)
        {
            IsBusy = true;
            yield return screen.Static(0.5f);
            screen.ShowLive(tag, headline, ticker);
            SoundManager.Instance?.Play("objection_sting", 0.45f);
            ShowSubtitle("12:00  ·  Medora Live is on air.", 5f);
            yield return new WaitForSeconds(5.5f);
            IsBusy = false;
            onDone?.Invoke();
        }

        // ================================================================== 4.7  evening

        /// <summary>INT. ROOM 504 - EVENING. The light drops, colleagues leave, the office empties. Then onDone (desk).</summary>
        public void PlayEvening(Action onDone) => Run(EveningRoutine(onDone), onDone);

        private IEnumerator EveningRoutine(Action onDone)
        {
            IsBusy = true;
            CameraViewpointController cam = CameraViewpointController.Instance;
            cam.IsCameraLockedByModal = true;
            yield return FadeTo(1f, 0.9f);
            ShowCaption("ROOM 504  ·  EVENING", "Friday  ·  17:45");

            screen?.ShowOff();
            InMeetingRoom = false;
            OfficeAtmosphereController.Instance?.SetDayProgress(0.92f, true);
            OfficeAtmosphereController.Instance?.SetOfficeCeilingLights(true, true);
            OfficePropInteractions.Instance?.SetDeskLampOn(true, playSound: false);
            foreach (HallwayWalker w in FindObjectsByType<HallwayWalker>(FindObjectsSortMode.None)) w.enabled = false;
            HideFerretti();

            // Stand in the open glass door and look down the corridor towards the exit.
            Room504DoorPivot(Room504DoorOpen);
            Vector3 camPos = new Vector3(-1.62f, 1.58f, 3.55f);
            Quaternion camRot = Quaternion.LookRotation(new Vector3(-5.2f, 1.25f, 5.0f) - camPos);
            cam.SetTemporaryOverridePose(camPos, camRot);
            Camera.main.transform.SetPositionAndRotation(camPos, camRot);
            yield return new WaitForSecondsRealtime(1.6f);
            HideCaption();
            yield return FadeTo(0f, 0.9f);

            ShowSubtitle("The office empties.", 4f);
            // Three colleagues head home past the door: coat on, bag in hand, out through the end of the corridor.
            var routines = new List<Coroutine>
            {
                StartCoroutine(Leaver(0, 1.78f, false, new Vector3(4.4f, 0f, 4.80f), 0.0f, "Good weekend!")),
                StartCoroutine(Leaver(3, 1.64f, true,  new Vector3(4.9f, 0f, 5.20f), 1.3f, null)),
                StartCoroutine(Leaver(2, 1.82f, false, new Vector3(4.6f, 0f, 4.95f), 2.8f, "See you Monday.")),
            };
            foreach (Coroutine c in routines) yield return c;
            yield return new WaitForSeconds(0.6f);
            ShowSubtitle("Room 504 is quiet. Only the desk lamp is still on.", 3.2f);
            yield return new WaitForSeconds(1.2f);

            Room504DoorPivot(0f);
            Vector3 deskCam = DeskPose(out Quaternion deskRot);
            yield return MoveCamera(camPos, deskCam, deskRot, 1.4f);
            ReleaseCameraToDesk();
            IsBusy = false;
            onDone?.Invoke();
        }

        private IEnumerator Leaver(int variant, float height, bool female, Vector3 start, float delay, string line)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Transform body = new GameObject("Day4_LeavingColleague").transform;
            body.SetParent(transform, false);
            body.position = start;
            OfficeHumanModelBuilder.Rig rig = OfficeHumanModelBuilder.Build(body, female, height, variant);
            leavers.Add(rig);
            OfficeNpcLocomotion loco = body.gameObject.AddComponent<OfficeNpcLocomotion>();
            loco.Travelling = true;
            rig.Visual.gameObject.SetActive(true);

            OfficeNpcLocomotion.Doorway exit = OfficeNpcLocomotion.GetDoors()[0];
            bool spoke = false;
            Vector3[] route = { new Vector3(-1.2f, 0f, start.z), exit.Hall, exit.Threshold, exit.Inside };
            for (int i = 0; i < route.Length; i++)
            {
                if (i == 2)
                {
                    float wait = 0f;
                    while (!loco.ClaimDoor(exit) && wait < 2.5f) { wait += Time.deltaTime; rig.Pose(0f, 0f, Time.deltaTime); yield return null; }
                    wait = 0f;
                    while (!exit.IsOpen && wait < 1.5f) { wait += Time.deltaTime; rig.Pose(0f, 0f, Time.deltaTime); yield return null; }
                }
                yield return WalkBody(body, rig, route[i], 1.3f, () =>
                {
                    if (!spoke && line != null && body.position.x < 0.2f)
                    {
                        spoke = true;
                        ShowSubtitle($"<i>(from the corridor)</i>  \"{line}\"", 2.6f);
                    }
                });
            }
            loco.ReleaseDoor();
            rig.Visual.gameObject.SetActive(false);
        }

        // ================================================================== 4.7  the player walks out

        /// <summary>
        /// "The player walks out. The hallway TV, for the first time all week, shows the weather. FADE OUT."
        /// onTv runs when the TV switches to the weather; onFadedOut when the screen is black.
        /// </summary>
        public void PlayWalkOut(Action onTv, Action onFadedOut)
        {
            if (!HasOffice)
            {
                onTv?.Invoke();
                StartCoroutine(FadeOnlyRoutine(onFadedOut));
                return;
            }
            StartCoroutine(WalkOutRoutine(onTv, onFadedOut));
        }

        private IEnumerator FadeOnlyRoutine(Action onFadedOut)
        {
            yield return FadeTo(1f, 1.4f);
            onFadedOut?.Invoke();
        }

        private IEnumerator WalkOutRoutine(Action onTv, Action onFadedOut)
        {
            IsBusy = true;
            CameraViewpointController.Instance.IsCameraLockedByModal = true;
            Vector3 deskCam = DeskPose(out Quaternion _);
            Vector3 start = Camera.main.transform.position;
            Vector3 tvStop = new Vector3(2.55f, 1.62f, 4.70f);
            Vector3[] toTv =
            {
                start,
                new Vector3(deskCam.x - 0.52f, deskCam.y + 0.14f, deskCam.z),
                new Vector3(-1.52f, 1.59f, 0.85f),
                new Vector3(-1.72f, 1.61f, 3.05f),
                new Vector3(-1.55f, 1.62f, 4.80f),
                new Vector3(0.60f, 1.62f, 4.75f),
                tvStop
            };
            StartCoroutine(SwingRoom504Door(0f, Room504DoorOpen, 0.6f));
            bool tvOn = false;
            yield return WalkCamera(toTv, 6.4f, TvPosition, 0.62f, 0.92f, u =>
            {
                if (!tvOn && u > 0.70f)
                {
                    tvOn = true;
                    tv?.ShowWeather();
                    onTv?.Invoke();
                }
                if (u > 0.68f) Room504DoorPivotTowards(0f);
            });
            Room504DoorPivot(0f);
            yield return MoveCamera(tvStop, tvStop, LookRot(tvStop, TvPosition), 0.5f);
            yield return new WaitForSeconds(4.2f);

            // Out through the end of the corridor.
            OfficeNpcLocomotion.Doorway exit = OfficeNpcLocomotion.GetDoors()[0];
            yield return OpenDoor(PlayerToken(), exit);
            Vector3 exitCam = new Vector3(exit.Hall.x + 0.3f, 1.62f, 5.0f);
            Coroutine walk = StartCoroutine(WalkCamera(new[] { tvStop, new Vector3(0.5f, 1.62f, 4.95f), new Vector3(-3.2f, 1.62f, 5.0f), exitCam },
                                                       5.2f, null, 0f, 0f));
            yield return new WaitForSeconds(3.6f);
            yield return FadeTo(1f, 1.6f);
            yield return walk;
            ReleaseDoor(PlayerToken());
            IsBusy = false;
            onFadedOut?.Invoke();
        }

        // ================================================================== credits

        /// <summary>CREDITS over black (the screen must already be black). Skippable. Then onDone.</summary>
        public void PlayCredits(string text, Action onDone)
        {
            StartCoroutine(CreditsRoutine(text, onDone));
        }

        private IEnumerator CreditsRoutine(string text, Action onDone)
        {
            IsBusy = true;
            overlay.gameObject.SetActive(true);
            SetFade(1f);
            HideCaption();
            creditsText.text = text;
            credits.SetActive(true);
            credits.transform.SetAsLastSibling();
            creditsSkip = false;
            yield return null;
            float h = creditsText.preferredHeight;
            creditsRoll.sizeDelta = new Vector2(creditsRoll.sizeDelta.x, h);
            float y = -380f;
            float end = h + 380f;
            creditsRoll.anchoredPosition = new Vector2(0f, y);
            while (y < end && !creditsSkip)
            {
                y += 46f * Time.unscaledDeltaTime;
                creditsRoll.anchoredPosition = new Vector2(0f, y);
                yield return null;
            }
            credits.SetActive(false);

            // Back at the desk in the evening, behind the black screen.
            if (HasOffice)
            {
                tv?.ShowWeather();
                HideFerretti(); // she went home too
                OfficeAtmosphereController.Instance?.SetDayProgress(0.92f, true);
                Room504DoorPivot(0f);
                ReleaseCameraToDesk(true);
            }
            IsBusy = false;
            onDone?.Invoke();
            yield return FadeTo(0f, 0.8f);
        }

        /// <summary>Re-applies the evening light (MissionManager state changes reset the office to morning on Day 2+).</summary>
        public void KeepEvening()
        {
            OfficeAtmosphereController.Instance?.SetDayProgress(0.92f, true);
        }

        // ================================================================== Ferretti

        private void BuildFerrettiIfNeeded()
        {
            if (ferrettiRig != null) return;
            ferretti = new GameObject("Day4_DirectorFerretti").transform;
            ferretti.SetParent(transform, false);
            ferrettiRig = OfficeHumanModelBuilder.Build(ferretti, true, 1.70f, 1);
            // Her portrait: charcoal-slate blazer, ivory blouse, dark trousers, chestnut-espresso bob.
            Tint(ferrettiRig, 1, new Color(0.25f, 0.27f, 0.30f));
            Tint(ferrettiRig, 2, new Color(0.17f, 0.18f, 0.20f));
            Tint(ferrettiRig, 3, new Color(0.93f, 0.91f, 0.86f));
            Tint(ferrettiRig, 4, new Color(0.10f, 0.09f, 0.09f));
            Tint(ferrettiRig, 5, new Color(0.22f, 0.14f, 0.09f));
            ferrettiLoco = ferretti.gameObject.AddComponent<OfficeNpcLocomotion>();
            ferrettiLoco.Priority = -50; // the Director goes first in the corridor
            ferrettiRig.Visual.gameObject.SetActive(false);
        }

        private void ShowFerretti(Vector3 at)
        {
            BuildFerrettiIfNeeded();
            ferretti.position = at;
            ferretti.rotation = Quaternion.LookRotation(Vector3.left);
            ferrettiRig.Visual.gameObject.SetActive(true);
        }

        private void HideFerretti()
        {
            if (ferrettiRig == null) return;
            ferrettiWalking = false;
            ferrettiTalking = false;
            ferrettiLoco.Travelling = false;
            ferrettiLoco.ReleaseDoor();
            ferrettiRig.Visual.gameObject.SetActive(false);
        }

        private Vector3 FerrettiHead()
        {
            if (ferrettiRig != null && ferrettiRig.Head != null) return ferrettiRig.Head.position + Vector3.up * 0.05f;
            return ferretti != null ? ferretti.position + Vector3.up * 1.58f : Vector3.up * 1.58f;
        }

        private IEnumerator FerrettiWalk(Vector3[] points, Vector3 lookAtEnd, bool _)
        {
            ferrettiWalking = true;
            ferrettiLoco.Travelling = true;
            foreach (Vector3 p in points) yield return WalkBody(ferretti, ferrettiRig, p, FerrettiSpeed, null);
            ferrettiLoco.Travelling = false;
            ferrettiWalking = false;
        }

        private IEnumerator FerrettiTurn(Vector3 point, float seconds)
        {
            Vector3 flat = point - ferretti.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) yield break;
            Quaternion from = ferretti.rotation, to = Quaternion.LookRotation(flat.normalized);
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                ferretti.rotation = Quaternion.Slerp(from, to, t / seconds);
                yield return null;
            }
            ferretti.rotation = to;
        }

        private IEnumerator FerrettiBackToOffice(bool fromMeetingRoom)
        {
            if (ferretti == null || !ferretti.gameObject.activeInHierarchy || !ferrettiRig.Visual.gameObject.activeSelf) yield break;
            if (fromMeetingRoom)
            {
                OfficeNpcLocomotion.Doorway door = MeetingDoor();
                yield return FerrettiWalk(new[] { MeetingBackLeft, MeetingInside }, Vector3.zero, false);
                yield return OpenDoor(ferrettiLoco, door);
                yield return FerrettiWalk(new[] { MeetingThreshold, MeetingDoorHall }, Vector3.zero, false);
                ReleaseDoor(ferrettiLoco);
            }
            // Down the corridor to her own office behind the east door.
            OfficeNpcLocomotion.Doorway office = OfficeNpcLocomotion.GetDoors()[1];
            yield return FerrettiWalk(new[] { office.Hall }, Vector3.zero, false);
            yield return OpenDoor(ferrettiLoco, office);
            yield return FerrettiWalk(new[] { office.Threshold, office.Inside }, Vector3.zero, false);
            ReleaseDoor(ferrettiLoco);
            HideFerretti();
        }

        private void AnimateFerretti()
        {
            if (ferrettiRig == null || ferrettiWalking || !ferrettiRig.Visual.gameObject.activeSelf) return;
            float t = Time.time;
            ferrettiRig.Pose(0f, 0f, Time.deltaTime);
            // For once standing still: a slow breath, a nod while she speaks, eyes on the player.
            float nod = ferrettiTalking ? Mathf.Sin(t * 2.6f) * 3.5f : Mathf.Sin(t * 0.9f) * 1.2f;
            float turn = ferrettiTalking ? Mathf.Sin(t * 0.7f) * 6f : Mathf.Sin(t * 0.35f) * 3f;
            ferrettiRig.Head.localRotation = Quaternion.Euler(-4f + nod, turn, 0f);
        }

        // ================================================================== walking helpers

        private static IEnumerator WalkBody(Transform body, OfficeHumanModelBuilder.Rig rig, Vector3 target, float speed, Action onStep)
        {
            target.y = 0f;
            float stuck = 0f;
            while (true)
            {
                Vector3 to = target - body.position;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance < 0.03f || stuck > 12f) break;
                float step = Mathf.Min(distance, speed * Time.deltaTime);
                Vector3 dir = to / distance;
                body.position += dir * step;
                body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
                rig.Pose(step, speed, Time.deltaTime);
                onStep?.Invoke();
                stuck += Time.deltaTime;
                yield return null;
            }
            body.position = new Vector3(target.x, body.position.y, target.z);
        }

        private OfficeNpcLocomotion PlayerToken()
        {
            if (playerDoorToken == null)
            {
                GameObject go = new GameObject("Day4_PlayerDoorToken");
                go.transform.SetParent(transform, false);
                playerDoorToken = go.AddComponent<OfficeNpcLocomotion>();
                playerDoorToken.Priority = -100;
            }
            return playerDoorToken;
        }

        private static OfficeNpcLocomotion.Doorway MeetingDoor()
        {
            OfficeNpcLocomotion.Doorway[] doors = OfficeNpcLocomotion.GetDoors();
            OfficeNpcLocomotion.Doorway d = doors[2];
            if (d.Pivot == null && DirectorFerretti3D.Instance != null) d.Pivot = DirectorFerretti3D.Instance.MeetingDoorSwingPivot;
            return d;
        }

        private static IEnumerator OpenDoor(OfficeNpcLocomotion who, OfficeNpcLocomotion.Doorway door)
        {
            if (who == null || door == null || door.Pivot == null) yield break;
            float wait = 0f;
            while (!who.ClaimDoor(door) && wait < 2f)
            {
                wait += Time.deltaTime;
                yield return null;
            }
            if (door.Owner != who)
            {
                door.Owner = who; // the story cannot wait for a colleague: take the door
                door.Used = true;
            }
            SoundManager.Instance?.Play("drawer_slide", 0.3f);
            wait = 0f;
            while (!door.IsOpen && wait < 1.5f)
            {
                wait += Time.deltaTime;
                yield return null;
            }
        }

        private static void ReleaseDoor(OfficeNpcLocomotion who)
        {
            if (who != null) who.ReleaseDoor();
        }

        private static Transform Room504Pivot => OfficeWorldEnricher.Instance != null ? OfficeWorldEnricher.Instance.DoorSwingPivot : null;

        private static void Room504DoorPivot(float angle)
        {
            Transform p = Room504Pivot;
            if (p != null) p.localRotation = Quaternion.Euler(0f, angle, 0f);
        }

        private static void Room504DoorPivotTowards(float angle)
        {
            Transform p = Room504Pivot;
            if (p == null) return;
            float a = Mathf.MoveTowardsAngle(p.localEulerAngles.y, angle, Time.deltaTime * 110f);
            p.localRotation = Quaternion.Euler(0f, a, 0f);
        }

        private static IEnumerator SwingRoom504Door(float from, float to, float seconds)
        {
            Transform p = Room504Pivot;
            if (p == null) yield break;
            SoundManager.Instance?.Play("drawer_slide", 0.35f);
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                p.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(from, to, t / seconds), 0f);
                yield return null;
            }
            p.localRotation = Quaternion.Euler(0f, to, 0f);
        }

        // ================================================================== camera helpers

        private Vector3 MeetingSeat()
        {
            DirectorFerretti3D dir = DirectorFerretti3D.Instance;
            return dir != null ? dir.GetPlayerSeatCameraPos() + new Vector3(0f, -0.02f, 0.30f) : new Vector3(0.55f, 1.29f, 7.56f);
        }

        private Vector3 MeetingApproach()
        {
            DirectorFerretti3D dir = DirectorFerretti3D.Instance;
            return dir != null ? dir.GetPlayerApproachPos() : new Vector3(0.40f, 1.58f, 7.18f);
        }

        private Vector3 MeetingSeatLookAhead() => new Vector3(-1.6f, 1.55f, 6.2f);

        private Vector3 ScreenCenter() => screen != null ? screen.Center : new Vector3(0.55f, 1.75f, 9.96f);

        /// <summary>A little below the screen centre: the dialogue bar covers the bottom of the view.</summary>
        private Vector3 ScreenLookPoint() => ScreenCenter() + Vector3.down * 0.32f;

        private static Quaternion LookRot(Vector3 from, Vector3 to) => Quaternion.LookRotation((to - from).normalized, Vector3.up);

        private static Vector3 DeskPose(out Quaternion rotation)
        {
            Vector3 pos = new Vector3(0f, 1.44f, 0.36f);
            rotation = Quaternion.LookRotation(new Vector3(0f, 1.05f, 1.45f) - pos);
            CameraViewpointController cam = CameraViewpointController.Instance;
            if (cam == null) return pos;
            foreach (CameraViewpoint vp in cam.Viewpoints)
            {
                if (vp != null && vp.viewpointId == "Desk")
                {
                    rotation = vp.transform.rotation;
                    return vp.transform.position;
                }
            }
            return pos;
        }

        /// <summary>Gives the camera back to the normal desk view (keys, turning, parallax).</summary>
        public void ReleaseCameraToDesk(bool immediate = false)
        {
            CameraViewpointController cam = CameraViewpointController.Instance;
            if (cam == null) return;
            cam.ClearTemporaryOverridePose();
            if (immediate) cam.JumpToViewpointImmediate("Desk");
            else cam.MoveToViewpoint("Desk");
            cam.IsCameraLockedByModal = false;
            InMeetingRoom = false;
        }

        private static IEnumerator MoveCamera(Vector3 from, Vector3 to, Quaternion toRot, float seconds)
        {
            CameraViewpointController cam = CameraViewpointController.Instance;
            Quaternion fromRot = Camera.main.transform.rotation;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / seconds));
                cam.SetTemporaryOverridePose(Vector3.Lerp(from, to, u), Quaternion.Slerp(fromRot, toRot, u));
                yield return null;
            }
            cam.SetTemporaryOverridePose(to, toRot);
        }

        /// <summary>
        /// First-person walk along a smooth path (Catmull-Rom). The view looks ahead along the path and turns to the
        /// focus point between focusFrom and focusTo (fractions of the walk). Footsteps and a light head bob.
        /// </summary>
        private static IEnumerator WalkCamera(Vector3[] path, float seconds, Vector3? focus, float focusFrom, float focusTo,
                                              Action<float> onProgress = null)
        {
            CameraViewpointController cam = CameraViewpointController.Instance;
            float t = 0f;
            int lastStep = -1;
            float steps = seconds * 1.75f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / seconds);
                float w = Mathf.SmoothStep(0f, 1f, u);
                Vector3 pos = Chain(path, w);
                Vector3 ahead = Chain(path, Mathf.Min(1f, w + 0.06f)) - pos;
                ahead.y *= 0.3f;
                if (ahead.sqrMagnitude < 0.0001f) ahead = Camera.main.transform.forward;
                Quaternion rot = Quaternion.LookRotation(ahead.normalized, Vector3.up);
                if (focus.HasValue && focusTo > focusFrom)
                {
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(focusFrom, focusTo, u));
                    rot = Quaternion.Slerp(rot, LookRot(pos, focus.Value), k);
                }
                float phase = u * steps;
                int step = Mathf.FloorToInt(phase);
                float weight = 1f - Mathf.SmoothStep(0.86f, 1f, u);
                if (step > lastStep && u < 0.94f)
                {
                    lastStep = step;
                    Case01AudioSynth.Instance?.PlayFootstep(step % 2 == 1);
                }
                pos += new Vector3(Mathf.Sin(phase * Mathf.PI) * 0.010f, Mathf.Abs(Mathf.Sin(phase * Mathf.PI)) * 0.024f, 0f) * weight;
                cam.SetTemporaryOverridePose(pos, rot);
                onProgress?.Invoke(u);
                yield return null;
            }
            onProgress?.Invoke(1f);
        }

        private static Vector3 Chain(Vector3[] p, float u)
        {
            if (p.Length == 1) return p[0];
            int segments = p.Length - 1;
            float f = Mathf.Clamp01(u) * segments;
            int i = Mathf.Min(segments - 1, Mathf.FloorToInt(f));
            float t = f - i;
            Vector3 p0 = p[Mathf.Max(0, i - 1)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(p.Length - 1, i + 2)];
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>Runs a 3D scene, or the callback at once when there is no office.</summary>
        private void Run(IEnumerator routine, Action fallback)
        {
            if (!HasOffice)
            {
                fallback?.Invoke();
                return;
            }
            StartCoroutine(routine);
        }

        // ================================================================== overlay

        private void BuildOverlay()
        {
            overlay = WP4UI.CreateCanvas("Day4_Stage3D_Overlay", 40);
            overlay.transform.SetParent(transform, false);

            RectTransform f = WP4UI.MakePanel(overlay.transform, "Fade", Color.black, false);
            WP4UI.Fill(f);
            fade = f.GetComponent<Image>();
            fade.raycastTarget = false;

            captionTitle = WP4UI.MakeText(overlay.transform, "", 34, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            RectTransform ct = captionTitle.rectTransform;
            ct.anchorMin = ct.anchorMax = new Vector2(0.5f, 0.5f);
            ct.sizeDelta = new Vector2(1100f, 60f);
            ct.anchoredPosition = new Vector2(0f, 26f);
            captionTitle.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            captionSub = WP4UI.MakeText(overlay.transform, "", 19, new Color(1f, 0.86f, 0.55f), TextAnchor.MiddleCenter);
            RectTransform cs = captionSub.rectTransform;
            cs.anchorMin = cs.anchorMax = new Vector2(0.5f, 0.5f);
            cs.sizeDelta = new Vector2(1100f, 40f);
            cs.anchoredPosition = new Vector2(0f, -22f);
            captionSub.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);

            subtitle = WP4UI.MakeText(overlay.transform, "", 19, new Color(1f, 0.95f, 0.85f), TextAnchor.MiddleCenter, FontStyle.Italic);
            RectTransform st = subtitle.rectTransform;
            st.anchorMin = st.anchorMax = new Vector2(0.5f, 1f);
            st.pivot = new Vector2(0.5f, 1f);
            st.sizeDelta = new Vector2(1100f, 40f);
            st.anchoredPosition = new Vector2(0f, -118f);
            subtitle.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);
            subtitle.gameObject.SetActive(false);

            // Credits roll
            RectTransform c = WP4UI.MakePanel(overlay.transform, "Credits", Color.black);
            WP4UI.Fill(c);
            c.gameObject.AddComponent<RectMask2D>();
            credits = c.gameObject;
            creditsRoll = WP4UI.MakeEmpty(c, "Roll");
            creditsRoll.anchorMin = creditsRoll.anchorMax = new Vector2(0.5f, 0f);
            creditsRoll.pivot = new Vector2(0.5f, 1f);
            creditsRoll.sizeDelta = new Vector2(900f, 1000f);
            creditsText = WP4UI.MakeText(creditsRoll, "", 18, new Color(0.92f, 0.90f, 0.86f), TextAnchor.UpperCenter);
            WP4UI.Fill(creditsText.rectTransform);
            Button skip = WP4UI.MakeButton(c, "Skip  ›", new Color(1f, 1f, 1f, 0.12f), new Color(1f, 1f, 1f, 0.8f), () => creditsSkip = true, 30f, 13);
            RectTransform sk = skip.GetComponent<RectTransform>();
            sk.anchorMin = sk.anchorMax = new Vector2(1f, 0f);
            sk.pivot = new Vector2(1f, 0f);
            sk.sizeDelta = new Vector2(110f, 30f);
            sk.anchoredPosition = new Vector2(-18f, 16f);
            credits.SetActive(false);

            SetFade(0f);
            HideCaption();
        }

        private void SetFade(float a)
        {
            fade.color = new Color(0f, 0f, 0f, a);
            fade.gameObject.SetActive(a > 0.001f);
        }

        private IEnumerator FadeTo(float target, float seconds)
        {
            float from = fade.gameObject.activeSelf ? fade.color.a : 0f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                SetFade(Mathf.Lerp(from, target, t / seconds));
                yield return null;
            }
            SetFade(target);
        }

        private void ShowCaption(string title, string sub)
        {
            captionTitle.text = title;
            captionSub.text = sub;
            captionTitle.gameObject.SetActive(true);
            captionSub.gameObject.SetActive(true);
        }

        private void HideCaption()
        {
            captionTitle.gameObject.SetActive(false);
            captionSub.gameObject.SetActive(false);
        }

        /// <summary>A short line at the top of the screen (stage directions, voices from the corridor).</summary>
        public void ShowSubtitle(string text, float seconds)
        {
            subtitle.text = text;
            subtitle.gameObject.SetActive(true);
            subtitleHide = Time.unscaledTime + seconds;
        }

        // ================================================================== small helpers

        private static void Tint(OfficeHumanModelBuilder.Rig rig, int materialIndex, Color color)
        {
            int found = 0;
            foreach (UnityEngine.Object o in rig.Assets)
            {
                if (!(o is Material m)) continue;
                if (found == materialIndex)
                {
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
                    m.color = color;
                    return;
                }
                found++;
            }
        }

        private Material UnlitMaterial(Color color)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            Material m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.color = color;
            owned.Add(m);
            return m;
        }

        private Material LitMaterial(Color color, float smooth = 0.3f)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            m.color = color;
            owned.Add(m);
            return m;
        }

        private static Canvas WorldCanvas(Transform parent, string name, Vector3 position, Vector2 sizeMeters, Vector2 pixels)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = pixels;
            rt.position = position;
            rt.rotation = Quaternion.identity; // read by a camera looking along +Z
            rt.localScale = new Vector3(sizeMeters.x / pixels.x, sizeMeters.y / pixels.y, 1f);
            return canvas;
        }

        private static Sprite circleSprite;

        private static Sprite Circle()
        {
            if (circleSprite != null) return circleSprite;
            const int n = 64;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(n / 2f - d)));
                }
            tex.Apply();
            circleSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return circleSprite;
        }

        // ================================================================== the meeting-room screen

        /// <summary>A world-space display laid over Room 505's wall screen (in front of the world map).</summary>
        private sealed class MeetingScreen
        {
            public Vector3 Center;
            private GameObject root;
            private Image bg;
            private GameObject report, vito, live, stamp, noise;
            private Text reportTitle, reportBody, reportFooter;
            private Text vitoClaim;
            private Text liveTag, liveHeadline, liveTicker;
            private RectTransform tickerRect;
            private readonly Image[] noiseBars = new Image[9];

            private static readonly Vector2 Px = new Vector2(1560f, 878f);

            public static MeetingScreen Build(FinalDayStage3D stage)
            {
                GameObject face = GameObject.Find("Across_ScreenFace");
                if (face == null) return null;
                Vector3 size = face.transform.lossyScale;
                var s = new MeetingScreen { Center = face.transform.position };
                Canvas c = WorldCanvas(stage.transform, "Day4_MeetingScreen", face.transform.position + new Vector3(0f, 0f, -0.016f),
                                       new Vector2(size.x, size.y), Px);
                s.root = c.gameObject;

                RectTransform b = WP4UI.MakePanel(c.transform, "Bg", new Color(0.06f, 0.08f, 0.12f, 1f), false);
                WP4UI.Fill(b);
                s.bg = b.GetComponent<Image>();

                // --- report draft / statement
                RectTransform rep = WP4UI.MakeEmpty(c.transform, "Report");
                WP4UI.Fill(rep);
                s.report = rep.gameObject;
                RectTransform band = WP4UI.MakePanel(rep, "Band", WP4UI.AccentBurgundy, false);
                WP4UI.TopBand(band, 110f);
                s.reportTitle = WP4UI.MakeText(band, "", 54, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                WP4UI.Fill(s.reportTitle.rectTransform, 40f);
                s.reportBody = WP4UI.MakeText(rep, "", 40, new Color(0.92f, 0.93f, 0.96f), TextAnchor.UpperLeft);
                RectTransform rb = s.reportBody.rectTransform;
                rb.anchorMin = Vector2.zero;
                rb.anchorMax = Vector2.one;
                rb.offsetMin = new Vector2(60f, 120f);
                rb.offsetMax = new Vector2(-60f, -150f);
                s.reportFooter = WP4UI.MakeText(rep, "", 34, new Color(1f, 0.82f, 0.45f), TextAnchor.MiddleLeft, FontStyle.Bold);
                RectTransform rf = s.reportFooter.rectTransform;
                rf.anchorMin = new Vector2(0f, 0f);
                rf.anchorMax = new Vector2(1f, 0f);
                rf.pivot = new Vector2(0.5f, 0f);
                rf.sizeDelta = new Vector2(-120f, 80f);
                rf.anchoredPosition = new Vector2(0f, 30f);

                // --- Vito
                RectTransform v = WP4UI.MakeEmpty(c.transform, "Vito");
                WP4UI.Fill(v);
                s.vito = v.gameObject;
                RectTransform glow = WP4UI.MakePanel(v, "Glow", new Color(0.45f, 0.27f, 0.75f, 1f), false);
                glow.anchorMin = glow.anchorMax = new Vector2(0.27f, 0.52f);
                glow.sizeDelta = new Vector2(600f, 600f);
                glow.GetComponent<Image>().sprite = Circle();
                GameObject face2 = new GameObject("VitoFace", typeof(RectTransform));
                face2.transform.SetParent(v, false);
                RawImage ri = face2.AddComponent<RawImage>();
                ri.texture = Resources.Load<Texture2D>("Portraits/Avatars/vito");
                ri.raycastTarget = false;
                RectTransform fr = face2.GetComponent<RectTransform>();
                fr.anchorMin = fr.anchorMax = new Vector2(0.27f, 0.54f);
                fr.sizeDelta = new Vector2(520f, 520f);
                // the tiny tie
                RectTransform knot = WP4UI.MakePanel(v, "TieKnot", new Color(0.78f, 0.10f, 0.14f, 1f), false);
                knot.anchorMin = knot.anchorMax = new Vector2(0.27f, 0.54f);
                knot.sizeDelta = new Vector2(34f, 30f);
                knot.anchoredPosition = new Vector2(0f, -205f);
                RectTransform blade = WP4UI.MakePanel(v, "TieBlade", new Color(0.78f, 0.10f, 0.14f, 1f), false);
                blade.anchorMin = blade.anchorMax = new Vector2(0.27f, 0.54f);
                blade.sizeDelta = new Vector2(38f, 38f);
                blade.anchoredPosition = new Vector2(0f, -240f);
                blade.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Text name = WP4UI.MakeText(v, "<b>VITO</b>  ·  VitaPulse assistant", 40, Color.white, TextAnchor.MiddleCenter);
                RectTransform nr = name.rectTransform;
                nr.anchorMin = nr.anchorMax = new Vector2(0.27f, 0f);
                nr.sizeDelta = new Vector2(760f, 70f);
                nr.anchoredPosition = new Vector2(0f, 60f);
                s.vitoClaim = WP4UI.MakeText(v, "", 76, new Color(1f, 0.92f, 0.55f), TextAnchor.MiddleLeft, FontStyle.Bold);
                RectTransform vc = s.vitoClaim.rectTransform;
                vc.anchorMin = new Vector2(0.52f, 0.12f);
                vc.anchorMax = new Vector2(0.97f, 0.92f);
                vc.offsetMin = vc.offsetMax = Vector2.zero;

                // --- Medora Live
                RectTransform l = WP4UI.MakeEmpty(c.transform, "Live");
                WP4UI.Fill(l);
                s.live = l.gameObject;
                RectTransform logo = WP4UI.MakePanel(l, "Logo", new Color(0.78f, 0.10f, 0.12f, 1f), false);
                logo.anchorMin = logo.anchorMax = new Vector2(0f, 1f);
                logo.pivot = new Vector2(0f, 1f);
                logo.sizeDelta = new Vector2(620f, 84f);
                logo.anchoredPosition = new Vector2(48f, -40f);
                Text lt = WP4UI.MakeText(logo, "<b>MEDORA LIVE</b>  ·  12:00  ·  LIVE", 40, Color.white, TextAnchor.MiddleCenter);
                WP4UI.Fill(lt.rectTransform);
                s.liveTag = WP4UI.MakeText(l, "", 34, new Color(1f, 0.82f, 0.36f), TextAnchor.UpperRight, FontStyle.Bold);
                RectTransform tg = s.liveTag.rectTransform;
                tg.anchorMin = new Vector2(0.45f, 1f);
                tg.anchorMax = new Vector2(1f, 1f);
                tg.pivot = new Vector2(1f, 1f);
                tg.sizeDelta = new Vector2(0f, 60f);
                tg.anchoredPosition = new Vector2(-48f, -52f);
                s.liveHeadline = WP4UI.MakeText(l, "", 64, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                RectTransform lh = s.liveHeadline.rectTransform;
                lh.anchorMin = new Vector2(0f, 0.22f);
                lh.anchorMax = new Vector2(1f, 0.82f);
                lh.offsetMin = new Vector2(60f, 0f);
                lh.offsetMax = new Vector2(-60f, 0f);
                RectTransform tband = WP4UI.MakePanel(l, "TickerBand", new Color(0.78f, 0.10f, 0.12f, 1f), false);
                WP4UI.BottomBand(tband, 96f, 30f);
                tband.gameObject.AddComponent<RectMask2D>();
                s.tickerRect = WP4UI.MakeEmpty(tband, "Ticker");
                s.tickerRect.anchorMin = s.tickerRect.anchorMax = new Vector2(0f, 0.5f);
                s.tickerRect.pivot = new Vector2(0f, 0.5f);
                s.tickerRect.sizeDelta = new Vector2(6000f, 96f);
                s.liveTicker = WP4UI.MakeText(s.tickerRect, "", 44, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                WP4UI.Fill(s.liveTicker.rectTransform);
                s.liveTicker.horizontalOverflow = HorizontalWrapMode.Overflow;

                // --- OBJECTION stamp and static noise
                s.stamp = WP4UI.MakePanel(c.transform, "Stamp", new Color(0.49f, 0.15f, 0.16f, 0.92f), false).gameObject;
                RectTransform sr = s.stamp.GetComponent<RectTransform>();
                sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
                sr.sizeDelta = new Vector2(1300f, 220f);
                sr.localRotation = Quaternion.Euler(0f, 0f, -6f);
                Text st = WP4UI.MakeText(sr, "OBJECTION!", 150, Color.white, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
                WP4UI.Fill(st.rectTransform);
                RectTransform nz = WP4UI.MakeEmpty(c.transform, "Noise");
                WP4UI.Fill(nz);
                s.noise = nz.gameObject;
                for (int i = 0; i < s.noiseBars.Length; i++)
                {
                    RectTransform bar = WP4UI.MakePanel(nz, "Bar" + i, Color.white, false);
                    bar.anchorMin = new Vector2(0f, 0.5f);
                    bar.anchorMax = new Vector2(1f, 0.5f);
                    s.noiseBars[i] = bar.GetComponent<Image>();
                }
                s.ShowOff();
                return s;
            }

            private void Only(GameObject show)
            {
                root.SetActive(true);
                report.SetActive(show == report);
                vito.SetActive(show == vito);
                live.SetActive(show == live);
                stamp.SetActive(false);
                noise.SetActive(false);
            }

            public void ShowOff() { root.SetActive(false); }

            public void ShowDark()
            {
                Only(null);
                bg.color = new Color(0.01f, 0.01f, 0.012f, 1f);
            }

            public void ShowReportDraft(string footer = null)
            {
                Only(report);
                bg.color = new Color(0.06f, 0.08f, 0.12f, 1f);
                reportTitle.text = "MDHA  ·  CASE ZERO REPORT  ·  DRAFT";
                reportBody.text =
                    "Eight statements, three piles.\n\n" +
                    "<color=#7EE2B8><b>VERIFIED FACT</b></color>  ·  what we can prove\n" +
                    "<color=#FF8A80><b>UNSUPPORTED CLAIM</b></color>  ·  what we can't\n" +
                    "<color=#FFD180><b>STILL OPEN</b></color>  ·  what's still open";
                reportFooter.text = footer ?? "Medora Live goes on air at 12:00.";
            }

            public void ShowStatement(string body)
            {
                Only(report);
                bg.color = new Color(0.06f, 0.08f, 0.12f, 1f);
                reportTitle.text = "MDHA STATEMENT ON VITAPULSE  ·  READY TO PUBLISH";
                reportBody.text = body;
                reportBody.fontSize = 30;
                reportFooter.text = "PUBLISH before Medora Live goes on air at 12:00.";
            }

            public void ShowVito(string claim)
            {
                Only(vito);
                bg.color = new Color(0.16f, 0.10f, 0.28f, 1f);
                vitoClaim.text = claim;
            }

            public void ShowLive(string tag, string headline, string ticker)
            {
                Only(live);
                bg.color = new Color(0.09f, 0.12f, 0.20f, 1f);
                liveTag.text = tag;
                liveHeadline.text = headline;
                liveTicker.text = ticker + ticker;
                tickerRect.anchoredPosition = Vector2.zero;
            }

            public IEnumerator Static(float seconds)
            {
                root.SetActive(true);
                bool[] was = { report.activeSelf, vito.activeSelf, live.activeSelf };
                report.SetActive(false);
                vito.SetActive(false);
                live.SetActive(false);
                noise.SetActive(true);
                float t = 0f;
                while (t < seconds)
                {
                    t += Time.deltaTime;
                    float g = UnityEngine.Random.Range(0.05f, 0.35f);
                    bg.color = new Color(g, g, g * 1.1f, 1f);
                    foreach (Image bar in noiseBars)
                    {
                        RectTransform r = bar.rectTransform;
                        r.sizeDelta = new Vector2(0f, UnityEngine.Random.Range(6f, 60f));
                        r.anchoredPosition = new Vector2(UnityEngine.Random.Range(-40f, 40f), UnityEngine.Random.Range(-430f, 430f));
                        float c = UnityEngine.Random.Range(0.4f, 1f);
                        bar.color = new Color(c, c, c, UnityEngine.Random.Range(0.25f, 0.9f));
                    }
                    yield return new WaitForSeconds(0.05f);
                }
                noise.SetActive(false);
                report.SetActive(was[0]);
                vito.SetActive(was[1]);
                live.SetActive(was[2]);
            }

            public IEnumerator Objection()
            {
                stamp.SetActive(true);
                RectTransform r = stamp.GetComponent<RectTransform>();
                float t = 0f;
                while (t < 0.35f)
                {
                    t += Time.deltaTime;
                    float s = Mathf.Lerp(1.5f, 1f, t / 0.35f);
                    r.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
                r.localScale = Vector3.one;
                yield return new WaitForSeconds(1.2f);
                stamp.SetActive(false);
            }

            public void Tick()
            {
                if (live == null || !live.activeInHierarchy) return;
                float w = Mathf.Max(1600f, liveTicker.preferredWidth);
                tickerRect.sizeDelta = new Vector2(w, tickerRect.sizeDelta.y);
                Vector2 p = tickerRect.anchoredPosition;
                p.x -= 220f * Time.deltaTime;
                if (p.x < -w * 0.5f) p.x += w * 0.5f;
                tickerRect.anchoredPosition = p;
            }
        }

        // ================================================================== the hallway TV

        /// <summary>A wall TV in the corridor, above the waiting sofa: news all week, the weather on Friday evening.</summary>
        private sealed class HallwayTv
        {
            private GameObject news, weather;
            private RectTransform tickerRect;
            private Text ticker;

            public static HallwayTv Build(FinalDayStage3D stage)
            {
                var tv = new HallwayTv();
                Transform root = new GameObject("Day4_HallwayTV").transform;
                root.SetParent(stage.transform, false);
                root.position = TvPosition;

                Transform frame = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                frame.name = "TV_Frame";
                UnityEngine.Object.Destroy(frame.GetComponent<Collider>());
                frame.SetParent(root, false);
                frame.localScale = new Vector3(1.30f, 0.78f, 0.05f);
                frame.GetComponent<MeshRenderer>().sharedMaterial = stage.LitMaterial(new Color(0.06f, 0.06f, 0.07f), 0.6f);
                Transform bracket = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                bracket.name = "TV_Bracket";
                UnityEngine.Object.Destroy(bracket.GetComponent<Collider>());
                bracket.SetParent(root, false);
                bracket.localPosition = new Vector3(0f, 0f, 0.035f);
                bracket.localScale = new Vector3(0.30f, 0.20f, 0.03f);
                bracket.GetComponent<MeshRenderer>().sharedMaterial = stage.LitMaterial(new Color(0.20f, 0.20f, 0.22f), 0.4f);

                Canvas c = WorldCanvas(root, "TV_Screen", TvPosition + new Vector3(0f, 0f, -0.028f), new Vector2(1.22f, 0.70f), new Vector2(1220f, 700f));
                RectTransform bg = WP4UI.MakePanel(c.transform, "Bg", new Color(0.07f, 0.09f, 0.15f, 1f), false);
                WP4UI.Fill(bg);

                // News (all week long): #VitaPulse
                RectTransform n = WP4UI.MakeEmpty(c.transform, "News");
                WP4UI.Fill(n);
                tv.news = n.gameObject;
                RectTransform logo = WP4UI.MakePanel(n, "Logo", new Color(0.78f, 0.10f, 0.12f, 1f), false);
                logo.anchorMin = logo.anchorMax = new Vector2(0f, 1f);
                logo.pivot = new Vector2(0f, 1f);
                logo.sizeDelta = new Vector2(420f, 70f);
                logo.anchoredPosition = new Vector2(30f, -28f);
                Text lt = WP4UI.MakeText(logo, "<b>MEDORA NEWS 24</b>", 36, Color.white, TextAnchor.MiddleCenter);
                WP4UI.Fill(lt.rectTransform);
                Text head = WP4UI.MakeText(n, "#VITAPULSE\n<size=40>MDHA statement due at noon on Medora Live</size>", 72, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                RectTransform hr = head.rectTransform;
                hr.anchorMin = new Vector2(0f, 0.25f);
                hr.anchorMax = new Vector2(1f, 0.82f);
                hr.offsetMin = new Vector2(40f, 0f);
                hr.offsetMax = new Vector2(-40f, 0f);
                RectTransform band = WP4UI.MakePanel(n, "Band", new Color(0.78f, 0.10f, 0.12f, 1f), false);
                WP4UI.BottomBand(band, 78f, 22f);
                band.gameObject.AddComponent<RectMask2D>();
                tv.tickerRect = WP4UI.MakeEmpty(band, "Ticker");
                tv.tickerRect.anchorMin = tv.tickerRect.anchorMax = new Vector2(0f, 0.5f);
                tv.tickerRect.pivot = new Vector2(0f, 0.5f);
                tv.tickerRect.sizeDelta = new Vector2(5000f, 78f);
                tv.ticker = WP4UI.MakeText(tv.tickerRect,
                    "IS YOUR SLEEP SCORE A DIAGNOSIS?   ·   VITAPULSE: 'LOVED BY MILLIONS'   ·   VIRAL VIDEO STILL TRENDING   ·   " +
                    "IS YOUR SLEEP SCORE A DIAGNOSIS?   ·   VITAPULSE: 'LOVED BY MILLIONS'   ·   VIRAL VIDEO STILL TRENDING   ·   ",
                    38, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                WP4UI.Fill(tv.ticker.rectTransform);
                tv.ticker.horizontalOverflow = HorizontalWrapMode.Overflow;

                // Weather (Friday evening, for the first time all week)
                RectTransform w = WP4UI.MakeEmpty(c.transform, "Weather");
                WP4UI.Fill(w);
                tv.weather = w.gameObject;
                RectTransform sky = WP4UI.MakePanel(w, "Sky", new Color(0.30f, 0.55f, 0.82f, 1f), false);
                WP4UI.Fill(sky);
                RectTransform sun = WP4UI.MakePanel(w, "Sun", new Color(1f, 0.85f, 0.30f, 1f), false);
                sun.GetComponent<Image>().sprite = Circle();
                sun.anchorMin = sun.anchorMax = new Vector2(0.80f, 0.60f);
                sun.sizeDelta = new Vector2(230f, 230f);
                RectTransform cloud = WP4UI.MakePanel(w, "Cloud", new Color(0.92f, 0.94f, 0.97f, 1f), false);
                cloud.GetComponent<Image>().sprite = Circle();
                cloud.anchorMin = cloud.anchorMax = new Vector2(0.70f, 0.48f);
                cloud.sizeDelta = new Vector2(200f, 130f);
                RectTransform wl = WP4UI.MakePanel(w, "Logo", new Color(0.10f, 0.20f, 0.40f, 1f), false);
                wl.anchorMin = wl.anchorMax = new Vector2(0f, 1f);
                wl.pivot = new Vector2(0f, 1f);
                wl.sizeDelta = new Vector2(460f, 70f);
                wl.anchoredPosition = new Vector2(30f, -28f);
                Text wlt = WP4UI.MakeText(wl, "<b>MEDORA WEATHER</b>", 36, Color.white, TextAnchor.MiddleCenter);
                WP4UI.Fill(wlt.rectTransform);
                Text forecast = WP4UI.MakeText(w, "Rain clearing tonight.\nSunny on Saturday.\n<size=44>SAT  17°  ·  SUN  16°</size>",
                                               66, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                RectTransform fr = forecast.rectTransform;
                fr.anchorMin = new Vector2(0f, 0.08f);
                fr.anchorMax = new Vector2(0.64f, 0.82f);
                fr.offsetMin = new Vector2(44f, 0f);
                fr.offsetMax = Vector2.zero;
                forecast.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.5f);

                tv.ShowNews();
                return tv;
            }

            public void ShowNews()
            {
                news.SetActive(true);
                weather.SetActive(false);
            }

            public void ShowWeather()
            {
                news.SetActive(false);
                weather.SetActive(true);
            }

            public void Tick()
            {
                if (news == null || !news.activeInHierarchy) return;
                float w = Mathf.Max(1400f, ticker.preferredWidth);
                tickerRect.sizeDelta = new Vector2(w, tickerRect.sizeDelta.y);
                Vector2 p = tickerRect.anchoredPosition;
                p.x -= 160f * Time.deltaTime;
                if (p.x < -w * 0.5f) p.x += w * 0.5f;
                tickerRect.anchoredPosition = p;
            }
        }
    }
}
