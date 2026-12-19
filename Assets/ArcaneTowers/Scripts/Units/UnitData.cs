using UnityEngine;

namespace ArcaneTowers
{
    [CreateAssetMenu(menuName = "Arcane Towers/Unit")]
    public class UnitData : ScriptableObject
    {
        public string displayName;
        [Min(1)] public int maxHp = 500;
        [Min(0.1f)] public float speed = 2f;
        public GameObject prefab;
        public bool canInteractWithAir;
        public virtual bool IsAirborne => false;
    }

    public static class UnitFactory
    {
        public static void Spawn(UnitData data, Vector3 position, Transform[] route, bool computer = false)
        {
            if (data.IsAirborne) position += Vector3.up * 1.5f;
            var unit = Object.Instantiate(data.prefab, position, Quaternion.identity);
            unit.name = data.displayName;
            unit.AddComponent<UnitSide>().IsComputer = computer;
            unit.GetComponent<Health>().SetMaxHp(data.maxHp);
            unit.AddComponent<UnitVisual>();
            var movement = unit.GetComponent<UnitMovement>();
            movement.SetSpeed(data.speed);
            movement.SetRoute(route);
        }
    }
}