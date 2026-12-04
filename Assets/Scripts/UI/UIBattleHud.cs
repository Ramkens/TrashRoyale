using UnityEngine;
using UnityEngine.UI;
using TrashRoyale.Audio;
using TrashRoyale.Core;
using TrashRoyale.Match;
using TrashRoyale.Menu;

namespace TrashRoyale.UI
{
    /// <summary>
    /// Battle screen in the Clash Royale layout: opponent and timer on top,
    /// crown score on the right, and a bottom tray with the next card, the
    /// four-card hand and the ten-segment elixir bar.
    /// </summary>
    public class UIBattleHud : MonoBehaviour
    {
        const float TrayHeight = 400f;

        Canvas _canvas;
        Text _timerText, _enemyCrowns, _playerCrowns, _phaseText, _elixirText, _multiplier, _message, _ghostName;
        RectTransform _elixirFill, _elixirDrop;
        readonly UICardSlot[] _cardSlots = new UICardSlot[4];
        UINextCard _nextCard;
        GameObject _endScreen;
        Text _endText;
        Image _dragCard;
        ArenaTouch _arenaTouch;
        PlacementOverlay _placement;
        PlacementGhost _ghost;
        CardData _ghostCard;
        float _messageTime;
        int _selected = -1;
        bool _wasSelected;

        public Camera arenaCamera;
        public bool placementMode => _selected >= 0;

        public static UIBattleHud Build(Camera cam, string opponentName = "Соперник")
        {
            var go = new GameObject("BattleHUD");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            var hud = go.AddComponent<UIBattleHud>();
            hud._canvas = canvas;
            hud.arenaCamera = cam;
            hud.BuildContent(opponentName);
            return hud;
        }

        // ------------------------------------------------------------ layout

        void BuildContent(string opponentName)
        {
            // First child, so every button drawn later sits above it.
            var touch = new GameObject("ArenaTouch").AddComponent<Image>();
            touch.transform.SetParent(transform, false);
            touch.color = new Color(0, 0, 0, 0);
            UIFactory.Place(touch, 0f, 0f, 1f, 1f);
            _arenaTouch = touch.gameObject.AddComponent<ArenaTouch>();
            _arenaTouch.Aim = p => { if (_selected >= 0) Aim(p); };
            _arenaTouch.Release = p => { if (_selected >= 0) TryPlace(p); };
            _arenaTouch.gameObject.SetActive(false);

            BuildTop(opponentName);
            BuildTray();

            _message = Label(transform, "", 44, new Color(1f, 0.92f, 0.7f));
            Anchor(_message.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, TrayHeight + 70), new Vector2(860, 70));

            _ghostName = Label(transform, "", 36, Color.white);
            Anchor(_ghostName.rectTransform, Vector2.zero, Vector2.zero, new Vector2(520, 50));
            _ghostName.gameObject.SetActive(false);

            _dragCard = new GameObject("DragCard").AddComponent<Image>();
            _dragCard.transform.SetParent(transform, false);
            _dragCard.raycastTarget = false;
            _dragCard.preserveAspect = true;
            Anchor(_dragCard.rectTransform, Vector2.zero, Vector2.zero, new Vector2(170, 255));
            _dragCard.gameObject.SetActive(false);
        }

        void BuildTop(string opponentName)
        {
            var name = Box(transform, "EnemyPlate", new Color(0.06f, 0.07f, 0.16f, 0.82f));
            Anchor(name.rectTransform, new Vector2(0f, 1f), new Vector2(190, -62), new Vector2(350, 84));
            var nameText = MenuKit.Label(name.transform, opponentName, 38, new Color(1f, 0.55f, 0.5f), TextAnchor.MiddleCenter, 0.03f, 0f, 0.97f, 1f);
            nameText.horizontalOverflow = HorizontalWrapMode.Wrap;
            nameText.resizeTextForBestFit = true;
            nameText.resizeTextMinSize = 18;
            nameText.resizeTextMaxSize = 38;

            var timer = Box(transform, "TimerPlate", new Color(0.06f, 0.07f, 0.16f, 0.82f));
            Anchor(timer.rectTransform, new Vector2(1f, 1f), new Vector2(-125, -82), new Vector2(220, 124));
            MenuKit.Label(timer.transform, "Осталось:", 26, new Color(0.75f, 0.8f, 1f), TextAnchor.MiddleCenter, 0f, 0.62f, 1f, 0.98f);
            _timerText = MenuKit.Label(timer.transform, "3:00", 58, Color.white, TextAnchor.MiddleCenter, 0f, 0.02f, 1f, 0.64f);

            _enemyCrowns = CrownScore("EnemyScore", new Color(0.82f, 0.2f, 0.22f, 0.92f), 130f);
            _playerCrowns = CrownScore("PlayerScore", new Color(0.18f, 0.45f, 0.92f, 0.92f), 26f);

            _phaseText = Label(transform, "", 46, new Color(1f, 0.85f, 0.35f));
            Anchor(_phaseText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -190), new Vector2(900, 70));
        }

        Text CrownScore(string id, Color color, float y)
        {
            var box = Box(transform, id, color);
            Anchor(box.rectTransform, new Vector2(1f, 0.5f), new Vector2(-52, y), new Vector2(86, 96));
            var crown = UIFactory.MakeIcon(box.transform, "Crown", "Icons/crown", new Vector2(48, 48));
            crown.color = MenuKit.Gold;
            UIFactory.Place(crown, 0.18f, 0.5f, 0.82f, 0.96f);
            return MenuKit.Label(box.transform, "0", 46, Color.white, TextAnchor.MiddleCenter, 0f, 0f, 1f, 0.54f);
        }

        void BuildTray()
        {
            var tray = new GameObject("Tray").AddComponent<Image>();
            tray.transform.SetParent(transform, false);
            tray.color = new Color(0.11f, 0.17f, 0.34f);
            var rt = tray.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(0, TrayHeight);
            rt.anchoredPosition = Vector2.zero;
            Strip(tray.transform, new Color(0.36f, 0.55f, 0.9f), 0.982f, 1f);
            Strip(tray.transform, new Color(0.05f, 0.08f, 0.18f), 0.966f, 0.982f);
            Strip(tray.transform, new Color(0.07f, 0.11f, 0.24f), 0f, 0.215f);

            MenuKit.Label(tray.transform, "Далее:", 28, new Color(0.8f, 0.86f, 1f), TextAnchor.MiddleCenter, 0.005f, 0.64f, 0.17f, 0.72f);
            _nextCard = UINextCard.Build(tray.transform, 0.018f, 0.26f, 0.158f, 0.63f);

            for (int i = 0; i < 4; i++)
            {
                float x = 0.178f + i * 0.204f;
                var well = Box(tray.transform, "Well" + i, new Color(0.05f, 0.08f, 0.19f));
                UIFactory.Place(well, x, 0.23f, x + 0.196f, 0.93f);
                var slot = UICardSlot.Build(tray.transform, i, x + 0.006f, 0.24f, x + 0.19f, 0.92f);
                slot.Pressed = OnSlotPressed;
                slot.Tapped = OnSlotTapped;
                slot.Dragged = (_, p) => Aim(p);
                slot.Dropped = (_, p) => TryPlace(p);
                _cardSlots[i] = slot;
            }

            var track = Box(tray.transform, "ElixirTrack", new Color(0.03f, 0.03f, 0.09f));
            UIFactory.Place(track, 0.17f, 0.04f, 0.985f, 0.175f);
            var area = new GameObject("FillArea").AddComponent<RectTransform>();
            area.SetParent(track.transform, false);
            area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(6, 6); area.offsetMax = new Vector2(-6, -6);
            var fill = new GameObject("Fill").AddComponent<Image>();
            fill.transform.SetParent(area, false);
            fill.color = new Color(0.82f, 0.2f, 0.88f);
            fill.raycastTarget = false;
            _elixirFill = fill.rectTransform;
            UIFactory.Place(fill, 0f, 0f, 0.5f, 1f);
            Strip(fill.transform, new Color(1f, 0.62f, 1f, 0.7f), 0.62f, 0.92f);
            for (int i = 1; i < 10; i++)
            {
                var tick = new GameObject("Tick" + i).AddComponent<Image>();
                tick.transform.SetParent(area, false);
                tick.color = new Color(0.03f, 0.03f, 0.09f, 0.75f);
                tick.raycastTarget = false;
                var t = tick.rectTransform;
                t.anchorMin = new Vector2(i / 10f, 0f); t.anchorMax = new Vector2(i / 10f, 1f);
                t.sizeDelta = new Vector2(4, 0); t.anchoredPosition = Vector2.zero;
            }

            var drop = new GameObject("ElixirDrop").AddComponent<Image>();
            drop.transform.SetParent(tray.transform, false);
            drop.sprite = UIFactory.Drop;
            drop.color = new Color(0.85f, 0.22f, 0.9f);
            drop.raycastTarget = false;
            _elixirDrop = drop.rectTransform;
            Anchor(_elixirDrop, new Vector2(0.165f, 0.128f), Vector2.zero, new Vector2(78, 94));
            _elixirText = MenuKit.Label(drop.transform, "5", 50, Color.white, TextAnchor.MiddleCenter, 0f, 0.02f, 1f, 0.7f);

            _multiplier = MenuKit.Label(tray.transform, "", 40, new Color(1f, 0.55f, 1f), TextAnchor.MiddleCenter, 0.005f, 0.04f, 0.12f, 0.175f);
        }

        static void Strip(Transform parent, Color color, float yMin, float yMax)
        {
            var img = new GameObject("Strip").AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.color = color;
            img.raycastTarget = false;
            UIFactory.Place(img, 0f, yMin, 1f, yMax);
        }

        static Image Box(Transform parent, string name, Color color)
        {
            var img = new GameObject(name).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = UIFactory.Rounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text Label(Transform parent, string content, int size, Color color)
        {
            var t = UIFactory.MakeText(parent, "Label", content, size, TextAnchor.MiddleCenter);
            t.color = color;
            return t;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        // ------------------------------------------------------------ every frame

        void Update()
        {
            var match = MatchManager.I;
            if (match == null || match.PlayerElixir == null) return;

            float elixir = match.PlayerElixir.Current;
            _elixirFill.anchorMax = new Vector2(Mathf.Clamp01(elixir / ElixirManager.Max), 1f);
            _elixirText.text = Mathf.FloorToInt(elixir).ToString();
            float beat = elixir >= ElixirManager.Max - 0.01f ? 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * 6f)) : 1f;
            _elixirDrop.localScale = new Vector3(beat, beat, 1f);

            int sec = Mathf.Max(0, Mathf.CeilToInt(match.TimeRemaining));
            _timerText.text = $"{sec / 60}:{sec % 60:00}";
            _timerText.color = sec <= 30 && match.Phase != MatchPhase.Countdown ? new Color(1f, 0.4f, 0.35f) : Color.white;
            _playerCrowns.text = match.PlayerCrowns.ToString();
            _enemyCrowns.text = match.EnemyCrowns.ToString();
            _multiplier.text = match.Phase == MatchPhase.DoubleElixir ? "x2"
                : match.Phase == MatchPhase.TripleElixir ? "x3" : "";
            _phaseText.text = match.Phase switch
            {
                MatchPhase.DoubleElixir => match.TimeRemaining > 112f ? "Эликсир x2!" : "",
                MatchPhase.TripleElixir => match.TimeRemaining > 22f ? "Эликсир x3!" : "",
                MatchPhase.Overtime => "Овертайм!",
                _ => ""
            };

            if (match.Phase == MatchPhase.Ended && _selected >= 0) Deselect();

            for (int i = 0; i < 4; i++)
                _cardSlots[i].SetCard(match.PlayerDeck?.Hand[i], elixir, i == _selected);
            _nextCard.SetCard(match.PlayerDeck?.NextCard);

            if (_messageTime > 0f)
            {
                _messageTime -= Time.deltaTime;
                if (_messageTime <= 0f) _message.text = "";
            }
        }

        // ------------------------------------------------------------ choosing and placing

        CardData SelectedCard =>
            _selected >= 0 && MatchManager.I != null && MatchManager.I.PlayerDeck != null
                ? MatchManager.I.PlayerDeck.Hand[_selected] : null;

        void OnSlotPressed(int slot)
        {
            var match = MatchManager.I;
            if (match == null || match.Phase == MatchPhase.Ended) return;
            _wasSelected = _selected == slot;
            if (_wasSelected) return;
            Deselect();
            _selected = slot;
            AudioManager.PlayOneShot("card_select", Vector3.zero);
            if (_placement == null) _placement = PlacementOverlay.Create();
            _placement.Show(SelectedCard);
            _arenaTouch.gameObject.SetActive(true);
        }

        void OnSlotTapped(int slot)
        {
            if (_wasSelected && _selected == slot) Deselect();
        }

        void Deselect()
        {
            _selected = -1;
            HideAim();
            if (_placement != null) _placement.Hide();
            if (_arenaTouch != null) _arenaTouch.gameObject.SetActive(false);
        }

        void HideAim()
        {
            if (_ghost != null) Destroy(_ghost.gameObject);
            _ghost = null;
            _ghostCard = null;
            if (_ghostName != null) _ghostName.gameObject.SetActive(false);
            if (_dragCard != null) _dragCard.gameObject.SetActive(false);
            if (_placement != null) _placement.HideCursor();
        }

        bool OverTray(Vector2 screenPos) => screenPos.y < TrayHeight * _canvas.scaleFactor;

        /// <summary>Where on the ground the finger points, kept inside the field.</summary>
        bool GroundPoint(Vector2 screenPos, out Vector3 point)
        {
            point = Vector3.zero;
            if (arenaCamera == null) return false;
            var ray = arenaCamera.ScreenPointToRay(screenPos);
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var enter)) return false;
            point = ray.GetPoint(enter);
            point.x = Mathf.Clamp(point.x, -ArenaController.HalfWidth + 0.3f, ArenaController.HalfWidth - 0.3f);
            point.z = Mathf.Clamp(point.z, -ArenaController.HalfLength + 0.3f, ArenaController.HalfLength - 0.3f);
            return true;
        }

        void Aim(Vector2 screenPos)
        {
            var card = SelectedCard;
            if (card == null) return;
            if (OverTray(screenPos))
            {
                // Back over the hand: carry the card itself.
                HideAim();
                _dragCard.sprite = _cardSlots[_selected].Art;
                _dragCard.rectTransform.position = screenPos;
                _dragCard.gameObject.SetActive(true);
                return;
            }
            _dragCard.gameObject.SetActive(false);
            if (!GroundPoint(screenPos, out var point)) return;

            if (_ghost == null || _ghostCard != card)
            {
                if (_ghost != null) Destroy(_ghost.gameObject);
                _ghost = PlacementGhost.Create(card);
                _ghostCard = card;
            }
            bool valid = ArenaController.I != null && ArenaController.I.IsValidPlacement(Team.Player, point, card);
            _ghost.Move(point, valid);
            _placement.SetCursor(point, valid);

            _ghostName.gameObject.SetActive(true);
            _ghostName.text = card.displayName;
            _ghostName.rectTransform.position = (Vector2)arenaCamera.WorldToScreenPoint(point + Vector3.up * _ghost.LabelHeight);
        }

        void TryPlace(Vector2 screenPos)
        {
            var match = MatchManager.I;
            var card = SelectedCard;
            bool overTray = OverTray(screenPos);
            HideAim();
            if (match == null || card == null || overTray) return; // card goes back to the hand, still selected
            if (!GroundPoint(screenPos, out var point)) return;

            if (match.Phase == MatchPhase.Countdown) Say("Бой ещё не начался");
            else if (!ArenaController.I.IsValidPlacement(Team.Player, point, card)) Say("Сюда ставить нельзя");
            else if (match.PlayerElixir.Current < card.elixirCost - 0.001f) Say("Не хватает эликсира");
            else if (match.TryDeployPlayer(_selected, point)) Deselect();
        }

        void Say(string text)
        {
            _message.text = text;
            _messageTime = 1.2f;
            AudioManager.PlayOneShot("ui_tab", Vector3.zero);
        }

        public void ShowEndScreen(bool won, int crowns, int enemyCrowns, int trophyDelta)
        {
            Deselect();
            if (_endScreen != null) Destroy(_endScreen);
            var dim = UIFactory.MakePanel(transform, "EndScreen", new Color(0, 0, 0, 0.85f));
            _endScreen = dim.gameObject;
            UIFactory.Place(dim, 0f, 0f, 1f, 1f);
            var panel = UIFactory.MakePanel(_endScreen.transform, "Panel", TrashRoyale.Menu.MenuKit.Surface);
            UIFactory.Place(panel, 0.08f, 0.28f, 0.92f, 0.74f);

            _endText = TrashRoyale.Menu.MenuKit.Label(panel.transform, won ? "ПОБЕДА!" : "ПОРАЖЕНИЕ", 90,
                won ? TrashRoyale.Menu.MenuKit.Gold : TrashRoyale.Menu.MenuKit.Red, TextAnchor.MiddleCenter, 0.05f, 0.74f, 0.95f, 0.96f);
            for (int i = 0; i < 3; i++)
            {
                var crown = UIFactory.MakeIcon(panel.transform, "Crown" + i, "Icons/crown", new Vector2(120, 120));
                UIFactory.Place(crown, 0.12f + i * 0.27f, 0.50f, 0.34f + i * 0.27f, 0.72f);
                crown.color = i < crowns ? TrashRoyale.Menu.MenuKit.Gold : new Color(0.3f, 0.3f, 0.36f);
                if (i < crowns) crown.gameObject.AddComponent<TrashRoyale.Menu.Pulse>().Amount = 0.08f;
            }
            string result = crowns + " : " + enemyCrowns;
            if (trophyDelta != 0) result += "     кубки " + (trophyDelta > 0 ? "+" : "") + trophyDelta;
            TrashRoyale.Menu.MenuKit.Label(panel.transform, result, 46, Color.white, TextAnchor.MiddleCenter, 0.05f, 0.34f, 0.95f, 0.46f);

            TrashRoyale.Menu.MenuKit.Button(panel.transform, "В МЕНЮ", TrashRoyale.Menu.MenuKit.Gold, TrashRoyale.Menu.MenuKit.GoldEdge,
                0.2f, 0.08f, 0.8f, 0.27f, () => UnityEngine.SceneManagement.SceneManager.LoadScene("Main"));
        }
    }
}
