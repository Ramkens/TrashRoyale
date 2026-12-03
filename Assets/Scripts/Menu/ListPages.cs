using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TrashRoyale.Audio;
using TrashRoyale.Match;
using TrashRoyale.Persistence;
using TrashRoyale.UI;

namespace TrashRoyale.Menu
{
    /// <summary>Road of arenas, highest on top.</summary>
    public static class ArenasPage
    {
        public static void Build(RectTransform page, PlayerProfile profile)
        {
            MenuKit.Clear(page);
            MenuKit.Label(page, "ПУТЬ АРЕН", 52, MenuKit.Gold, TextAnchor.MiddleCenter, 0.05f, 0.92f, 0.95f, 0.99f);
            var content = MenuKit.ScrollList(page, 0f, 0.91f, out var scroll);
            int current = ArenaTheme.IndexFor(profile.trophies);
            int count = ArenaTheme.All.Length;
            const float h = 230f;
            for (int i = 0; i < count; i++)
            {
                int arena = count - 1 - i;
                var theme = ArenaTheme.All[arena];
                bool open = profile.trophies >= ArenaTheme.TrophyFloor(arena);
                var row = UIFactory.MakeBox(content, "Arena" + arena, arena == current ? MenuKit.Raised : MenuKit.Surface, 0f, 1f, 1f, 1f);
                MenuKit.FromTop(row.rectTransform, 0.04f, 0.96f, i * (h + 16f), h);
                var thumb = UIFactory.MakePanel(row.transform, "Thumb", open ? Color.white : new Color(0.3f, 0.3f, 0.3f));
                UIFactory.Place(thumb, 0.02f, 0.07f, 0.34f, 0.93f);
                var tex = Resources.Load<Texture2D>("ArenaThumbs/" + theme.ThumbnailKey);
                if (tex != null)
                {
                    thumb.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    thumb.preserveAspect = true;
                }
                MenuKit.Label(row.transform, theme.DisplayName, 46, open ? Color.white : new Color(1f, 1f, 1f, 0.5f),
                    TextAnchor.MiddleLeft, 0.38f, 0.48f, 0.97f, 0.88f);
                string state = arena == current ? "ты здесь" : open ? "открыта" : "закрыта";
                MenuKit.Label(row.transform, "от " + ArenaTheme.TrophyFloor(arena) + " кубков · " + state, 30, MenuKit.Gold,
                    TextAnchor.MiddleLeft, 0.38f, 0.14f, 0.97f, 0.46f);
            }
            content.sizeDelta = new Vector2(0f, count * (h + 16f) + 40f);
            scroll.verticalNormalizedPosition = Mathf.Clamp01(current / (float)Mathf.Max(1, count - 1));
        }
    }

    /// <summary>Achievements; tapping an earned one pins it to the battle banner (max 3).</summary>
    public static class RewardsPage
    {
        public static void Build(RectTransform page, PlayerProfile profile)
        {
            MenuKit.Clear(page);
            MenuKit.Label(page, "НАГРАДЫ", 52, MenuKit.Gold, TextAnchor.MiddleCenter, 0.05f, 0.93f, 0.95f, 0.99f);
            MenuKit.Label(page, "нажми на полученную, чтобы повесить на баннер", 28, Color.white, TextAnchor.MiddleCenter, 0.05f, 0.895f, 0.95f, 0.93f);
            var content = MenuKit.ScrollList(page, 0f, 0.885f, out _);
            const float h = 170f;
            for (int i = 0; i < Achievements.All.Length; i++)
            {
                var def = Achievements.All[i];
                string key = def.kind.ToString();
                bool earned = profile.unlockedAchievements.Contains(key);
                bool pinned = profile.equippedBadges.Contains(key);
                var row = UIFactory.MakeBox(content, key, pinned ? MenuKit.Raised : MenuKit.Surface, 0f, 1f, 1f, 1f);
                MenuKit.FromTop(row.rectTransform, 0.04f, 0.96f, i * (h + 14f), h);
                var icon = UIFactory.MakeIcon(row.transform, "Icons/" + def.medalIconKey, new Vector2(100, 100));
                UIFactory.Place(icon, 0.03f, 0.14f, 0.19f, 0.86f);
                icon.color = earned ? def.medalColor : new Color(0.35f, 0.35f, 0.4f);
                MenuKit.Label(row.transform, def.title, 40, Color.white, TextAnchor.MiddleLeft, 0.23f, 0.5f, 0.97f, 0.9f);
                MenuKit.Label(row.transform, pinned ? "на баннере" : def.description, 28,
                    pinned ? MenuKit.Gold : new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleLeft, 0.23f, 0.12f, 0.97f, 0.48f);
                if (!earned) continue;
                MenuKit.Clickable(row, () =>
                {
                    if (!profile.equippedBadges.Remove(key) && profile.equippedBadges.Count < 3) profile.equippedBadges.Add(key);
                    profile.Save();
                    Build(page, profile);
                });
            }
            content.sizeDelta = new Vector2(0f, Achievements.All.Length * (h + 14f) + 40f);
        }
    }

    /// <summary>Nickname, statistics and sound settings.</summary>
    public static class ProfilePage
    {
        public static void Build(RectTransform page, PlayerProfile profile, Action onChanged)
        {
            MenuKit.Clear(page);
            MenuKit.Label(page, "ПРОФИЛЬ", 52, MenuKit.Gold, TextAnchor.MiddleCenter, 0.05f, 0.93f, 0.95f, 0.99f);

            var input = UIFactory.MakeInputField(page, "Nick", profile.playerName, 48);
            UIFactory.Place(input, 0.1f, 0.83f, 0.9f, 0.91f);
            input.onEndEdit.AddListener(value =>
            {
                if (string.IsNullOrWhiteSpace(value)) return;
                profile.playerName = value.Trim();
                profile.Save();
                onChanged();
            });

            var stats = UIFactory.MakeBox(page, "Stats", MenuKit.Surface, 0.08f, 0.55f, 0.92f, 0.80f);
            Row(stats.transform, 0, "Кубки", profile.trophies.ToString());
            Row(stats.transform, 1, "Победы", profile.wins.ToString());
            Row(stats.transform, 2, "Поражения", profile.losses.ToString());
            Row(stats.transform, 3, "Короны", profile.totalCrownsScored.ToString());

            var sound = UIFactory.MakeBox(page, "Sound", MenuKit.Surface, 0.08f, 0.22f, 0.92f, 0.50f);
            AudioManager.Boot();
            Volume(sound.transform, "Музыка", 0.52f, AudioManager.I.MusicVolume, AudioManager.SetMusicVolume);
            Volume(sound.transform, "Эффекты", 0.06f, AudioManager.I.SfxVolume, AudioManager.SetSfxVolume);
        }

        static void Row(Transform parent, int i, string name, string value)
        {
            float top = 0.96f - i * 0.23f;
            MenuKit.Label(parent, name, 40, Color.white, TextAnchor.MiddleLeft, 0.07f, top - 0.21f, 0.65f, top);
            MenuKit.Label(parent, value, 44, MenuKit.Gold, TextAnchor.MiddleRight, 0.6f, top - 0.21f, 0.93f, top);
        }

        static void Volume(Transform parent, string name, float y, float value, Action<float> set)
        {
            MenuKit.Label(parent, name, 40, Color.white, TextAnchor.MiddleLeft, 0.07f, y + 0.22f, 0.93f, y + 0.40f);
            var slider = UIFactory.MakeSlider(parent, name, MenuKit.Green);
            UIFactory.Place(slider, 0.07f, y + 0.04f, 0.93f, y + 0.18f);
            slider.value = value;
            slider.onValueChanged.AddListener(v => set(v));
        }
    }
}
