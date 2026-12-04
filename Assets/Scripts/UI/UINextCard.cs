using UnityEngine;
using UnityEngine.UI;
using TrashRoyale.Core;

namespace TrashRoyale.UI
{
    /// <summary>Small preview of the card that will be dealt next.</summary>
    public class UINextCard : MonoBehaviour
    {
        Image _art;
        CardData _card;

        public static UINextCard Build(Transform parent, float xMin, float yMin, float xMax, float yMax)
        {
            var img = new GameObject("NextCard").AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.enabled = false;
            UIFactory.Place(img, xMin, yMin, xMax, yMax);
            var next = img.gameObject.AddComponent<UINextCard>();
            next._art = img;
            return next;
        }

        public void SetCard(CardData card)
        {
            if (card == _card) return;
            _card = card;
            var sprite = card != null ? CardArtCache.Get(card.id) : null;
            _art.sprite = sprite;
            _art.enabled = sprite != null;
        }
    }
}
