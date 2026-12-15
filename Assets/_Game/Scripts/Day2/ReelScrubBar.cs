using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HealthFiles.Day2
{
    /// <summary>
    /// Click or drag on the reel's progress bar to jump to that point of the video (HealthGram reel, Day 2).
    /// Sends 0..1 (start..end of the video) while the pointer is down.
    /// </summary>
    public class ReelScrubBar : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>Called with the position on the bar (0 = start, 1 = end).</summary>
        public Action<float> OnScrub;

        /// <summary>Called when the pointer is released.</summary>
        public Action OnScrubEnd;

        private RectTransform rect;

        private void Awake()
        {
            rect = transform as RectTransform;
        }

        public void OnPointerDown(PointerEventData eventData) => Send(eventData);

        public void OnDrag(PointerEventData eventData) => Send(eventData);

        public void OnPointerUp(PointerEventData eventData) => OnScrubEnd?.Invoke();

        private void Send(PointerEventData eventData)
        {
            if (rect == null) rect = transform as RectTransform;
            if (rect == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out Vector2 local))
                return;
            float t = Mathf.InverseLerp(rect.rect.xMin, rect.rect.xMax, local.x);
            OnScrub?.Invoke(Mathf.Clamp01(t));
        }
    }
}
