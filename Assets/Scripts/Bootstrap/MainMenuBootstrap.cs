using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TrashRoyale.Audio;
using TrashRoyale.Persistence;
using TrashRoyale.UI;
using TrashRoyale.Core;
using TrashRoyale.Menu;

namespace TrashRoyale.Bootstrap
{
    /// <summary>Menu shell: top bar, five swipeable pages and the tab bar.</summary>
    public class MainMenuBootstrap : MonoBehaviour
    {
        const int BattleTab = 2;
        static readonly string[] TabNames = { "НАГРАДЫ", "КАРТЫ", "БОЙ", "АРЕНЫ", "ПРОФИЛЬ" };
        static readonly string[] TabIcons = { "tab_rewards", "tab_cards", "tab_battle", "tab_arenas", "tab_profile" };

        Canvas _canvas;
        PlayerProfile _profile;
        SwipePager _pager;
        readonly RectTransform[] _pages = new RectTransform[5];
        readonly RectTransform[] _tabs = new RectTransform[5];
        readonly Image[] _tabBacks = new Image[5];
        Text _name, _tier, _trophies;
        Image _banner;
        float _shownTrophies;

        void Start()
        {
            CardDatabase.EnsureLoaded();
            AudioManager.Boot();
            ScreenFade.Boot();
            _profile = PlayerProfile.Load();
            EnsureCamera();
            EnsureEventSystem();
            BuildUI();
            AudioManager.PlayMusic("menu_music");
        }

        void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        void EnsureCamera()
        {
            if (Camera.main != null) return;
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.13f, 0.32f);
            go.AddComponent<AudioListener>();
        }

        void BuildUI()
        {
            var canvasGo = new GameObject("MainMenuCanvas");
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 1f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildBackground();
            BuildPages();
            BuildTopBar();
            BuildTabBar();

            _pager.OnChanged = OnTabChanged;
            _pager.Go(BattleTab, true);
        }

        void BuildBackground()
        {
            var bg = UIFactory.MakePanel(_canvas.transform, "BG", Color.white);
            UIFactory.Place(bg, 0f, 0f, 1f, 1f);
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 64; y++)
                tex.SetPixel(0, y, Color.Lerp(new Color(0.05f, 0.09f, 0.24f), new Color(0.18f, 0.42f, 0.82f), y / 63f));
            tex.Apply();
            bg.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 100f);

            for (int i = 0; i < 14; i++)
            {
                var dot = UIFactory.MakePanel(_canvas.transform, "Bubble", new Color(1f, 1f, 1f, Random.Range(0.04f, 0.1f)));
                dot.sprite = UIFactory.Rounded;
                dot.raycastTarget = false;
                var rt = dot.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(Random.value, Random.value);
                rt.sizeDelta = Vector2.one * Random.Range(24f, 64f);
                dot.gameObject.AddComponent<Floater>().Speed = Random.Range(0.015f, 0.05f);
            }
        }

        void BuildPages()
        {
            var view = UIFactory.MakePanel(_canvas.transform, "Pager", new Color(0, 0, 0, 0.001f));
            UIFactory.Place(view, 0f, 0.105f, 1f, 0.915f);
            view.gameObject.AddComponent<RectMask2D>();
            _pager = view.gameObject.AddComponent<SwipePager>();
            _pager.Strip = MenuKit.Node(view.transform, "Strip", 0f, 0f, 1f, 1f);
            _pager.Count = _pages.Length;
            for (int i = 0; i < _pages.Length; i++)
                _pages[i] = MenuKit.Node(_pager.Strip, "Page_" + TabNames[i], i, 0f, i + 1, 1f);

            // The canvas is matched to height, so its width follows the screen aspect.
            float width = 1920f * Screen.width / Mathf.Max(1, Screen.height);
            CardsPage.Build(_pages[1], _canvas.transform, _profile, width);
            RebuildPage(0);
            RebuildPage(BattleTab);
            RebuildPage(3);
            RebuildPage(4);
        }

        void RebuildPage(int i)
        {
            if (i == 0) RewardsPage.Build(_pages[0], _profile);
            else if (i == BattleTab) BattlePage.Build(_pages[i], _canvas.transform, _profile, () => _pager.Go(3));
            else if (i == 3) ArenasPage.Build(_pages[3], _profile);
            else if (i == 4) ProfilePage.Build(_pages[4], _profile, RefreshTopBar);
        }

        void BuildTopBar()
        {
            var bar = UIFactory.MakeBox(_canvas.transform, "TopBar", MenuKit.Surface, -0.02f, 0.915f, 1.02f, 1.02f);
            _banner = UIFactory.MakeBox(bar.transform, "Banner", MenuKit.Blue, 0.04f, 0.09f, 0.6f, 0.76f);
            MenuKit.Clickable(_banner, () => _pager.Go(4));
            _name = MenuKit.Label(_banner.transform, "", 40, Color.white, TextAnchor.LowerLeft, 0.07f, 0.46f, 0.96f, 0.96f);
            _tier = MenuKit.Label(_banner.transform, "", 26, Color.white, TextAnchor.UpperLeft, 0.07f, 0.04f, 0.96f, 0.46f);

            var cups = UIFactory.MakeBox(bar.transform, "Trophies", MenuKit.Raised, 0.64f, 0.09f, 0.96f, 0.76f);
            MenuKit.Clickable(cups, () => _pager.Go(3));
            var icon = UIFactory.MakeIcon(cups.transform, "Icons/trophy", new Vector2(56, 56));
            UIFactory.Place(icon, 0.06f, 0.2f, 0.32f, 0.8f);
            icon.color = MenuKit.Gold;
            _trophies = MenuKit.Label(cups.transform, "0", 48, MenuKit.Gold, TextAnchor.MiddleCenter, 0.34f, 0.08f, 0.96f, 0.92f);
            RefreshTopBar();
        }

        void RefreshTopBar()
        {
            _name.text = _profile.playerName;
            _tier.text = BotLadder.TierName(_profile.trophies);
            if (!string.IsNullOrEmpty(_profile.bannerColorHex) &&
                ColorUtility.TryParseHtmlString(_profile.bannerColorHex, out var c)) _banner.color = c;
        }

        void BuildTabBar()
        {
            var bar = UIFactory.MakePanel(_canvas.transform, "TabBar", MenuKit.Surface);
            UIFactory.Place(bar, 0f, 0f, 1f, 0.105f);
            for (int i = 0; i < 5; i++)
            {
                int index = i;
                var back = UIFactory.MakeBox(bar.transform, "Tab_" + TabNames[i], MenuKit.Surface, i * 0.2f + 0.004f, 0.04f, (i + 1) * 0.2f - 0.004f, 0.96f);
                MenuKit.Clickable(back, () => _pager.Go(index), "ui_tab");
                _tabBacks[i] = back;
                var content = MenuKit.Node(back.transform, "Content", 0f, 0f, 1f, 1f);
                var icon = UIFactory.MakeIcon(content, "Icons/" + TabIcons[i], new Vector2(72, 72));
                UIFactory.Place(icon, 0.2f, 0.36f, 0.8f, 0.88f);
                MenuKit.Label(content, TabNames[i], 26, Color.white, TextAnchor.MiddleCenter, 0.03f, 0.06f, 0.97f, 0.34f);
                _tabs[i] = content;
            }
        }

        void OnTabChanged(int index)
        {
            // Other tabs may have changed the profile.
            if (index != 1) RebuildPage(index);
            RefreshTopBar();
        }

        void Update()
        {
            if (_pager == null) return;
            float k = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            for (int i = 0; i < 5; i++)
            {
                bool active = _pager.Index == i;
                float scale = Mathf.Lerp(_tabs[i].localScale.x, active ? 1.14f : 0.9f, k);
                _tabs[i].localScale = new Vector3(scale, scale, 1f);
                _tabs[i].anchoredPosition = Vector2.Lerp(_tabs[i].anchoredPosition, new Vector2(0f, active ? 18f : 0f), k);
                _tabBacks[i].color = Color.Lerp(_tabBacks[i].color, active ? MenuKit.Blue : MenuKit.Surface, k);
            }
            // Trophy counter rolls up to the real value.
            _shownTrophies = Mathf.MoveTowards(_shownTrophies, _profile.trophies,
                Mathf.Max(40f, _profile.trophies) * Time.unscaledDeltaTime);
            _trophies.text = Mathf.RoundToInt(_shownTrophies).ToString();
        }
    }
}
