using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    public class ComputerPlayer : MonoBehaviour
    {
        [SerializeField] private CardSystem cards;
        [SerializeField] private EnergySystem energy;
        [SerializeField] private GameManager match;
        [SerializeField] private LaneRoute leftRoute;
        [SerializeField] private LaneRoute rightRoute;
        [SerializeField] private CardPlayService service;
        [SerializeField, Min(1)] private float interval = 4f;
        private float remaining;

        public LaneRoute LeftRoute => leftRoute;
        public LaneRoute RightRoute => rightRoute;

        private void Update()
        {
            if (match == null || match.State != MatchState.Playing) return;
            remaining -= Time.deltaTime;
            if (remaining > 0) return;
            remaining = interval;
            if (cards == null || energy == null || service == null) return;
            var available = new List<int>();
            for (int i = 0; i < CardSystem.HandSize; i++)
            {
                CardData card = cards.GetCard(i);
                if (card != null && card.spell is HealingSpellData && energy.CanSpend(card.cost))
                {
                    foreach (var health in Health.Active)
                    {
                        if (!HealingSpell.IsFriendly(health, ArenaSide.B) || health.CurrentHp <= 0 || health.CurrentHp >= health.MaxHp) continue;
                        service.TryPlay(ArenaSide.B, i, health.transform.position);
                        return;
                    }
                }
                if (card != null && card.unit != null && card.unit.prefab != null && energy.CanSpend(card.cost))
                    available.Add(i);
            }
            if (available.Count == 0 || service.ZoneCount == 0) return;
            PlacementZone zone = service.GetZone(Random.Range(0, service.ZoneCount));
            if (zone == null) return;
            service.TryPlay(ArenaSide.B, available[Random.Range(0, available.Count)], zone.RandomUnitPosition(ArenaSide.B));
        }
    }
}
