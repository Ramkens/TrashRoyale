using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TrashRoyale.UI;

namespace TrashRoyale.Menu
{
    /// <summary>Short fade from black after every scene change.</summary>
    public class ScreenFade : MonoBehaviour
    {
        static ScreenFade _instance;
        CanvasGroup _group;

        public static void Boot()
        {
            if (_instance != null) return;
            var go = new GameObject("ScreenFade");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var img = UIFactory.MakePanel(go.transform, "Black", Color.black);
            img.raycastTarget = false;
            UIFactory.Place(img, 0f, 0f, 1f, 1f);
            _instance = go.AddComponent<ScreenFade>();
            _instance._group = go.AddComponent<CanvasGroup>();
            _instance._group.blocksRaycasts = false;
            SceneManager.sceneLoaded += (s, m) => _instance._group.alpha = 1f;
        }

        void Update()
        {
            if (_group.alpha > 0f) _group.alpha -= Time.unscaledDeltaTime * 3f;
        }
    }
}
