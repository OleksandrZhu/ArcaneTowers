using UnityEngine;

namespace ArcaneTowers
{
    public static class UnitFactory
    {
        public static void Spawn(UnitData data, Vector3 position, PlacementZone zone, bool computer = false)
        {
            if (data.isFlying) position += Vector3.up * 1.5f;
            var unit = Object.Instantiate(data.prefab, position, Quaternion.identity);
            UnitCollisionLayers.Assign(unit, UnitCollisionLayers.GetLayer(data.isFlying));
            unit.name = data.displayName;
            var component = GetRequiredComponent<Unit>(unit, data);
            component.Initialize(data);
            var health = unit.GetComponent<Health>();
            health.SetSide(computer ? ArenaSide.B : ArenaSide.A);
            health.SetMaxHp(data.maxHp);
            GetRequiredComponent<UnitVisual>(unit, data);
            var movement = unit.GetComponent<UnitMovement>();
            movement.SetSpeed(data.speed);
            var combat = GetRequiredComponent<UnitCombat>(unit, data);
            combat.Initialize(data);
            if (health.TryGetColliderBounds(out Bounds bounds))
                unit.transform.position = FindSpawnPosition(data, position, zone, health, bounds);
            movement.SetArena(zone);
            movement.SetRoute(zone.Route, health.Side);
        }

        private static T GetRequiredComponent<T>(GameObject unit, UnitData data) where T : Component
        {
            T component = unit.GetComponent<T>();
            if (component == null)
                throw new System.InvalidOperationException(
                    $"Unit prefab '{data.displayName}' is missing required component {typeof(T).Name}.");
            return component;
        }

        private static Vector3 FindSpawnPosition(UnitData data, Vector3 origin, PlacementZone zone,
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

            // Search outward in rings, keeping the entire footprint inside the placement zone.
            for (float radius = step; radius <= reach + step; radius += step)
            {
                int samples = Mathf.Max(1, Mathf.CeilToInt(2f * Mathf.PI * radius / step));
                for (int i = 0; i < samples; i++)
                {
                    float angle = 2f * Mathf.PI * i / samples;
                    Vector3 candidate = origin + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                    Vector3 center = unitBounds.center + candidate - origin;
                    Vector3 extents = unitBounds.extents;
                    if (!zone.Contains(self.Side, center + new Vector3(extents.x, 0f, extents.z), false) ||
                        !zone.Contains(self.Side, center + new Vector3(extents.x, 0f, -extents.z), false) ||
                        !zone.Contains(self.Side, center + new Vector3(-extents.x, 0f, extents.z), false) ||
                        !zone.Contains(self.Side, center - new Vector3(extents.x, 0f, extents.z), false)) continue;
                    float overlap = SpawnOverlap(candidate, origin, unitBounds, self, data.isFlying, clearance);
                    if (overlap <= 0f) return candidate;
                    if (overlap < bestOverlap)
                    {
                        best = candidate;
                        bestOverlap = overlap;
                    }
                }
            }
            // A completely crowded zone still receives the unit. Units have no collision impulses.
            return best;
        }

        private static float SpawnOverlap(Vector3 position, Vector3 origin, Bounds bounds, Health self,
            bool flying, float clearance)
        {
            Vector3 center = bounds.center + position - origin;
            float overlap = 0f;
            foreach (Health other in Health.Active)
            {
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

