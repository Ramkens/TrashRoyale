using System;
using UnityEngine;
using UnityEngine.UI;
using TrashRoyale.Match;
using TrashRoyale.Persistence;
using TrashRoyale.UI;

namespace TrashRoyale.Menu
{
    public static class BattlePage
    {
        public static void Build(RectTransform page, Transform canvas, PlayerProfile profile, Action openArenas)
        {
            MenuKit.Clear(page);
            var theme = ArenaTheme.Current(profile.trophies);
            int idx = ArenaTheme.IndexFor(profile.trophies);

            MenuKit.Label(page, "АРЕНА " + (idx + 1), 34, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleCenter, 0.1f, 0.93f, 0.9f, 0.98f);
            MenuKit.Label(page, theme.DisplayName, 66, MenuKit.Gold, TextAnchor.MiddleCenter, 0.05f, 0.855f, 0.95f, 0.935f);

            var art = UIFactory.MakePanel(page, "Arena", Color.white);
            UIFactory.Place(art, 0.08f, 0.40f, 0.92f, 0.845f);
            var tex = Resources.Load<Texture2D>("ArenaThumbs/" + theme.ThumbnailKey);
            if (tex != null)
            {
                art.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                art.preserveAspect = true;
            }
            else art.color = theme.PlayerSideTint;
            MenuKit.Clickable(art, openArenas);
            art.gameObject.AddComponent<Pulse>().Amount = 0.012f;

            // Progress to the next arena.
            bool last = idx >= ArenaTheme.All.Length - 1;
            int floor = ArenaTheme.TrophyFloor(idx);
            int next = last ? floor : ArenaTheme.TrophyFloor(idx + 1);
            float progress = last ? 1f : Mathf.InverseLerp(floor, next, profile.trophies);
            var bar = UIFactory.MakeBox(page, "Progress", MenuKit.Surface, 0.12f, 0.335f, 0.88f, 0.385f);
            if (progress > 0.02f) UIFactory.MakeBox(bar.transform, "Fill", MenuKit.Gold, 0f, 0f, progress, 1f);
            MenuKit.Label(bar.transform, last ? "Высшая арена" : profile.trophies + " / " + next, 32, Color.white,
                TextAnchor.MiddleCenter, 0f, 0f, 1f, 1f);

            var face = MenuKit.Button(page, "", MenuKit.Gold, MenuKit.GoldEdge, 0.18f, 0.15f, 0.82f, 0.30f,
                () => MatchmakingOverlay.Open(canvas, profile), "card_play");
            var icon = UIFactory.MakeIcon(face.transform, "Icons/crossed_swords", new Vector2(80, 80));
            UIFactory.Place(icon, 0.36f, 0.50f, 0.64f, 0.94f);
            MenuKit.Label(face.transform, "В БОЙ!", 84, Color.white, TextAnchor.MiddleCenter, 0.05f, 0.04f, 0.95f, 0.52f);
            face.transform.parent.gameObject.name = "BattleButton";
            face.gameObject.AddComponent<Pulse>();

            MenuKit.Button(page, "ТРЕНИРОВКА", MenuKit.Blue, MenuKit.BlueEdge, 0.27f, 0.04f, 0.73f, 0.115f,
                () => TrainingPopup.Open(canvas));
        }
    }
}
