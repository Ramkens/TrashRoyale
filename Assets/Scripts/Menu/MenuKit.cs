using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TrashRoyale.Audio;
using TrashRoyale.UI;

namespace TrashRoyale.Menu
{
    /// <summary>Shared look and small building blocks of the menu.</summary>
    public static class MenuKit
    {
        public static readonly Color Surface = new Color(0.08f, 0.10f, 0.19f, 0.95f);
        public static readonly Color Raised = new Color(0.18f, 0.23f, 0.40f, 1f);
        public static readonly Color Gold = new Color(1f, 0.78f, 0.22f);
        public static readonly Color GoldEdge = new Color(0.64f, 0.40f, 0.04f);
        public static readonly Color Blue = new Color(0.24f, 0.55f, 0.95f);
        public static readonly Color BlueEdge = new Color(0.11f, 0.28f, 0.58f);
        public static readonly Color Green = new Color(0.36f, 0.78f, 0.30f);
        public static readonly Color GreenEdge = new Color(0.17f, 0.45f, 0.13f);
        public static readonly Color Red = new Color(0.90f, 0.30f, 0.28f);
        public static readonly Color RedEdge = new Color(0.55f, 0.12f, 0.12f);

        public static RectTransform Node(Transform parent, string name, float xMin, float yMin, float xMax, float yMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            UIFactory.Place(rt, xMin, yMin, xMax, yMax);
            return rt;
        }

        /// <summary>Places a rect by pixel offset from the top of its parent (for scroll lists).</summary>
        public static void FromTop(RectTransform rt, float xMin, float xMax, float top, float height)
        {
            rt.anchorMin = new Vector2(xMin, 1f);
            rt.anchorMax = new Vector2(xMax, 1f);
            rt.offsetMin = new Vector2(0f, -(top + height));
            rt.offsetMax = new Vector2(0f, -top);
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align,
            float xMin, float yMin, float xMax, float yMax)
        {
            var t = UIFactory.MakeText(parent, "Label", text, size, align);
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 12;
            t.resizeTextMaxSize = size;
            UIFactory.Place(t, xMin, yMin, xMax, yMax);
            return t;
        }

        public static Button Clickable(Image target, Action onClick, string sfx = "click")
        {
            target.raycastTarget = true;
            var btn = target.gameObject.AddComponent<Button>();
            btn.targetGraphic = target;
            btn.onClick.AddListener(() =>
            {
                AudioManager.PlaySfx(sfx);
                onClick();
            });
            return btn;
        }

        /// <summary>Chunky button with a darker edge below. Returns the face to put content on.</summary>
        public static Image Button(Transform parent, string text, Color face, Color edge,
            float xMin, float yMin, float xMax, float yMax, Action onClick, string sfx = "click")
        {
            var shadow = UIFactory.MakeBox(parent, "Button", edge, xMin, yMin, xMax, yMax);
            var top = UIFactory.MakeBox(shadow.transform, "Face", face, 0f, 0f, 1f, 1f);
            top.rectTransform.offsetMin = new Vector2(0f, 12f);
            top.raycastTarget = false;
            Clickable(shadow, onClick, sfx);
            shadow.gameObject.AddComponent<PressScale>();
            if (!string.IsNullOrEmpty(text)) Label(top.transform, text, 42, Color.white, TextAnchor.MiddleCenter, 0.05f, 0.08f, 0.95f, 0.92f);
            return top;
        }

        /// <summary>Vertical scroll list; horizontal swipes are passed on to the tab pager.</summary>
        public static RectTransform ScrollList(Transform parent, float yMin, float yMax, out PageScroll scroll)
        {
            var view = UIFactory.MakePanel(parent, "Scroll", new Color(0, 0, 0, 0.001f));
            UIFactory.Place(view, 0f, yMin, 1f, yMax);
            view.gameObject.AddComponent<RectMask2D>();
            scroll = view.gameObject.AddComponent<PageScroll>();
            var content = Node(view.transform, "Content", 0f, 1f, 1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            scroll.content = content;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40f;
            return content;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        /// <summary>Dimmed full-screen layer with a popping window in the middle.</summary>
        public static Image Window(Transform canvas, string title, float yMin, float yMax, out GameObject root)
        {
            var dim = UIFactory.MakePanel(canvas, "Modal", new Color(0, 0, 0, 0.75f));
            UIFactory.Place(dim, 0f, 0f, 1f, 1f);
            var rootGo = dim.gameObject;
            root = rootGo;
            var panel = UIFactory.MakePanel(dim.transform, "Panel", Surface);
            UIFactory.Place(panel, 0.07f, yMin, 0.93f, yMax);
            Label(panel.transform, title, 52, Gold, TextAnchor.MiddleCenter, 0.05f, 0.85f, 0.95f, 0.98f);
            AudioManager.PlaySfx("ui_popup");
            return panel;
        }
    }

    /// <summary>Horizontal swipe between full-screen pages.</summary>
    public class SwipePager : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RectTransform Strip;
        public int Count;
        public int Index { get; private set; }
        public Action<int> OnChanged;
        float _drag;
        bool _dragging;
        float _shown;

        float Width => ((RectTransform)transform).rect.width;

        public void Go(int index, bool instant = false)
        {
            index = Mathf.Clamp(index, 0, Count - 1);
            bool changed = index != Index;
            Index = index;
            if (instant) _shown = index;
            if (changed && !instant) AudioManager.PlaySfx("ui_tab");
            if (changed || instant) OnChanged?.Invoke(index);
        }

        public void OnBeginDrag(PointerEventData e) { _dragging = true; _drag = 0f; }

        public void OnDrag(PointerEventData e)
        {
            var canvas = GetComponentInParent<Canvas>();
            _drag += e.delta.x / (canvas != null ? canvas.scaleFactor : 1f);
        }

        public void OnEndDrag(PointerEventData e)
        {
            _dragging = false;
            float part = _drag / Mathf.Max(1f, Width);
            _shown = Index - part;
            if (part < -0.18f) Go(Index + 1);
            else if (part > 0.18f) Go(Index - 1);
            _drag = 0f;
        }

        void Update()
        {
            if (Strip == null) return;
            float w = Mathf.Max(1f, Width);
            float offset;
            if (_dragging)
            {
                offset = Mathf.Clamp(Index - _drag / w, -0.15f, Count - 0.85f);
            }
            else
            {
                _shown = Mathf.Lerp(_shown, Index, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                offset = _shown;
            }
            Strip.anchoredPosition = new Vector2(-offset * w, 0f);
        }
    }

    public class PageScroll : ScrollRect
    {
        bool _toPager;

        public override void OnBeginDrag(PointerEventData e)
        {
            _toPager = Mathf.Abs(e.delta.x) > Mathf.Abs(e.delta.y);
            if (_toPager) Pager()?.OnBeginDrag(e);
            else base.OnBeginDrag(e);
        }

        public override void OnDrag(PointerEventData e)
        {
            if (_toPager) Pager()?.OnDrag(e);
            else base.OnDrag(e);
        }

        public override void OnEndDrag(PointerEventData e)
        {
            if (_toPager) Pager()?.OnEndDrag(e);
            else base.OnEndDrag(e);
        }

        SwipePager Pager() => GetComponentInParent<SwipePager>();
    }

    /// <summary>Gentle "breathing" for the main call to action.</summary>
    public class Pulse : MonoBehaviour
    {
        public float Amount = 0.035f;
        public float Speed = 3.2f;
        void Update()
        {
            float s = 1f + Mathf.Sin(Time.unscaledTime * Speed) * Amount;
            transform.localScale = new Vector3(s, s, 1f);
        }
    }

    public class Wiggle : MonoBehaviour
    {
        void Update() => transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 14f) * 2.5f);
    }

    public class Spin : MonoBehaviour
    {
        void Update() => transform.Rotate(0f, 0f, -260f * Time.unscaledDeltaTime);
    }

    /// <summary>Slowly rising bubbles behind the menu.</summary>
    public class Floater : MonoBehaviour
    {
        public float Speed = 0.03f;
        void Update()
        {
            var rt = (RectTransform)transform;
            var a = rt.anchorMin;
            a.y += Speed * Time.unscaledDeltaTime;
            if (a.y > 1.05f) a.y = -0.05f;
            rt.anchorMin = rt.anchorMax = a;
        }
    }
}
