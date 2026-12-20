using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    public class AIController : MonoBehaviour
    {
        [SerializeField] private CardSystem cards;
        [SerializeField] private EnergySystem energy;
        [SerializeField] private GameManager match;
        [SerializeField] private LaneRoute leftRoute;
        [SerializeField] private LaneRoute rightRoute;
        [SerializeField] private CardPlayService service;
        [SerializeField] private UnitData golem;
        [SerializeField, Min(0.1f)] private float minInterval = 2f;
        [SerializeField, Min(0.1f)] private float maxInterval = 4f;
        [SerializeField, Min(0.1f)] private float defenseRadius = 8f;
        [SerializeField, Range(0f, 1f)] private float defenseThreshold = 0.2f;
        [SerializeField, Min(1f)] private float maxThreat = 3f;
        [SerializeField, Range(0f, 1f)] private float defensePositionBlend = 0.5f;
        [SerializeField, Range(0f, 1f)] private float attackPositionInset = 0.15f;
        [SerializeField, Min(1)] private int minimumHealing = 250;
        [SerializeField, Min(0f)] private float unitWeight = 1f;
        [SerializeField, Min(0f)] private float defenseWeight = 3f;
        [SerializeField, Min(0f)] private float pressureWeight = 2f;
        [SerializeField, Min(0f)] private float golemPressureWeight = 0.7f;
        [SerializeField, Min(0f)] private float waitWeight = 3f;
        [SerializeField, Min(0f)] private float healingWeight = 3f;
        [SerializeField, Min(0f)] private float costWeight = 0.5f;
        [SerializeField, Min(1)] private int preferredCost = 4;
        [SerializeField, Range(0f, 0.1f)] private float scoreRandomness = 0.1f;
        [SerializeField] private bool debugLog;

        private readonly List<Vector3> healingPositions = new List<Vector3>();
        private float remaining;

        public LaneRoute LeftRoute => leftRoute;
        public LaneRoute RightRoute => rightRoute;

        private void Update()
        {
            if (match == null || match.State != MatchState.Playing) return;
            remaining -= Time.deltaTime;
            if (remaining > 0f) return;
            remaining = Random.Range(minInterval, Mathf.Max(minInterval, maxInterval));
            if (cards == null || energy == null || service == null) return;

            int bestSlot = -1;
            Vector3 bestPosition = default;
            float bestScore = 0f;
            bool wait = false;
            string bestAction = "none";
            float greatestThreat = 0f;
            var laneReport = debugLog ? new System.Text.StringBuilder() : null;
            for (int zoneIndex = 0; zoneIndex < service.ZoneCount; zoneIndex++)
            {
                PlacementZone zone = service.GetZone(zoneIndex);
                if (zone == null || zone.Route == null) continue;
                float threat = Threat(zone.Route);
                greatestThreat = Mathf.Max(greatestThreat, threat);
                if (debugLog) laneReport.Append($" {zone.Route.name}={threat:F2}");
            }
            bool underAttack = greatestThreat > defenseThreshold;

            for (int slot = 0; slot < CardSystem.HandSize; slot++)
            {
                CardData card = cards.GetCard(slot);
                if (card == null) continue;
                if (!energy.CanSpend(card.cost))
                {
                    if (greatestThreat <= defenseThreshold && golem != null && card.unit == golem &&
                        card.cost <= energy.Capacity && card.cost > 0)
                    {
                        float score = Vary(waitWeight * energy.Current / card.cost - defenseWeight * greatestThreat);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestSlot = slot;
                            wait = true;
                            bestAction = "wait for golem";
                        }
                    }
                    continue;
                }

                for (int zoneIndex = 0; zoneIndex < service.ZoneCount; zoneIndex++)
                {
                    PlacementZone zone = service.GetZone(zoneIndex);
                    if (zone == null || zone.Route == null) continue;
                    float score;
                    Vector3 position;
                    string action;
                    if (card.spell is HealingSpellData healing)
                    {
                        if (!TryHealingPosition(zone, healing, out position, out float amount)) continue;
                        if (amount < minimumHealing) continue;
                        score = healingWeight * amount / minimumHealing;
                        action = "heal";
                    }
                    else if (card.spell == null && card.unit != null && card.unit.prefab != null)
                    {
                        float threat = Threat(zone.Route);
                        bool isGolem = golem != null && card.unit == golem;
                        score = unitWeight;
                        if (underAttack)
                        {
                            if (isGolem || threat <= defenseThreshold) continue;
                            float targetThreat = Threat(zone.Route, card.unit.targets);
                            if (targetThreat <= 0f) continue;
                            score += defenseWeight * targetThreat;
                            action = "defend";
                        }
                        else
                        {
                            score += pressureWeight * Weakness(zone.Route);
                            if (isGolem) score += golemPressureWeight;
                            action = "pressure";
                        }
                        float costDifference = Mathf.Abs(card.cost - preferredCost) / (float)energy.Capacity;
                        score = Mathf.Max(0f, score - costWeight * costDifference);
                        position = UnitSpawnPosition(zone, underAttack, card.unit.targets);
                    }
                    else continue;

                    score = Vary(score);
                    if (score <= bestScore) continue;
                    bestScore = score;
                    bestSlot = slot;
                    bestPosition = position;
                    wait = false;
                    bestAction = action;
                }
            }

            if (debugLog)
            {
                string cardName = bestSlot >= 0 ? cards.GetCard(bestSlot).displayName : "none";
                Debug.Log($"AI: {bestAction}, card={cardName}, score={bestScore:F2}, greatestThreat={greatestThreat:F2}, lanes:{laneReport}", this);
            }
            if (bestSlot < 0) return;
            if (!wait) service.TryPlay(ArenaSide.B, bestSlot, bestPosition);
        }

        private float Vary(float score) => score * Random.Range(1f - scoreRandomness, 1f + scoreRandomness);

        private static Health DefenseStructure(LaneRoute route)
        {
            if (route == null) return null;
            Health tower = route.GetEnemyTower(ArenaSide.A);
            return tower != null && !tower.IsDead ? tower : route.GetEnemyFortress(ArenaSide.A);
        }

        private float Threat(LaneRoute route, TargetMask targets = TargetMask.GroundUnits | TargetMask.AirUnits)
        {
            return Threat(route, targets, out _);
        }

        private float Threat(LaneRoute route, TargetMask targets, out Health nearest)
        {
            nearest = null;
            Health tower = DefenseStructure(route);
            if (tower == null || tower.IsDead) return 0f;
            float nearestDistance = float.PositiveInfinity;
            float threat = 0f;
            foreach (Health health in Health.Active)
            {
                if (health.Side != ArenaSide.A || health.Unit == null || health.IsDead) continue;
                TargetMask type = health.Unit.IsFlying ? TargetMask.AirUnits : TargetMask.GroundUnits;
                if ((targets & type) == 0) continue;
                float distance = Vector3.Distance(health.transform.position, tower.transform.position);
                if (distance >= defenseRadius) continue;
                threat += 1f - distance / defenseRadius;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = health;
                }
            }
            return Mathf.Min(threat, maxThreat);
        }

        private Vector3 UnitSpawnPosition(PlacementZone zone, bool defend, TargetMask targets)
        {
            if (defend && Threat(zone.Route, targets, out Health nearest) > 0f && nearest != null)
            {
                Health tower = DefenseStructure(zone.Route);
                Vector3 position = Vector3.Lerp(tower.transform.position, nearest.transform.position, defensePositionBlend);
                return zone.UnitPosition(ArenaSide.B, position);
            }

            Bounds bounds = zone.GetBounds(ArenaSide.B, false);
            Vector3 front = bounds.center;
            front.z = Mathf.Lerp(bounds.min.z, bounds.max.z, attackPositionInset);
            return zone.UnitPosition(ArenaSide.B, zone.transform.TransformPoint(front));
        }

        private static float Weakness(LaneRoute route)
        {
            Health tower = route.GetEnemyTower(ArenaSide.B);
            return tower == null || tower.IsDead ? 0f : 1f - (float)tower.CurrentHp / tower.MaxHp;
        }

        private bool TryHealingPosition(PlacementZone zone, HealingSpellData spell, out Vector3 position, out float amount)
        {
            position = default;
            amount = 0f;
            healingPositions.Clear();
            foreach (Health health in Health.Active)
            {
                if (!HealingSpell.IsFriendly(health, ArenaSide.B) || health.IsDead || health.CurrentHp >= health.MaxHp) continue;
                healingPositions.Add(health.transform.position);
            }

            for (int i = 0; i < healingPositions.Count; i++)
            {
                ConsiderHealingPosition(zone, spell, healingPositions[i], ref position, ref amount);
                for (int j = i + 1; j < healingPositions.Count; j++)
                    ConsiderHealingPosition(zone, spell, (healingPositions[i] + healingPositions[j]) * 0.5f, ref position, ref amount);
            }
            return amount > 0f;
        }

        private static void ConsiderHealingPosition(PlacementZone zone, HealingSpellData spell, Vector3 candidate,
            ref Vector3 position, ref float amount)
        {
            if (!zone.Contains(ArenaSide.B, candidate, true)) return;
            float healing = 0f;
            foreach (Health health in Health.Active)
            {
                if (!HealingSpell.IsFriendly(health, ArenaSide.B) || health.IsDead) continue;
                if (Vector3.Distance(health.transform.position, candidate) <= spell.radius)
                    healing += Mathf.Min(spell.amount, health.MaxHp - health.CurrentHp);
            }
            if (healing <= amount) return;
            amount = healing;
            position = candidate;
        }
    }
}
