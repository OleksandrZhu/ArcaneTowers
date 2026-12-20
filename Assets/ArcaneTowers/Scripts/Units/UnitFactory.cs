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
            var side = unit.GetComponent<UnitSide>();
            if (side == null) side = unit.AddComponent<UnitSide>();
            side.IsComputer = computer;
            side.IsAirborne = data.isFlying;
            unit.GetComponent<Health>().SetMaxHp(data.maxHp);
            unit.AddComponent<UnitVisual>();
            var movement = unit.GetComponent<UnitMovement>();
            movement.SetSpeed(data.speed);
            movement.SetAttack(data.targets, data.detectionRadius, data.attackRange,
                data.attackInterval, data.attackDamage);
            movement.SetRoutes(leftRoute, rightRoute, computer);
        }
    }
}
