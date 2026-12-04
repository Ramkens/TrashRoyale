using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TrashRoyale.UI
{
    /// <summary>
    /// Invisible sheet over the arena. Active only while a card is selected:
    /// touching shows the silhouette, sliding moves it, lifting places it.
    /// </summary>
    public class ArenaTouch : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action<Vector2> Aim;
        public Action<Vector2> Release;

        public void OnPointerDown(PointerEventData e) => Aim?.Invoke(e.position);
        public void OnDrag(PointerEventData e) => Aim?.Invoke(e.position);
        public void OnPointerUp(PointerEventData e) => Release?.Invoke(e.position);
    }
}
