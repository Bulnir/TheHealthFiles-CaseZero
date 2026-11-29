using System;
using System.Collections.Generic;
using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// WP2: Smoothly slides a 3D archive cabinet drawer open/closed when clicked.
    /// - Keeps all inner item colliders disabled while closed so they NEVER block clicking the drawer.
    /// - Closes any other open drawer and auto-closes whenever the player leaves the Cabinet viewpoint.
    /// - Updates its hover label and exposes static helpers so HUD / Esc can cleanly close an open drawer.
    /// </summary>
    public class SlidingDrawer : MonoBehaviour
    {
        private static readonly List<SlidingDrawer> AllDrawers = new List<SlidingDrawer>();

        public static bool IsAnyDrawerOpen
        {
            get
            {
                foreach (SlidingDrawer d in AllDrawers)
                {
                    if (d != null && d.isOpen) return true;
                }
                return false;
            }
        }

        public static event Action<SlidingDrawer> OnAnyDrawerStateChanged;

        [Tooltip("Drawer label shown in status feedback (e.g. 'Drawer B-01 (Old Receipts)').")]
        public string drawerTitle = "Archive Drawer";

        [Tooltip("Local position offset when slid open.")]
        public Vector3 openLocalOffset = new Vector3(0.46f, 0f, 0f);

        [Tooltip("Optional message shown when opening an empty/decoy drawer.")]
        public string emptyMessage = "Only old archived tax receipts here. Check the Mail Delivery Log on your desk!";

        [Tooltip("If true, this drawer holds Alex's hidden letter.")]
        public bool containsAlexLetter = false;

        [SerializeField] private float slideSpeed = 7f;

        [Header("Open-Drawer Camera (Uses VP_Drawer1/2/3 if present, otherwise offset!)")]
        public string openDrawerViewpointId = "";
        public Vector3 camOffsetWhenOpen = new Vector3(0.48f, 0.92f, 0f);
        public Vector3 lookOffsetWhenOpen = new Vector3(0.06f, -0.10f, 0f);

        private Vector3 closedLocalPos;
        private bool isOpen;
        private readonly List<Collider> innerItemColliders = new List<Collider>();
        private BoxCollider drawerFrontCollider;
        private Vector3 closedColliderSize;
        private Vector3 closedColliderCenter;
        private InteractableObject drawerInteractable;

        public bool IsOpen => isOpen;

        private void OnEnable()
        {
            if (!AllDrawers.Contains(this)) AllDrawers.Add(this);
        }

        private void OnDisable()
        {
            AllDrawers.Remove(this);
        }

        private void Awake()
        {
            closedLocalPos = transform.localPosition;
            drawerFrontCollider = GetComponent<BoxCollider>();
            if (drawerFrontCollider != null)
            {
                closedColliderSize = drawerFrontCollider.size;
                closedColliderCenter = drawerFrontCollider.center;
            }
            drawerInteractable = GetComponent<InteractableObject>();
            RefreshInnerColliders();
        }

        private void Start()
        {
            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.OnViewpointChanged += HandleViewpointChanged;
            }
        }

        private void OnDestroy()
        {
            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.OnViewpointChanged -= HandleViewpointChanged;
            }
        }

        private void HandleViewpointChanged(CameraViewpoint vp)
        {
            if (isOpen && vp != null && vp.viewpointId != "Cabinet")
            {
                ForceClose();
            }
        }

        public void RefreshInnerColliders()
        {
            innerItemColliders.Clear();
            InteractableObject[] children = GetComponentsInChildren<InteractableObject>(true);
            foreach (InteractableObject child in children)
            {
                if (child.gameObject == gameObject) continue;
                Collider col = child.GetComponent<Collider>();
                if (col != null)
                {
                    innerItemColliders.Add(col);
                    col.enabled = isOpen && child.gameObject.activeSelf;
                }
            }
        }

        private void Update()
        {
            Vector3 target = isOpen ? closedLocalPos + openLocalOffset : closedLocalPos;
            transform.localPosition = Vector3.Lerp(transform.localPosition, target, Time.deltaTime * slideSpeed);
        }

        public static void CloseAllOpenDrawers(bool clearCameraOverride = true)
        {
            bool anyClosed = false;
            foreach (SlidingDrawer d in AllDrawers)
            {
                if (d != null && d.isOpen)
                {
                    d.ForceClose();
                    anyClosed = true;
                }
            }
            if (anyClosed && clearCameraOverride && CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.ClearTemporaryOverridePose();
            }
        }

        public void ForceClose()
        {
            if (!isOpen) return;
            isOpen = false;
            SyncDrawerStateVisuals();
            OnAnyDrawerStateChanged?.Invoke(this);
        }

        public void ToggleDrawer()
        {
            bool willOpen = !isOpen;

            if (willOpen)
            {
                foreach (SlidingDrawer other in AllDrawers)
                {
                    if (other != null && other != this && other.isOpen)
                    {
                        other.ForceClose();
                    }
                }
            }

            isOpen = willOpen;
            SyncDrawerStateVisuals();
            SoundManager.Instance?.Play("drawer_slide", 0.34f);

            if (CameraViewpointController.Instance != null)
            {
                if (isOpen)
                {
                    CameraViewpoint customVp = null;
                    if (!string.IsNullOrEmpty(openDrawerViewpointId))
                    {
                        foreach (var vp in CameraViewpointController.Instance.Viewpoints)
                        {
                            if (vp != null && vp.viewpointId == openDrawerViewpointId)
                            {
                                customVp = vp;
                                break;
                            }
                        }
                    }

                    if (customVp != null)
                    {
                        CameraViewpointController.Instance.SetTemporaryOverridePose(customVp.transform.position, customVp.transform.rotation);
                    }
                    else
                    {
                        Vector3 openWorldCenter = transform.parent != null
                            ? transform.parent.TransformPoint(closedLocalPos + openLocalOffset)
                            : transform.position + openLocalOffset;

                        Vector3 camPos = openWorldCenter + camOffsetWhenOpen;
                        Vector3 lookAt = openWorldCenter + lookOffsetWhenOpen;
                        CameraViewpointController.Instance.SetTemporaryOverridePose(camPos, Quaternion.LookRotation(lookAt - camPos));
                    }
                }
                else
                {
                    CameraViewpointController.Instance.ClearTemporaryOverridePose();
                }
            }

            if (isOpen && MissionManager.Instance != null)
            {
                if (containsAlexLetter)
                {
                    if (!EvidenceManager.Instance.HasEvidence("letter_alex"))
                    {
                        MissionManager.Instance.NotifyStatus($"{drawerTitle} opened! You spot a yellow envelope from A. Moretti inside — click the envelope!");
                    }
                    else
                    {
                        MissionManager.Instance.NotifyStatus($"{drawerTitle} opened (Alex's envelope already collected). Click the front handle or [Esc] to close.");
                    }
                }
                else
                {
                    MissionManager.Instance.NotifyStatus($"{drawerTitle}: {emptyMessage}");
                }
            }

            OnAnyDrawerStateChanged?.Invoke(this);
        }

        private void SyncDrawerStateVisuals()
        {
            foreach (Collider col in innerItemColliders)
            {
                if (col != null)
                {
                    col.enabled = isOpen && col.gameObject.activeSelf;
                }
            }

            if (drawerFrontCollider != null)
            {
                // Make the exposed front lip/handle easy to click from top-down camera while open
                drawerFrontCollider.size = isOpen
                    ? new Vector3(Mathf.Max(0.11f, closedColliderSize.x), Mathf.Max(0.41f, closedColliderSize.y), closedColliderSize.z)
                    : closedColliderSize;
                drawerFrontCollider.center = isOpen
                    ? closedColliderCenter + new Vector3(0.015f, 0.02f, 0f)
                    : closedColliderCenter;
            }

            if (drawerInteractable != null)
            {
                drawerInteractable.displayLabel = isOpen
                    ? $"Close {drawerTitle}"
                    : $"Slide Open {drawerTitle}";
            }

            // While ANY drawer is open, disable OTHER closed drawers' front colliders so rays
            // inside an open top drawer NEVER pass through and accidentally click lower drawers!
            bool anyOpen = IsAnyDrawerOpen;
            foreach (SlidingDrawer d in AllDrawers)
            {
                if (d != null && d.drawerFrontCollider != null)
                {
                    d.drawerFrontCollider.enabled = !anyOpen || d.isOpen;
                }
            }
        }
    }
}
