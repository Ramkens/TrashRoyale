using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TrashRoyale.Audio;
using TrashRoyale.Bootstrap;
using TrashRoyale.Persistence;
using TrashRoyale.UI;

namespace TrashRoyale.Menu
{
    /// <summary>"Searching for an opponent" screen. The opponent is a bot from BotLadder.</summary>
    public class MatchmakingOverlay : MonoBehaviour
    {
        PlayerProfile _profile;

        public static void Open(Transform canvas, PlayerProfile profile)
        {
            var bg = UIFactory.MakePanel(canvas, "Matchmaking", new Color(0.05f, 0.07f, 0.17f, 0.98f));
            UIFactory.Place(bg, 0f, 0f, 1f, 1f);
            var self = bg.gameObject.AddComponent<MatchmakingOverlay>();
            self._profile = profile;
            self.StartCoroutine(self.Search());
        }

        IEnumerator Search()
        {
            var title = MenuKit.Label(transform, "Поиск соперника...", 60, Color.white, TextAnchor.MiddleCenter, 0.05f, 0.68f, 0.95f, 0.76f);

            var spinner = UIFactory.MakePanel(transform, "Spinner", MenuKit.Gold);
            spinner.sprite = Ring();
            var rt = spinner.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.52f);
            rt.sizeDelta = new Vector2(260, 260);
            spinner.gameObject.AddComponent<Spin>();

            var timer = MenuKit.Label(transform, "0:00", 54, MenuKit.Gold, TextAnchor.MiddleCenter, 0.3f, 0.49f, 0.7f, 0.55f);
            var cancel = MenuKit.Button(transform, "ОТМЕНА", MenuKit.Red, MenuKit.RedEdge, 0.28f, 0.16f, 0.72f, 0.25f,
                () => { StopAllCoroutines(); Destroy(gameObject); });

            float wait = Random.Range(2.5f, 5f);
            int lastSecond = -1;
            for (float t = 0f; t < wait; t += Time.unscaledDeltaTime)
            {
                int second = (int)t;
                if (second != lastSecond)
                {
                    lastSecond = second;
                    timer.text = "0:" + second.ToString("00");
                    AudioManager.PlaySfx("search_tick");
                }
                yield return null;
            }

            var bot = BotLadder.PickFor(_profile.trophies);
            spinner.gameObject.SetActive(false);
            timer.gameObject.SetActive(false);
            cancel.transform.parent.gameObject.SetActive(false);
            title.text = "Соперник найден!";
            AudioManager.PlaySfx("match_found");

            var top = Banner(bot.name, bot.trophies + " кубков", MenuKit.Red, 0.56f);
            MenuKit.Label(transform, "VS", 130, MenuKit.Gold, TextAnchor.MiddleCenter, 0.3f, 0.43f, 0.7f, 0.54f)
                .gameObject.AddComponent<Pulse>().Amount = 0.1f;
            var bottom = Banner(_profile.playerName, _profile.trophies + " кубков", MenuKit.Blue, 0.31f);

            for (float t = 0f; t < 1.8f; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.35f), 3f);
                top.anchoredPosition = new Vector2((1f - k) * 1200f, 0f);
                bottom.anchoredPosition = new Vector2((k - 1f) * 1200f, 0f);
                yield return null;
            }

            BattleLauncher.Pending = new BattleLauncher.Request
            {
                ranked = true,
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

        RectTransform Banner(string name, string sub, Color color, float y)
        {
            var box = UIFactory.MakeBox(transform, "Banner", color, 0.1f, y, 0.9f, y + 0.11f);
            MenuKit.Label(box.transform, name, 52, Color.white, TextAnchor.MiddleCenter, 0.04f, 0.42f, 0.96f, 0.92f);
            MenuKit.Label(box.transform, sub, 32, MenuKit.Gold, TextAnchor.MiddleCenter, 0.04f, 0.08f, 0.96f, 0.4f);
            return box.rectTransform;
        }

        static Sprite Ring()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - size / 2f + 0.5f, dy = y - size / 2f + 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(62f - d) * Mathf.Clamp01(d - 50f);
                    a *= (Mathf.Atan2(dy, dx) + Mathf.PI) / (2f * Mathf.PI); // fading tail
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
