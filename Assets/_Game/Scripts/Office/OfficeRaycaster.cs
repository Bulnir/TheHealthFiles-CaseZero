using System;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HealthFiles
{
    /// <summary>
    /// WP2: Casts a ray from the Main Camera through the mouse cursor to hover-highlight
    /// and click InteractableObjects inside the 3D office. Automatically ignores clicks on UI panels.
    /// </summary>
    public class OfficeRaycaster : MonoBehaviour
    {
        public static OfficeRaycaster Instance { get; private set; }

        [SerializeField] private float maxInteractDistance = 25f;

        private Camera mainCam;
        private InteractableObject currentHovered;

        public event Action<string> OnHoverLabelChanged;
        /// <summary>Raised with the hovered object (or null) whenever hover changes.</summary>
        public static event Action<InteractableObject> OnHoverObjectChanged;

        private void Awake()
        {
            Instance = this;
            mainCam = GetComponent<Camera>();
            if (mainCam == null) mainCam = Camera.main;
        }

        private void Update()
        {
            if (mainCam == null) return;

            // Do not raycast through open UI panels, main menu, or during monitor/reboot transitions
            if (MainMenuOverlay.IsActive ||
                (Case01DesktopOS.Instance != null && (Case01DesktopOS.Instance.IsOpen || Case01DesktopOS.Instance.IsTransitioning)) ||
                (Case01HardwarePanel.Instance != null && Case01HardwarePanel.Instance.IsRebooting) ||
                (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                ClearHover();
                return;
            }

            Vector2 mousePos = GetMousePosition();
            Ray ray = mainCam.ScreenPointToRay(mousePos);

            InteractableObject hitObj = null;
            if (Physics.Raycast(ray, out RaycastHit hit, maxInteractDistance))
            {
                InteractableObject candidate = hit.collider.GetComponentInParent<InteractableObject>();
                if (candidate != null && candidate.interactionEnabled && IsAllowedAtCurrentViewpoint(candidate))
                {
                    hitObj = candidate;
                }
            }

            if (hitObj != currentHovered)
            {
                if (currentHovered != null)
                {
                    currentHovered.SetHighlighted(false);
                }

                currentHovered = hitObj;
                OnHoverObjectChanged?.Invoke(currentHovered);

                if (currentHovered != null)
                {
                    currentHovered.SetHighlighted(true);
                    OnHoverLabelChanged?.Invoke(InteractableLabels.Get(currentHovered));
                }
                else
                {
                    OnHoverLabelChanged?.Invoke(string.Empty);
                }
            }

            if (currentHovered != null && WasLeftMouseClicked())
            {
                currentHovered.Interact();
            }
        }

        private static bool IsAllowedAtCurrentViewpoint(InteractableObject obj)
        {
            if (string.IsNullOrEmpty(obj.requiredViewpointId)) return true;
            if (CameraViewpointController.Instance == null) return true;
            string vp = CameraViewpointController.Instance.CurrentViewpointId;
            if (obj.interactableId == "desk_computer" && (vp == "Desk" || vp == "PCBack"))
                return true;
            return vp == obj.requiredViewpointId;
        }

        private void ClearHover()
        {
            if (currentHovered != null)
            {
                currentHovered.SetHighlighted(false);
                currentHovered = null;
                OnHoverObjectChanged?.Invoke(null);
                OnHoverLabelChanged?.Invoke(string.Empty);
            }
        }

        private static Vector2 GetMousePosition()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
            return Input.mousePosition;
#endif
        }

        private static bool WasLeftMouseClicked()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }
    }
}
