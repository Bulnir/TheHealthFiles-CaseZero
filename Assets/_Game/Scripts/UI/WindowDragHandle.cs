using UnityEngine;
using UnityEngine.EventSystems;

namespace HealthFiles
{
    /// <summary>
    /// Put on a title bar: dragging it moves the target window inside its parent rect (never off-screen)
    /// and brings the window to the front.
    /// </summary>
    public class WindowDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IPointerDownHandler
    {
        private RectTransform target;
        private RectTransform bounds;
        private Vector2 grabOffset;

        public static WindowDragHandle Attach(RectTransform titleBar, RectTransform window)
        {
            if (titleBar == null || window == null) return null;
            WindowDragHandle h = titleBar.GetComponent<WindowDragHandle>();
            if (h == null) h = titleBar.gameObject.AddComponent<WindowDragHandle>();
            h.target = window;
            h.bounds = window.parent as RectTransform;
            var img = titleBar.GetComponent<UnityEngine.UI.Graphic>();
            if (img != null) img.raycastTarget = true;
            return h;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (target != null) target.SetAsLastSibling();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (target == null || bounds == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(bounds, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                grabOffset = target.anchoredPosition - local;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (target == null || bounds == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(bounds, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;
            target.anchoredPosition = local + grabOffset;
            ClampInside();
        }

        private void ClampInside()
        {
            Vector3[] p = new Vector3[4];
            Vector3[] b = new Vector3[4];
            target.GetWorldCorners(p);
            bounds.GetWorldCorners(b);
            Vector3 shift = Vector3.zero;
            if (p[0].x < b[0].x) shift.x = b[0].x - p[0].x;
            else if (p[2].x > b[2].x) shift.x = b[2].x - p[2].x;
            if (p[0].y < b[0].y) shift.y = b[0].y - p[0].y;
            else if (p[2].y > b[2].y) shift.y = b[2].y - p[2].y;
            if (shift != Vector3.zero) target.position += shift;
        }
    }
}
