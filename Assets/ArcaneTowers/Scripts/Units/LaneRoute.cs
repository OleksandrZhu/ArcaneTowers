using UnityEngine;

namespace ArcaneTowers
{
    public class LaneRoute : MonoBehaviour
    {
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private Health towerA;
        [SerializeField] private Health towerB;
        [SerializeField] private Health fortressA;
        [SerializeField] private Health fortressB;

        public Transform[] GetWaypoints(ArenaSide side)
        {
            if (waypoints == null || side == ArenaSide.None) return System.Array.Empty<Transform>();
            var points = new Transform[waypoints.Length];
            for (int i = 0; i < points.Length; i++)
                points[i] = waypoints[side == ArenaSide.B ? points.Length - 1 - i : i];
            return points;
        }

        public Health GetEnemyTower(ArenaSide side) =>
            side == ArenaSide.A ? towerB : side == ArenaSide.B ? towerA : null;

        public Health GetEnemyFortress(ArenaSide side) =>
            side == ArenaSide.A ? fortressB : side == ArenaSide.B ? fortressA : null;
    }
}
