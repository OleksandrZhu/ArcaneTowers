using UnityEngine;

namespace ArcaneTowers
{
    public class PlacementZone : MonoBehaviour
    {
        [SerializeField] private LaneRoute route;
        [SerializeField] private Bounds playerBounds;
        [SerializeField] private Bounds computerBounds;
        [SerializeField] private Bounds fieldBounds;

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
            local.y = bounds.center.y;
            return transform.TransformPoint(local);
        }

        public Vector3 RandomUnitPosition(ArenaSide side)
        {
            Bounds bounds = GetBounds(side, false);
            return transform.TransformPoint(new Vector3(
                Random.Range(bounds.min.x, bounds.max.x), bounds.center.y,
                Random.Range(bounds.min.z, bounds.max.z)));
        }

        public Bounds GetBounds(ArenaSide side, bool spell)
        {
            if (spell) return fieldBounds;
            Bounds bounds = side == ArenaSide.A ? playerBounds : computerBounds;
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            float halfWidth = neutralBandWidth * .5f;
            if (side == ArenaSide.A)
                max.z = Mathf.Clamp(fieldBounds.center.z - halfWidth, min.z, fieldBounds.max.z);
            else
                min.z = Mathf.Clamp(fieldBounds.center.z + halfWidth, fieldBounds.min.z, max.z);
            bounds.SetMinMax(min, max);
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
