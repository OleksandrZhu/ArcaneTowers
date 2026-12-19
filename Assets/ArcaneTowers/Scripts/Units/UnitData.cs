using UnityEngine;

namespace ArcaneTowers
{
    [CreateAssetMenu(menuName = "Arcane Towers/Unit")]
    public class UnitData : ScriptableObject
    {
        public string displayName;
        [Min(1)] public int maxHp = 500;
        [Min(0.1f)] public float speed = 3f;
        public GameObject prefab;
    }

    public static class UnitFactory
    {
        public static void Spawn(UnitData data, Vector3 position, Transform[] route)
        {
            var unit = Object.Instantiate(data.prefab, position, Quaternion.identity);
            unit.name = data.displayName;
            unit.GetComponent<Health>().SetMaxHp(data.maxHp);
            var movement = unit.GetComponent<UnitMovement>();
            movement.SetSpeed(data.speed);
            movement.SetRoute(route);
        }
    }
}