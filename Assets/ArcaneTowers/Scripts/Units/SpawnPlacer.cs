using UnityEngine;

namespace ArcaneTowers
{
    public static class SpawnPlacer
    {
        public static Vector3 FindPosition(UnitData data, Vector3 origin, PlacementZone zone,
            Health self, Bounds unitBounds)
        {
            if (zone == null) return origin;
            float clearance = data.spawnClearance;
            float step = (Mathf.Max(unitBounds.size.x, unitBounds.size.z) + clearance) * 0.5f;
            if (step <= 0f) return origin;
            Bounds zoneBounds = zone.GetBounds(self.Side, false);
            float reach = zone.transform.TransformVector(zoneBounds.size).magnitude;
            Vector3 best = origin;
            float bestOverlap = SpawnOverlap(origin, origin, unitBounds, self, data.isFlying, clearance);
            if (bestOverlap <= 0f) return origin;
            for (float radius = step; radius <= reach + step; radius += step)
            {
                int samples = Mathf.Max(1, Mathf.CeilToInt(2f * Mathf.PI * radius / step));
                for (int i = 0; i < samples; i++)
                {
                    float angle = 2f * Mathf.PI * i / samples;
                    Vector3 candidate = origin + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                    Vector3 center = unitBounds.center + candidate - origin;
                    Vector3 extents = unitBounds.extents;
                    if (!InsideZone(zone, self.Side, center, extents)) continue;
                    float overlap = SpawnOverlap(candidate, origin, unitBounds, self, data.isFlying, clearance);
                    if (overlap <= 0f) return candidate;
                    if (overlap < bestOverlap)
                    {
                        best = candidate;
                        bestOverlap = overlap;
                    }
                }
            }
            return best;
        }

        private static bool InsideZone(PlacementZone zone, ArenaSide side, Vector3 center, Vector3 extents)
        {
            return zone.Contains(side, center + new Vector3(extents.x, 0f, extents.z), false) &&
                zone.Contains(side, center + new Vector3(extents.x, 0f, -extents.z), false) &&
                zone.Contains(side, center + new Vector3(-extents.x, 0f, extents.z), false) &&
                zone.Contains(side, center - new Vector3(extents.x, 0f, extents.z), false);
        }

        private static float SpawnOverlap(Vector3 position, Vector3 origin, Bounds bounds,
            Health self, bool flying, float clearance)
        {
            Vector3 center = bounds.center + position - origin;
            float overlap = 0f;
            var active = Health.Active;
            for (int i = 0; i < active.Count; i++)
            {
                Health other = active[i];
                if (other == null || other == self || other.CurrentHp <= 0) continue;
                if (other.Unit != null && other.Unit.IsFlying != flying) continue;
                if (!other.TryGetColliderBounds(out Bounds otherBounds)) continue;
                float x = Mathf.Min(center.x + bounds.extents.x + clearance, otherBounds.max.x) -
                    Mathf.Max(center.x - bounds.extents.x - clearance, otherBounds.min.x);
                float z = Mathf.Min(center.z + bounds.extents.z + clearance, otherBounds.max.z) -
                    Mathf.Max(center.z - bounds.extents.z - clearance, otherBounds.min.z);
                if (x > 0f && z > 0f) overlap += x * z;
            }
            return overlap;
        }
    }
}
