using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    public class LaneRoute : MonoBehaviour
    {
        private static readonly List<LaneRoute> active = new List<LaneRoute>();
        public static IReadOnlyList<LaneRoute> Active => active;

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        [SerializeField] private Transform[] waypoints;
        [SerializeField] private Health towerA;
        [SerializeField] private Health towerB;
        [SerializeField] private Health fortressA;
        [SerializeField] private Health fortressB;

        public float GetBridgeX()
        {
            if (waypoints != null)
            {
                for (int i = 0; i + 1 < waypoints.Length; i++)
                {
                    Transform a = waypoints[i];
                    Transform b = waypoints[i + 1];
                    if (a == null || b == null) continue;
                    float az = a.position.z;
                    float bz = b.position.z;
                    if (az == bz || (az > 0 && bz > 0) || (az < 0 && bz < 0)) continue;
                    return Mathf.Lerp(a.position.x, b.position.x, -az / (bz - az));
                }
            }
            return transform.position.x;
        }

        public Transform[] GetWaypoints(ArenaSide side)
        {
            if (waypoints == null || side == ArenaSide.None) return System.Array.Empty<Transform>();
            var points = new Transform[waypoints.Length];
            for (int i = 0; i < points.Length; i++)
                points[i] = waypoints[side == ArenaSide.B ? points.Length - 1 - i : i];
            return points;
        }

        public static int FindForwardWaypoint(Transform[] points, Vector3 position, ArenaSide side, float tolerance)
        {
            if (points == null || side == ArenaSide.None) return points != null ? points.Length : 0;
            float forward = side == ArenaSide.B ? -1f : 1f;
            int bestIndex = points.Length;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] == null) continue;
                Vector3 offset = points[i].position - position;
                if (offset.z * forward <= tolerance) continue;
                offset.y = 0f;
                if (offset.sqrMagnitude >= bestDistance) continue;
                bestDistance = offset.sqrMagnitude;
                bestIndex = i;
            }
            return bestIndex;
        }

        public Health GetEnemyTower(ArenaSide side) =>
            side == ArenaSide.A ? towerB : side == ArenaSide.B ? towerA : null;

        public Health GetEnemyFortress(ArenaSide side) =>
            side == ArenaSide.A ? fortressB : side == ArenaSide.B ? fortressA : null;
    }
}
