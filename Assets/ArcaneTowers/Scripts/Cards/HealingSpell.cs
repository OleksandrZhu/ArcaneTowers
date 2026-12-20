using UnityEngine;

namespace ArcaneTowers
{
    public static class HealingSpell
    {
        public static bool IsFriendly(Health health, ArenaSide side)
        {
            return side != ArenaSide.None && health.Side == side;
        }

        public static void Apply(Vector3 center, float radius, int amount, bool computer)
        {
            MatchEffect.Ring(center, new Color(.35f, 1f, .65f), radius, "Restore");
            ArenaSide side = computer ? ArenaSide.B : ArenaSide.A;
            foreach (var health in Health.Active)
            {
                if (!IsFriendly(health, side) || health.CurrentHp <= 0) continue;
                if (Vector3.Distance(health.transform.position, center) <= radius)
                    health.Heal(amount);
            }
        }
    }
}
