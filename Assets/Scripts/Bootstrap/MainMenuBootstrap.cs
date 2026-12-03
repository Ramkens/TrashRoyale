using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TrashRoyale.Audio;
using TrashRoyale.Persistence;
using TrashRoyale.UI;
using TrashRoyale.Core;
using TrashRoyale.Match;
using TrashRoyale.Net;

namespace TrashRoyale.Bootstrap
{
    public class MainMenuBootstrap : MonoBehaviour
    {
        Canvas _canvas;
        Text _trophiesText;
        Text _playerNameText;
        Text _tierText;
        Transform _deckPreview;
        PlayerProfile _profile;

        void Start()
        {
            CardDatabase.EnsureLoaded();
            AudioManager.Boot();
            _profile = PlayerProfile.Load();

            EnsureCamera();
            EnsureEventSystem();
            BuildUI();
            AudioManager.PlayMusic("menu_music");
            // PR5: kick off the cloud-sync singleton so saves get
            // pushed even if the user never opens the login popup
            // (no-ops while logged out).
            CloudProfileSync.EnsureBooted();

            // If app was launched via deep link (trashroyale://join/CODE or
            // https://trashroyale-relay.onrender.com/join/CODE), auto-open the
            // friendly battle popup with the code prefilled.
            var pendingCode = TrashRoyale.Net.DeepLinkHandler.ConsumeJoinCode();
            if (!string.IsNullOrEmpty(pendingCode))
            {
                FriendlyBattlePopup.Open(_canvas.transform, pendingCode);
            }
            // Login is no longer surfaced at startup — players should be
            // able to play immediately. Account-linking (so progress can
            // sync across devices) lives in Settings → "Привязать
            // аккаунт", reached from the gear icon in the main menu.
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

        static readonly Color Surface = new Color(0.09f, 0.10f, 0.18f, 0.94f);
        static readonly Color Raised = new Color(0.17f, 0.20f, 0.34f, 1f);
        static readonly Color Gold = new Color(1f, 0.78f, 0.22f, 1f);
        static readonly Color GoldShadow = new Color(0.66f, 0.42f, 0.05f, 1f);
        static readonly Color Blue = new Color(0.24f, 0.52f, 0.92f, 1f);
        static readonly Color BlueShadow = new Color(0.12f, 0.28f, 0.58f, 1f);

        Image _banner;
        Text _elixirText;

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
            BuildTopBar();
            BuildArenaCard();
            BuildBattleButton();
            BuildDeckPanel();
            BuildBottomNav();
        }

        void BuildBackground()
        {
            var bg = UIFactory.MakePanel(_canvas.transform, "BG", Color.white);
            bg.raycastTarget = false;
            UIFactory.Place(bg, 0f, 0f, 1f, 1f);

            // Smooth vertical gradient generated in code.
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var bottom = new Color(0.04f, 0.04f, 0.10f);
            var top = new Color(0.20f, 0.30f, 0.66f);
            for (int y = 0; y < 64; y++) tex.SetPixel(0, y, Color.Lerp(bottom, top, y / 63f));
            tex.Apply();
            bg.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 100f);
        }

        Button AddButton(Image target, System.Action onClick, string sfx = "click")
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

        /// <summary>Flat button with a darker "3D" edge underneath.</summary>
        Image MakeMenuButton(Transform parent, string name, Color face, Color edge,
            float xMin, float yMin, float xMax, float yMax, System.Action onClick, string sfx = "click")
        {
            var shadow = UIFactory.MakeBox(parent, name, edge, xMin, yMin, xMax, yMax);
            var top = UIFactory.MakeBox(shadow.transform, "Face", face, 0f, 0f, 1f, 1f);
            top.GetComponent<RectTransform>().offsetMin = new Vector2(0f, 12f);
            top.raycastTarget = false;
            AddButton(shadow, onClick, sfx);
            shadow.gameObject.AddComponent<PressScale>();
            return top;
        }

        Text Label(Transform parent, string name, string text, int size, TextAnchor align, Color color,
            float xMin, float yMin, float xMax, float yMax)
        {
            var t = UIFactory.MakeText(parent, name, text, size, align);
            t.color = color;
            // Shrink instead of spilling out on narrow phones.
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = size;
            UIFactory.Place(t, xMin, yMin, xMax, yMax);
            return t;
        }

        Color BannerColor()
        {
            if (!string.IsNullOrEmpty(_profile.bannerColorHex) &&
                ColorUtility.TryParseHtmlString(_profile.bannerColorHex, out var c))
            {
                return c;
            }
            return Blue;
        }

        // Profile chip (left), trophies (middle), settings (right).
        void BuildTopBar()
        {
            var root = _canvas.transform;

            _banner = UIFactory.MakeBox(root, "Profile", BannerColor(), 0.03f, 0.905f, 0.55f, 0.975f);
            AddButton(_banner, () => ProfilePopup.Open(root, _profile, RefreshBanner));
            _playerNameText = Label(_banner.transform, "Name", _profile.playerName, 40, TextAnchor.LowerLeft, Color.white, 0.07f, 0.48f, 0.96f, 0.94f);
            _tierText = Label(_banner.transform, "Tier", BotLadder.TierName(_profile.trophies), 26, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.85f), 0.07f, 0.06f, 0.96f, 0.46f);

            var trophies = UIFactory.MakeBox(root, "Trophies", Surface, 0.57f, 0.905f, 0.82f, 0.975f);
            AddButton(trophies, () => RoadToGloryPopup.Open(root, _profile));
            var cup = UIFactory.MakeIcon(trophies.transform, "Icons/trophy", new Vector2(48, 48));
            UIFactory.Place(cup, 0.06f, 0.22f, 0.34f, 0.78f);
            _trophiesText = Label(trophies.transform, "Count", _profile.trophies.ToString(), 46, TextAnchor.MiddleCenter, Gold, 0.36f, 0.1f, 0.95f, 0.9f);

            var gear = UIFactory.MakeBox(root, "Settings", Surface, 0.84f, 0.905f, 0.97f, 0.975f);
            AddButton(gear, () => SettingsPopup.Open(root, RefreshBanner));
            var icon = UIFactory.MakeIcon(gear.transform, "Icons/gear", new Vector2(64, 64));
            UIFactory.Place(icon, 0.18f, 0.18f, 0.82f, 0.82f);
        }

        void RefreshBanner()
        {
            if (_banner != null) _banner.color = BannerColor();
            if (_playerNameText != null) _playerNameText.text = _profile.playerName;
            if (_trophiesText != null) _trophiesText.text = _profile.trophies.ToString();
            if (_tierText != null) _tierText.text = BotLadder.TierName(_profile.trophies);
        }

        // Current arena art; tapping it opens the Road of Glory.
        void BuildArenaCard()
        {
            var theme = ArenaTheme.Current(_profile.trophies);
            var frame = UIFactory.MakeBox(_canvas.transform, "ArenaCard", Surface, 0.05f, 0.62f, 0.95f, 0.885f);
            AddButton(frame, () => RoadToGloryPopup.Open(_canvas.transform, _profile));

            // The window clips the picture so it fills the card edge to edge.
            var window = UIFactory.MakePanel(frame.transform, "Window", new Color(0f, 0f, 0f, 0.3f));
            window.raycastTarget = false;
            UIFactory.Place(window, 0.025f, 0.2f, 0.975f, 0.965f);
            window.gameObject.AddComponent<RectMask2D>();

            var art = UIFactory.MakePanel(window.transform, "Art", Color.white);
            art.raycastTarget = false;
            UIFactory.Place(art, 0f, 0f, 1f, 1f);
            Texture2D tex = !string.IsNullOrEmpty(theme.ThumbnailKey)
                ? Resources.Load<Texture2D>("ArenaThumbs/" + theme.ThumbnailKey)
                : null;
            if (tex != null)
            {
                art.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                var fill = art.gameObject.AddComponent<AspectRatioFitter>();
                fill.aspectRatio = (float)tex.width / tex.height;
                fill.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            }
            else
            {
                art.color = Color.Lerp(theme.PlayerSideTint, theme.EnemySideTint, 0.5f);
            }
            Label(frame.transform, "ArenaName", theme.DisplayName, 40, TextAnchor.MiddleCenter, Gold, 0.04f, 0.02f, 0.96f, 0.19f);
        }

        void BuildBattleButton()
        {
            var face = MakeMenuButton(_canvas.transform, "Battle", Gold, GoldShadow,
                0.14f, 0.51f, 0.86f, 0.6f, StartPvE, "card_play");
            Label(face.transform, "Title", "В БОЙ!", 80, TextAnchor.MiddleCenter, Color.white, 0.05f, 0.3f, 0.95f, 0.98f);
            Label(face.transform, "Sub", "бой за кубки", 28, TextAnchor.MiddleCenter, new Color(1f, 0.97f, 0.85f), 0.05f, 0.06f, 0.95f, 0.32f);
        }

        void BuildDeckPanel()
        {
            var panel = UIFactory.MakeBox(_canvas.transform, "DeckPanel", Surface, 0.03f, 0.115f, 0.97f, 0.49f);
            panel.raycastTarget = false;
            Label(panel.transform, "Header", "ТВОЯ КОЛОДА", 34, TextAnchor.MiddleLeft, Color.white, 0.04f, 0.89f, 0.62f, 0.99f);
            _elixirText = Label(panel.transform, "Elixir", "", 28, TextAnchor.MiddleRight, new Color(1f, 0.55f, 0.95f), 0.62f, 0.89f, 0.96f, 0.99f);

            var grid = new GameObject("Grid");
            grid.transform.SetParent(panel.transform, false);
            var rt = grid.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.02f, 0.02f);
            rt.anchorMax = new Vector2(0.98f, 0.88f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            _deckPreview = grid.transform;
            RebuildDeckPreview();
        }

        // 4 x 2 grid; cost and name are part of the card image itself.
        void RebuildDeckPreview()
        {
            if (_deckPreview == null) return;
            for (int i = _deckPreview.childCount - 1; i >= 0; i--) Destroy(_deckPreview.GetChild(i).gameObject);
            int total = 0, count = 0;
            for (int i = 0; i < 8; i++)
            {
                var card = i < _profile.deck.Count ? CardDatabase.Get(_profile.deck[i]) : null;
                float x = (i % 4) * 0.25f;
                float y = i < 4 ? 0.5f : 0f;
                if (card == null)
                {
                    var empty = UIFactory.MakeBox(_deckPreview, "Empty_" + i, Raised, x + 0.01f, y + 0.01f, x + 0.24f, y + 0.49f);
                    empty.raycastTarget = false;
                    continue;
                }
                var art = UIFactory.MakeCardArt(_deckPreview, card.id);
                UIFactory.Place(art, x + 0.005f, y + 0.01f, x + 0.245f, y + 0.49f);
                total += card.elixirCost;
                count++;
            }
            if (_elixirText != null)
            {
                _elixirText.text = count > 0 ? "эликсир ~" + ((float)total / count).ToString("0.0") : "";
            }
        }

        void BuildBottomNav()
        {
            var nav = UIFactory.MakeBox(_canvas.transform, "BottomNav", Surface, -0.02f, -0.02f, 1.02f, 0.1f);

            var deck = MakeMenuButton(nav.transform, "DeckTab", Blue, BlueShadow, 0.05f, 0.27f, 0.49f, 0.9f,
                () => DeckEditor.Open(_canvas.transform, _profile, RebuildDeckPreview));
            Label(deck.transform, "Label", "КОЛОДА", 40, TextAnchor.MiddleCenter, Color.white, 0.05f, 0.05f, 0.95f, 0.95f);

            var train = MakeMenuButton(nav.transform, "TrainingTab", Blue, BlueShadow, 0.51f, 0.27f, 0.95f, 0.9f,
                () => TrainingPopup.Open(_canvas.transform));
            Label(train.transform, "Label", "ТРЕНИРОВКА", 40, TextAnchor.MiddleCenter, Color.white, 0.05f, 0.05f, 0.95f, 0.95f);
        }

        void StartPvE()
        {
            var bot = BotLadder.PickFor(_profile.trophies);
            BattleLauncher.Pending = new BattleLauncher.Request
            {
                isPvE = true,
                playerDeck = new List<string>(_profile.deck),
                enemyDeck = bot.deck,
                botName = bot.name,
                botDifficulty = bot.difficulty,
                botBannerColor = bot.bannerColor,
                botIconKey = bot.iconKey,
                botBadgeKeys = bot.badgeKeys,
                trophyDelta = 30
            };
            SceneManager.LoadScene("Battle");
        }
    }
}
