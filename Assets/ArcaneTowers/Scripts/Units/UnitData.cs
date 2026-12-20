using UnityEngine;

namespace ArcaneTowers
{
    public enum InteractionMode { AnyOpponent, StructuresOnly }

    [CreateAssetMenu(menuName = "Arcane Towers/Unit")]
    public class UnitData : ScriptableObject
    {
        public string displayName;
        [Min(1)] public int maxHp = 500;
        [Min(0.1f)] public float speed = 2f;
        public GameObject prefab;
        public bool canInteractWithAir;
        [Min(0.1f)] public float detectionRadius = 7f;
        [Min(0.1f)] public float interactionRange = 1.25f;
        [Min(0.1f)] public float interactionInterval = 1f;
        [Min(1)] public int power = 100;
        public virtual bool IsAirborne => false;
        public virtual InteractionMode Mode => InteractionMode.AnyOpponent;
    }

    public static class UnitFactory
    {
        public static void Spawn(UnitData data, Vector3 position, Transform[] route, bool computer = false)
        {
            if (data.IsAirborne) position += Vector3.up * 1.5f;
            var unit = Object.Instantiate(data.prefab, position, Quaternion.identity);
            unit.name = data.displayName;
            var side = unit.GetComponent<UnitSide>();
            if (side == null) side = unit.AddComponent<UnitSide>();
            side.IsComputer = computer;
            side.IsAirborne = data.IsAirborne;
            unit.GetComponent<Health>().SetMaxHp(data.maxHp);
            unit.AddComponent<UnitVisual>();
            var movement = unit.GetComponent<UnitMovement>();
            movement.SetSpeed(data.speed);
            movement.SetInteraction(data.Mode, data.detectionRadius, data.interactionRange,
                data.interactionInterval, data.power, data.canInteractWithAir);
            movement.SetRoute(route);
        }
    }
}
