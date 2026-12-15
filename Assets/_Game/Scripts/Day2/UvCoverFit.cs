using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day2
{
    /// <summary>
    /// "object-fit: cover" for a RawImage. The picture keeps its proportions and is cropped to fill the
    /// rectangle (no stretching). focusY moves the crop up or down (0 = bottom, 0.5 = centre, 1 = top).
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class UvCoverFit : MonoBehaviour
    {
        public float focusY = 0.55f;
        private RawImage img;
        private Vector2 lastSize;

        private void Awake() { img = GetComponent<RawImage>(); }
        private void OnEnable() { lastSize = Vector2.zero; Apply(); }
        private void OnRectTransformDimensionsChange() { Apply(); }

        private void LateUpdate()
        {
            Vector2 size = ((RectTransform)transform).rect.size;
            if (size != lastSize) Apply();
        }

        public void Apply()
        {
            if (img == null) img = GetComponent<RawImage>();
            if (img == null || img.texture == null) return;
            Vector2 size = ((RectTransform)transform).rect.size;
            if (size.x < 1f || size.y < 1f) return;
            lastSize = size;
            float texAspect = img.texture.width / (float)Mathf.Max(1, img.texture.height);
            float rectAspect = size.x / size.y;
            Rect uv = new Rect(0f, 0f, 1f, 1f);
            if (rectAspect > texAspect)
            {
                // Rectangle is wider than the picture: crop top and bottom.
                float h = texAspect / rectAspect;
                uv.height = h;
                uv.y = Mathf.Clamp01(focusY - h * 0.5f);
                if (uv.y + h > 1f) uv.y = 1f - h;
            }
            else
            {
                // Rectangle is taller: crop the sides.
                float w = rectAspect / texAspect;
                uv.width = w;
                uv.x = (1f - w) * 0.5f;
            }
            img.uvRect = uv;
        }
    }
}
