using UnityEngine;

namespace ArcaneTowers
{
    public static class UnitFactory
    {
        public static void Spawn(UnitData data, Vector3 position, Transform leftRoute, Transform rightRoute, bool computer = false)
        {
            if (data.isFlying) position += Vector3.up * 1.5f;
            var unit = Object.Instantiate(data.prefab, position, Quaternion.identity);
            unit.name = data.displayName;
            var component = unit.GetComponent<Unit>();
            if (component == null) component = unit.AddComponent<Unit>();
            component.Initialize(data);
            var health = unit.GetComponent<Health>();
            health.SetSide(computer ? ArenaSide.B : ArenaSide.A);
            health.SetMaxHp(data.maxHp);
            unit.AddComponent<UnitVisual>();
            var movement = unit.GetComponent<UnitMovement>();
            movement.SetSpeed(data.speed);
            var combat = unit.GetComponent<UnitCombat>();
            if (combat == null) combat = unit.AddComponent<UnitCombat>();
            combat.Initialize(data);
            movement.SetRoutes(leftRoute, rightRoute);
        }
    }
}
