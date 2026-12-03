using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TrashRoyale.Audio;
using TrashRoyale.Core;
using TrashRoyale.Persistence;
using TrashRoyale.UI;

namespace TrashRoyale.Menu
{
    /// <summary>Deck on top, collection below. Tap a card, press "use", tap the deck card to replace.</summary>
    public class CardsPage : MonoBehaviour
    {
        PlayerProfile _profile;
        Transform _canvas;
        RectTransform _content;
        PageScroll _scroll;
        float _width;
        string _picked;      // card waiting to be put into the deck
        string _selected;    // card whose action buttons are open
        bool _byCost;

        public static CardsPage Build(RectTransform page, Transform canvas, PlayerProfile profile, float width)
        {
            var self = page.gameObject.AddComponent<CardsPage>();
            self._profile = profile;
            self._canvas = canvas;
            self._width = width;
            self._content = MenuKit.ScrollList(page, 0f, 1f, out self._scroll);
            self.Rebuild();
            return self;
        }

        void Rebuild()
        {
            MenuKit.Clear(_content);
            float cardH = _width * 0.94f / 4f * 1.5f;
            float y = 10f;

            float total = 0f;
            foreach (var id in _profile.deck) total += CardDatabase.Get(id)?.elixirCost ?? 0;
            Header(_picked == null ? "БОЕВАЯ КОЛОДА" : "КАКУЮ КАРТУ ЗАМЕНИТЬ?", y);
            y += 80f;
            for (int i = 0; i < _profile.deck.Count; i++)
                Cell(CardDatabase.Get(_profile.deck[i]), i % 4, y + (i / 4) * cardH, cardH, i);
            y += cardH * 2f + 8f;
            Line("Средний эликсир: " + (total / Mathf.Max(1, _profile.deck.Count)).ToString("0.0"), y, new Color(1f, 0.6f, 0.96f));
            y += 70f;

            if (_picked != null)
            {
                var holder = MenuKit.Node(_content, "Cancel", 0f, 1f, 1f, 1f);
                MenuKit.FromTop(holder, 0.3f, 0.7f, y, 100f);
                MenuKit.Button(holder, "ОТМЕНА", MenuKit.Red, MenuKit.RedEdge, 0f, 0f, 1f, 1f, () => { _picked = null; Rebuild(); });
                y += 130f;
            }

            var rest = new List<CardData>();
            foreach (var c in CardDatabase.All) if (!_profile.deck.Contains(c.id)) rest.Add(c);
            if (_byCost) rest.Sort((a, b) => a.elixirCost.CompareTo(b.elixirCost));

            Header("КОЛЛЕКЦИЯ", y);
            y += 80f;
            var sort = MenuKit.Node(_content, "Sort", 0f, 1f, 1f, 1f);
            MenuKit.FromTop(sort, 0.22f, 0.78f, y, 90f);
            MenuKit.Button(sort, _byCost ? "ПО ЭЛИКСИРУ" : "ПО ПОРЯДКУ", MenuKit.Blue, MenuKit.BlueEdge, 0f, 0f, 1f, 1f,
                () => { _byCost = !_byCost; _selected = null; Rebuild(); });
            y += 110f;
            for (int i = 0; i < rest.Count; i++)
                Cell(rest[i], i % 4, y + (i / 4) * cardH, cardH, -1);
            y += ((rest.Count + 3) / 4) * cardH + 180f;

            _content.sizeDelta = new Vector2(0f, y);
        }

        void Header(string text, float y)
        {
            var box = UIFactory.MakeBox(_content, "Header", MenuKit.Surface, 0f, 1f, 1f, 1f);
            MenuKit.FromTop(box.rectTransform, 0.03f, 0.97f, y, 68f);
            MenuKit.Label(box.transform, text, 38, Color.white, TextAnchor.MiddleCenter, 0.02f, 0f, 0.98f, 1f);
        }

        void Line(string text, float y, Color color)
        {
            var holder = MenuKit.Node(_content, "Line", 0f, 1f, 1f, 1f);
            MenuKit.FromTop(holder, 0.03f, 0.97f, y, 56f);
            MenuKit.Label(holder, text, 32, color, TextAnchor.MiddleCenter, 0f, 0f, 1f, 1f);
        }

        void Cell(CardData card, int column, float y, float height, int deckSlot)
        {
            if (card == null) return;
            var holder = MenuKit.Node(_content, "Card_" + card.id, 0f, 1f, 1f, 1f);
            float x = 0.03f + column * 0.235f;
            MenuKit.FromTop(holder, x, x + 0.235f, y, height);

            var art = UIFactory.MakeCardArt(holder, card.id);
            UIFactory.Place(art, 0.03f, 0.02f, 0.97f, 0.98f);
            MenuKit.Clickable(art, () => Tap(card, deckSlot), "card_select");
            art.gameObject.AddComponent<PressScale>();
            if (_picked != null && deckSlot >= 0) holder.gameObject.AddComponent<Wiggle>();
            if (_picked != null && deckSlot < 0 && _picked != card.id) art.color = new Color(0.4f, 0.4f, 0.4f);

            if (_selected == card.id && _picked == null)
            {
                holder.SetAsLastSibling();
                MenuKit.Button(holder, "ИНФО", MenuKit.Blue, MenuKit.BlueEdge, 0.04f, deckSlot < 0 ? 0.30f : 0.06f,
                    0.96f, deckSlot < 0 ? 0.52f : 0.28f, () => CardInfoPopup.Open(_canvas, card));
                if (deckSlot < 0)
                {
                    MenuKit.Button(holder, "ВЗЯТЬ", MenuKit.Green, MenuKit.GreenEdge, 0.04f, 0.05f, 0.96f, 0.27f, () =>
                    {
                        _picked = card.id;
                        _selected = null;
                        Rebuild();
                        _scroll.verticalNormalizedPosition = 1f;
                    });
                }
            }
        }

        void Tap(CardData card, int deckSlot)
        {
            if (_picked != null)
            {
                if (deckSlot < 0) return;
                _profile.deck[deckSlot] = _picked;
                _picked = null;
                _profile.Save();
                AudioManager.PlaySfx("card_play");
            }
            else
            {
                _selected = _selected == card.id ? null : card.id;
            }
            Rebuild();
        }
    }
}
