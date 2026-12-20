using System;
using UnityEngine;

namespace ArcaneTowers
{
    public class CardSystem : MonoBehaviour
    {
        [SerializeField] private EnergySystem energy;
        [SerializeField] private CardData[] deck = new CardData[6];
        [SerializeField] private bool shuffleOnStart = true;
        private readonly CardData[] hand = new CardData[HandSize];
        private readonly CardData[] queue = new CardData[QueueSize];
        public const int HandSize = 4;
        public const int QueueSize = 2;
        public EnergySystem Energy => energy;
        public event Action Changed;

        private void Awake()
        {
            if (deck == null || deck.Length != HandSize + QueueSize || Array.Exists(deck, card => card == null))
            {
                Debug.LogError("Deck requires six cards.", this);
                return;
            }
            var startingDeck = (CardData[])deck.Clone();
            if (shuffleOnStart)
            {
                for (int i = startingDeck.Length - 1; i > 0; i--)
                {
                    int index = UnityEngine.Random.Range(0, i + 1);
                    (startingDeck[i], startingDeck[index]) = (startingDeck[index], startingDeck[i]);
                }
            }

            Array.Copy(startingDeck, hand, HandSize);
            Array.Copy(startingDeck, HandSize, queue, 0, QueueSize);
        }

        public CardData GetCard(int slot) => slot >= 0 && slot < HandSize ? hand[slot] : null;

        public CardData PeekQueue(int index) => index >= 0 && index < QueueSize ? queue[index] : null;

        internal void Rotate(int slot)
        {
            CardData played = hand[slot];
            hand[slot] = queue[0];
            for (int i = 0; i < QueueSize - 1; i++) queue[i] = queue[i + 1];
            queue[QueueSize - 1] = played;
            Changed?.Invoke();
        }
    }
}
