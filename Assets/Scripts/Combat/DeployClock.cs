using UnityEngine;
using UnityEngine.UI;
using TrashRoyale.UI;

namespace TrashRoyale.Combat
{
    /// <summary>The little clock over a freshly placed card, as in Clash Royale.</summary>
    public class DeployClock : MonoBehaviour
    {
        static Canvas _canvas;

        Damageable _owner;
        float _duration, _age, _height;
        RectTransform _rt, _hand;
        Image _fill;
        CanvasGroup _group;

        public static void Create(Damageable owner, float duration, float height)
        {
            if (owner == null || duration <= 0.05f) return;
            if (_canvas == null)
            {
                var cg = new GameObject("DeployClocks");
                _canvas = cg.AddComponent<Canvas>();
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = 9;
                var scaler = cg.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 1920);
                scaler.matchWidthOrHeight = 1f;
            }

            var go = new GameObject("Clock");
            go.transform.SetParent(_canvas.transform, false);
            var clock = go.AddComponent<DeployClock>();
            clock._owner = owner;
            clock._duration = duration;
            clock._height = height;
            clock._rt = go.AddComponent<RectTransform>();
            clock._rt.sizeDelta = new Vector2(58, 58);
            clock._group = go.AddComponent<CanvasGroup>();
            clock._group.blocksRaycasts = false;
            clock._group.alpha = 0f;

            Disc(go.transform, "Rim", new Color(0.08f, 0.08f, 0.14f), 58f);
            Disc(go.transform, "Face", new Color(0.32f, 0.34f, 0.45f), 48f);
            clock._fill = Disc(go.transform, "Fill", Color.white, 48f);
            clock._fill.type = Image.Type.Filled;
            clock._fill.fillMethod = Image.FillMethod.Radial360;
            clock._fill.fillOrigin = (int)Image.Origin360.Top;
            clock._fill.fillClockwise = true;
            clock._fill.fillAmount = 0f;

            var hand = new GameObject("Hand").AddComponent<Image>();
            hand.transform.SetParent(go.transform, false);
            hand.color = new Color(0.08f, 0.08f, 0.14f);
            hand.raycastTarget = false;
            clock._hand = hand.rectTransform;
            clock._hand.pivot = new Vector2(0.5f, 0f);
            clock._hand.sizeDelta = new Vector2(5, 23);
            clock._hand.anchoredPosition = Vector2.zero;
        }

        static Image Disc(Transform parent, string name, Color color, float size)
        {
            var img = new GameObject(name).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = UIFactory.Circle;
            img.color = color;
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            return img;
        }

        void LateUpdate()
        {
            _age += Time.deltaTime;
            if (_owner == null || _owner.isDead || _age >= _duration)
            {
                Destroy(gameObject);
                return;
            }
            // Shown once the unit has landed.
            const float delay = 0.28f;
            float k = Mathf.Clamp01((_age - delay) / Mathf.Max(0.05f, _duration - delay));
            _group.alpha = _age < delay ? 0f : 1f;
            _fill.fillAmount = k;
            _hand.localRotation = Quaternion.Euler(0f, 0f, -360f * k);
            var cam = Camera.main;
            if (cam != null) _rt.position = (Vector2)cam.WorldToScreenPoint(_owner.transform.position + Vector3.up * _height);
        }
    }
}
