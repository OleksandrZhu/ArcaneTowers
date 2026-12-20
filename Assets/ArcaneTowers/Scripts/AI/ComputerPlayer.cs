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
        [SerializeField, Min(1)] private float interval = 4f;
        private float remaining;

        private void Update()
        {
            if (match == null || match.State != MatchState.Playing) return;
            remaining -= Time.deltaTime;
            if (remaining > 0) return;
            remaining = interval;
            if (cards == null || energy == null) return;
            var available = new System.Collections.Generic.List<int>();
            for (int i = 0; i < CardSystem.HandSize; i++)
            {
                CardData card = cards.GetCard(i);
                if (card != null && card.spell is HealingSpellData && energy.CanSpend(card.cost))
                {
                    foreach (var health in Health.Active)
                    {
                        if (!HealingSpell.IsFriendly(health, ArenaSide.B) || health.CurrentHp <= 0 || health.CurrentHp >= health.MaxHp) continue;
                        Vector3 center = health.transform.position;
                        if (cards.TryPlay(i)) card.spell.Cast(center, true);
                        return;
                    }
                }
                if (card != null && card.unit != null && card.unit.prefab != null && energy.CanSpend(card.cost))
                    available.Add(i);
            }
            if (available.Count == 0) return;
            LaneRoute route = Random.value < 0.5f ? leftRoute : rightRoute;
            if (route == null) return;
            Transform[] points = route.GetWaypoints(ArenaSide.B);
            if (points.Length == 0 || points[0] == null) return;
            int slot = available[Random.Range(0, available.Count)];
            UnitData unit = cards.GetCard(slot).unit;
            if (!cards.TryPlay(slot)) return;
            UnitFactory.Spawn(unit, points[0].position + Vector3.up,
                route, true);
        }
    }
}
