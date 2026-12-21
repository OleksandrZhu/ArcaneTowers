using UnityEngine;
using System;

namespace ArcaneTowers
{
    public enum PlayResult { Ok, NotEnoughEnergy, InvalidZone, MatchNotRunning }

    public class CardPlayService : MonoBehaviour
    {
        public event Action<ArenaSide, CardData> CardPlayed;
        [SerializeField] private GameManager match;
        [SerializeField] private CardSystem playerCards;
        [SerializeField] private CardSystem computerCards;
        [SerializeField] private PlacementZone[] zones;

        public PlacementZone GetZone(int index) =>
            zones != null && index >= 0 && index < zones.Length ? zones[index] : null;

        public int ZoneCount => zones != null ? zones.Length : 0;

        public PlayResult TryPlay(ArenaSide side, int slot, Vector3 worldPos)
        {
            if (match == null || match.State != MatchState.Playing) return PlayResult.MatchNotRunning;
            CardSystem cards = side == ArenaSide.A ? playerCards : side == ArenaSide.B ? computerCards : null;
            CardData card = cards != null ? cards.GetCard(slot) : null;
            if (card == null || (card.spell == null && (card.unit == null || card.unit.prefab == null)))
                return PlayResult.InvalidZone;
            if (cards.Energy == null || !cards.Energy.CanSpend(card.cost)) return PlayResult.NotEnoughEnergy;
            if (zones == null) return PlayResult.InvalidZone;

            bool spell = card.spell != null;
            PlacementZone zone = null;
            foreach (PlacementZone candidate in zones)
            {
                if (candidate == null || !candidate.Contains(side, worldPos, spell)) continue;
                if (!spell && candidate.Route == null) continue;
                zone = candidate;
                break;
            }
            if (zone == null) return PlayResult.InvalidZone;

            if (!cards.Energy.TrySpend(card.cost)) return PlayResult.NotEnoughEnergy;
            if (spell)
                card.spell.Cast(worldPos, side == ArenaSide.B);
            else
                UnitFactory.Spawn(card.unit, zone.UnitPosition(side, worldPos), zone, side == ArenaSide.B);
            cards.Rotate(slot);
            CardPlayed?.Invoke(side, card);
            return PlayResult.Ok;
        }
    }
}
