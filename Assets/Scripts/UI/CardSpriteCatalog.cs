using System.Collections.Generic;
using UnityEngine;
using TurupChaal.Core;

namespace TurupChaal.UI
{
    public sealed class CardSpriteCatalog : MonoBehaviour
    {
        [SerializeField] private Sprite cardBack;

        private readonly Dictionary<int, Sprite> lookup = new Dictionary<int, Sprite>(64);
        private bool loaded;

        public Sprite Back
        {
            get
            {
                EnsureLoaded();
                return cardBack;
            }
        }

        public Sprite Get(Card card)
        {
            EnsureLoaded();
            int key = Key(card.Suit, card.Rank);
            if (lookup.TryGetValue(key, out Sprite sprite))
            {
                return sprite;
            }
            return cardBack;
        }

        private void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;

            for (int s = 0; s < 4; s++)
            {
                Suit suit = (Suit)s;
                for (int rank = 2; rank <= 14; rank++)
                {
                    string path = "Cards/" + suit + "_" + rank;
                    Sprite sprite = Resources.Load<Sprite>(path);
                    if (sprite != null)
                    {
                        lookup[Key(suit, rank)] = sprite;
                    }
                }
            }

            if (cardBack == null)
            {
                cardBack = Resources.Load<Sprite>("Cards/Back");
            }
        }

        private static int Key(Suit suit, int rank)
        {
            return ((int)suit * 100) + rank;
        }
    }
}
