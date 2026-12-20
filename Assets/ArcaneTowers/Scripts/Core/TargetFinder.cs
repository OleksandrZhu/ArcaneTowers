using System;
using UnityEngine;

namespace ArcaneTowers
{
    public static class TargetFinder
    {
        public static Health FindClosest(Health self, Vector3 origin, float radius, TargetMask mask)
            => FindClosest(self, origin, radius, mask, null);

        internal static Health FindClosest(Health self, Vector3 origin, float radius, TargetMask mask,
            Func<Health, bool> filter)
        {
            if (self == null || self.Side == ArenaSide.None || radius < 0) return null;
            Health closest = null;
            float best = radius * radius;
            foreach (Health candidate in Health.Active)
            {
                if (candidate == null || candidate == self || candidate.CurrentHp <= 0 ||
                    candidate.Side == ArenaSide.None || candidate.Side == self.Side) continue;
                TargetMask category = candidate.IsStructure ? TargetMask.Buildings :
                    candidate.Unit == null ? TargetMask.None :
                    candidate.Unit.IsFlying ? TargetMask.AirUnits : TargetMask.GroundUnits;
                if ((mask & category) == TargetMask.None || (filter != null && !filter(candidate))) continue;
                Vector3 offset = candidate.InteractionPoint(origin) - origin;
                offset.y = 0;
                float distance = offset.sqrMagnitude;
                if (distance > best || (closest != null && distance >= best)) continue;
                best = distance;
                closest = candidate;
            }
            return closest;
        }
    }
}
