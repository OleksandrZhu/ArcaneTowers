using UnityEngine;

namespace ArcaneTowers
{
    public static class UnitFactory
    {
        public static void Spawn(UnitData data, Vector3 position, PlacementZone zone, ArenaSide side)
        {
            if (data.isFlying) position += Vector3.up * data.flyingSpawnOffset;
            GameObject unit = Object.Instantiate(data.prefab, position, Quaternion.identity);
            UnitCollisionLayers.Assign(unit, UnitCollisionLayers.GetLayer(data.isFlying));
            unit.name = data.displayName;
            Unit component = GetRequiredComponent<Unit>(unit, data);
            component.Initialize(data);
            Health health = GetRequiredComponent<Health>(unit, data);
            health.SetSide(side);
            health.SetMaxHp(data.maxHp);
            GetRequiredComponent<UnitVisual>(unit, data);
            UnitMovement movement = GetRequiredComponent<UnitMovement>(unit, data);
            movement.SetSpeed(data.speed);
            GetRequiredComponent<UnitCombat>(unit, data).Initialize(data);
            if (health.TryGetColliderBounds(out Bounds bounds))
                unit.transform.position = SpawnPlacer.FindPosition(data, position, zone, health, bounds);
            movement.SetArena(zone);
            movement.SetRoute(zone != null ? zone.Route : null, health.Side);
        }

        private static T GetRequiredComponent<T>(GameObject unit, UnitData data) where T : Component
        {
            T component = unit.GetComponent<T>();
            if (component == null)
                throw new System.InvalidOperationException(
                    $"Unit prefab '{data.displayName}' is missing required component {typeof(T).Name}.");
            return component;
        }
    }
}
