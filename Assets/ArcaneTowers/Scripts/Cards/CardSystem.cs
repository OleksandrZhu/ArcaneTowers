using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    public class CardSystem : MonoBehaviour
    {
        [SerializeField] private EnergySystem energy;
        [SerializeField] private CardData[] deck = new CardData[6];
        private readonly List<CardData> cycle = new List<CardData>();
        public const int HandSize = 4;
        public event Action Changed;

        private void Awake()
        {
            if (deck.Length != 6 || Array.Exists(deck, card => card == null))
            {
                Debug.LogError("Deck requires six cards.", this);
                return;
            }
            cycle.AddRange(deck);
        }

        public CardData GetCard(int slot) =>
            slot >= 0 && slot < HandSize && slot < cycle.Count ? cycle[slot] : null;

        public bool TryPlay(int slot)
        {
            CardData card = GetCard(slot);
            if (card == null || energy == null || !energy.TrySpend(card.cost)) return false;
            cycle.RemoveAt(slot);
            cycle.Add(card);
            Changed?.Invoke();
            return true;
        }
    }
}
