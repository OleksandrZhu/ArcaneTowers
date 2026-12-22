using UnityEngine;

namespace ArcaneTowers
{
    public class PlacementZone : MonoBehaviour
    {
        [SerializeField] private LaneRoute route;
        [SerializeField] private Bounds playerBounds;
        [SerializeField] private Bounds computerBounds;
        [SerializeField] private Bounds fieldBounds;
        [SerializeField] private ArenaBounds arenaBounds;

        [SerializeField, Min(0)] private float neutralBandWidth = 1.5f;

        public LaneRoute Route => route;

        public bool Contains(ArenaSide side, Vector3 position, bool spell)
        {
            if (side == ArenaSide.None) return false;
            Bounds bounds = GetBounds(side, spell);
            Vector3 local = transform.InverseTransformPoint(position);
            return local.x >= bounds.min.x && local.x <= bounds.max.x &&
                   local.z >= bounds.min.z && local.z <= bounds.max.z;
        }

        public Vector3 UnitPosition(ArenaSide side, Vector3 position)
        {
            Bounds bounds = GetBounds(side, false);
            Vector3 local = transform.InverseTransformPoint(position);
            local.x = Mathf.Clamp(local.x, bounds.min.x, bounds.max.x);
            local.z = Mathf.Clamp(local.z, bounds.min.z, bounds.max.z);
            // Placement bounds include a vertical volume for containment checks,
            // but spawned units must stay on the arena's ground plane.
            local.y = fieldBounds.center.y;
            return transform.TransformPoint(local);
        }

        public Vector3 RandomUnitPosition(ArenaSide side)
        {
            Bounds bounds = GetBounds(side, false);
            return transform.TransformPoint(new Vector3(
                Random.Range(bounds.min.x, bounds.max.x), fieldBounds.center.y,
                Random.Range(bounds.min.z, bounds.max.z)));
        }

        public Bounds GetBounds(ArenaSide side, bool spell)
        {
            Bounds bounds = fieldBounds;
            if (!spell)
            {
                bounds = side == ArenaSide.A ? playerBounds : computerBounds;
                Vector3 placementMin = bounds.min;
                Vector3 placementMax = bounds.max;
                float halfWidth = neutralBandWidth * .5f;
                if (side == ArenaSide.A)
                    placementMax.z = Mathf.Clamp(fieldBounds.center.z - halfWidth, placementMin.z, fieldBounds.max.z);
                else
                    placementMin.z = Mathf.Clamp(fieldBounds.center.z + halfWidth, fieldBounds.min.z, placementMax.z);
                bounds.SetMinMax(placementMin, placementMax);
            }

            if (arenaBounds != null)
            {
                Bounds arena = arenaBounds.GetPlayableLocalBounds(transform);
                Vector3 min = bounds.min;
                Vector3 max = bounds.max;
                min.x = Mathf.Max(min.x, arena.min.x);
                max.x = Mathf.Min(max.x, arena.max.x);
                min.z = Mathf.Max(min.z, arena.min.z);
                max.z = Mathf.Min(max.z, arena.max.z);
                bounds.SetMinMax(min, max);
            }
            return bounds;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            DrawBounds(fieldBounds, Color.white);
            DrawBounds(playerBounds, Color.cyan);
            DrawBounds(computerBounds, Color.magenta);
            Gizmos.matrix = Matrix4x4.identity;
        }

        private static void DrawBounds(Bounds bounds, Color color)
        {
            Gizmos.color = color;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
        }
    }
}
