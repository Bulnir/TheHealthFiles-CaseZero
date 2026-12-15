using System;
using System.Collections.Generic;
using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// Attach to any clickable 3D object in the Investigation Office (Phone, Computer, Cabinet,
    /// Sliding Drawers, Mail Log, Bookshelf, Printer, Evidence Board, etc.).
    /// Highlights on mouse hover and notifies the case system's MissionManager using its unique interactableId.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class InteractableObject : MonoBehaviour
    {
        [Header("Interaction Contract")]
        [Tooltip("Frozen ID consumed by Case 01 MissionManager (e.g. desk_phone, bookshelf_manual, cabinet_alex_letter).")]
        public string interactableId = "object_id";

        [Tooltip("Label displayed on screen when hovering over this object.")]
        public string displayLabel = "Inspect Object";

        [Tooltip("Optional: Automatically move camera to this viewpoint ID when clicked.")]
        public string focusViewpointId = "";

        [Tooltip("Optional: Only allow hovering/clicking when the camera is at this viewpoint ID (e.g. 'Desk', 'Bookshelf', 'Cabinet'). Leave empty for any.")]
        public string requiredViewpointId = "";

        [Tooltip("When false, hovering and clicking are disabled (e.g. one-time scenery break).")]
        public bool interactionEnabled = true;

        [Header("Visual Hover Feedback")]
        [SerializeField] private Color hoverTint = new Color(1f, 0.85f, 0.35f, 1f);

        private readonly List<Material> cachedMaterials = new List<Material>();
        private readonly List<Color> originalColors = new List<Color>();
        private bool isHighlighted;

        public static event Action<InteractableObject> OnAnyObjectClicked;

        private void Awake()
        {
            RefreshCachedRenderers();
        }

        public void RefreshCachedRenderers()
        {
            if (isHighlighted) SetHighlighted(false);

            cachedMaterials.Clear();
            originalColors.Clear();

            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                if (r is ParticleSystemRenderer) continue;
                if (r.gameObject.name == "DeskLampBulbGlow") continue;
                if (r.GetComponentInParent<Canvas>() != null) continue;

                Material[] mats = r.materials;
                if (mats == null) continue;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null) continue;
                    cachedMaterials.Add(mat);
                    originalColors.Add(GetMaterialColor(mat));
                }
            }
        }

        /// <summary>Replaces the highlighted renderers (used by Day 0 tour proxies that cover a whole piece of furniture).</summary>
        public void SetHighlightTargets(Renderer[] renderers)
        {
            if (isHighlighted) SetHighlighted(false);
            cachedMaterials.Clear();
            originalColors.Clear();
            if (renderers == null) return;
            foreach (Renderer r in renderers)
            {
                if (r == null || r is ParticleSystemRenderer || r.GetComponentInParent<Canvas>() != null) continue;
                foreach (Material mat in r.materials)
                {
                    if (mat == null) continue;
                    cachedMaterials.Add(mat);
                    originalColors.Add(GetMaterialColor(mat));
                }
            }
        }

        public void SetInteractionEnabled(bool enabled)
        {
            interactionEnabled = enabled;
            if (!enabled)
            {
                SetHighlighted(false);
            }
        }

        public void SetHighlighted(bool highlighted)
        {
            if (highlighted && !interactionEnabled) highlighted = false;
            if (isHighlighted == highlighted)
                return;

            isHighlighted = highlighted;
            for (int i = 0; i < cachedMaterials.Count; i++)
            {
                Material mat = cachedMaterials[i];
                if (mat == null) continue;

                Color targetColor = highlighted
                    ? Color.Lerp(originalColors[i], hoverTint, 0.45f)
                    : originalColors[i];

                SetMaterialColor(mat, targetColor);
            }
        }

        public void Interact()
        {
            if (!interactionEnabled) return;

            bool focusSuppressed = Day0TutorialController.Instance != null &&
                                   Day0TutorialController.Instance.ShouldSuppressFocus(interactableId);
            if (!focusSuppressed && !string.IsNullOrEmpty(focusViewpointId) && CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.MoveToViewpoint(focusViewpointId);
            }

            // If this interactable is a physical 3D sliding drawer, slide it open/closed!
            SlidingDrawer drawer = GetComponent<SlidingDrawer>();
            if (drawer != null)
            {
                drawer.ToggleDrawer();
            }
            else
            {
                SoundManager.Instance?.Play("ui_click", 0.55f);
            }

            Debug.Log($"[HealthFiles] Clicked interactable: {interactableId} ({displayLabel})");
            OnAnyObjectClicked?.Invoke(this);

            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.HandleInteractableClicked(interactableId);
            }
        }

        private static Color GetMaterialColor(Material mat)
        {
            if (mat.HasProperty("_BaseColor")) return mat.GetColor("_BaseColor");
            if (mat.HasProperty("_Color")) return mat.color;
            return Color.white;
        }

        private static void SetMaterialColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.color = color;
        }
    }
}
