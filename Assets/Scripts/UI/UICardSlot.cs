using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TrashRoyale.Core;

namespace TrashRoyale.UI
{
    /// <summary>
    /// One card of the hand. Tap to select (it lifts and glows), tap again to
    /// put it back, or drag it straight onto the arena. While there is not
    /// enough elixir the card is grey and "fills up" from the bottom.
    /// </summary>
    public class UICardSlot : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public int slotIndex;
        public Action<int> Pressed;
        public Action<int> Tapped;
        public Action<int, Vector2> Dragged;
        public Action<int, Vector2> Dropped;

        RectTransform _lift;
        Image _glow, _art, _shade;
        CardData _card;
        bool _selected, _dragging;
        float _raise, _deal = 1f;

        public CardData Card => _card;
        public Sprite Art => _art != null ? _art.sprite : null;

        public static UICardSlot Build(Transform parent, int idx, float xMin, float yMin, float xMax, float yMax)
        {
            var root = new GameObject($"CardSlot_{idx}").AddComponent<Image>();
            root.transform.SetParent(parent, false);
            root.color = new Color(0, 0, 0, 0); // invisible, but catches the finger
            UIFactory.Place(root, xMin, yMin, xMax, yMax);

            var slot = root.gameObject.AddComponent<UICardSlot>();
            slot.slotIndex = idx;

            var lift = new GameObject("Lift").AddComponent<RectTransform>();
            lift.SetParent(root.transform, false);
            lift.anchorMin = Vector2.zero; lift.anchorMax = Vector2.one;
            lift.offsetMin = lift.offsetMax = Vector2.zero;
            slot._lift = lift;

            slot._glow = Child(lift, "Glow", new Color(1f, 0.86f, 0.2f, 0f));
            slot._glow.sprite = UIFactory.Rounded;
            slot._glow.type = Image.Type.Sliced;
            slot._glow.rectTransform.offsetMin = new Vector2(-7, -7);
            slot._glow.rectTransform.offsetMax = new Vector2(7, 7);

            slot._art = Child(lift, "Art", Color.white);
            slot._art.preserveAspect = false;

            slot._shade = Child(lift, "Shade", new Color(0.02f, 0.03f, 0.1f, 0.6f));
            return slot;
        }

        static Image Child(Transform parent, string name, Color color)
        {
            var img = new GameObject(name).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.color = color;
            img.raycastTarget = false;
            UIFactory.Place(img, 0f, 0f, 1f, 1f);
            return img;
        }

        public void SetCard(CardData card, float elixir, bool selected)
        {
            if (card != _card)
            {
                _card = card;
                _deal = 0f; // the new card flies in
                var sprite = card != null ? CardArtCache.Get(card.id) : null;
                _art.sprite = sprite;
            }
            _selected = selected;
            if (_card == null)
            {
                _art.enabled = false;
                _shade.enabled = false;
                return;
            }
            _art.enabled = true;
            float ratio = _card.elixirCost > 0 ? Mathf.Clamp01(elixir / _card.elixirCost) : 1f;
            bool ready = ratio >= 0.999f;
            _art.color = ready ? Color.white : new Color(0.55f, 0.55f, 0.62f);
            _shade.enabled = !ready;
            _shade.rectTransform.anchorMin = new Vector2(0f, ratio);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _raise = Mathf.MoveTowards(_raise, _selected && !_dragging ? 1f : 0f, dt * 9f);
            _deal = Mathf.MoveTowards(_deal, 1f, dt * 5f);
            float s = (1f + 0.06f * _raise) * (0.55f + 0.45f * _deal);
            _lift.localScale = new Vector3(s, s, 1f);
            _lift.anchoredPosition = new Vector2(0f, 26f * _raise - 40f * (1f - _deal));
            var c = _glow.color;
            c.a = _raise * (0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 8f));
            _glow.color = c;
        }

        public void OnPointerDown(PointerEventData e)
        {
            _dragging = false;
            if (_card != null) Pressed?.Invoke(slotIndex);
        }

        public void OnPointerUp(PointerEventData e)
        {
            // Unity sends PointerUp before EndDrag, so a drag is not a tap.
            if (!_dragging && _card != null) Tapped?.Invoke(slotIndex);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (_card == null) return;
            _dragging = true;
            _art.canvasRenderer.SetAlpha(0.3f);
        }

        public void OnDrag(PointerEventData e)
        {
            if (_dragging) Dragged?.Invoke(slotIndex, e.position);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_dragging) return;
            _dragging = false;
            _art.canvasRenderer.SetAlpha(1f);
            Dropped?.Invoke(slotIndex, e.position);
        }
    }
}
