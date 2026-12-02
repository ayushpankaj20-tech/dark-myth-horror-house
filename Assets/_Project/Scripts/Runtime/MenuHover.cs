using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HH
{
    /// <summary>Menu button highlight on mouse hover.</summary>
    public class MenuHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Image image; public Color normal, hover;
        public System.Action onEnter;
        public void OnPointerEnter(PointerEventData e) { if (image) image.color = hover; onEnter?.Invoke(); }
        public void OnPointerExit(PointerEventData e) { if (image) image.color = normal; }
        void OnDisable() { if (image) image.color = normal; }
    }
}
