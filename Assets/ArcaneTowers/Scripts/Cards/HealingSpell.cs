using UnityEngine;

namespace ArcaneTowers
{
    public static class HealingSpell
    {
        public static bool IsFriendly(Health health, bool computer)
        {
            var side = health.GetComponent<UnitSide>();
            return side != null ? side.IsComputer == computer : (health.transform.position.z > 0) == computer;
        }

        public static void Apply(Vector3 center, float radius, int amount, bool computer)
        {
            MatchEffect.Ring(center, new Color(.35f, 1f, .65f), radius, "Restore");
            foreach (var health in Object.FindObjectsByType<Health>())
            {
                if (!IsFriendly(health, computer) || health.CurrentHp <= 0) continue;
                if (Vector3.Distance(health.transform.position, center) <= radius)
                    health.SetHp(health.CurrentHp + amount);
            }
        }
    }
}