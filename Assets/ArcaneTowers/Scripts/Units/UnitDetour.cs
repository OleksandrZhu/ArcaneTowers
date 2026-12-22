using UnityEngine;

namespace ArcaneTowers
{
    public class UnitDetour : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float unitClearance = 0.35f;
        [SerializeField, Min(0.01f)] private float towerPadding = 0.15f;

        private Health health;
        private UnitMovement movement;
        private Health obstacle;
        private Vector3 nearPoint;
        private Vector3 farPoint;
        private bool reachedNear;

        private void Awake()
        {
            health = GetComponent<Health>();
            movement = GetComponent<UnitMovement>();
        }

        public void SetParameters(float clearance, float padding)
        {
            unitClearance = clearance;
            towerPadding = padding;
        }

        public void Reset()
        {
            obstacle = null;
            reachedNear = false;
        }

        public bool TryGetDetour(Vector3 destination, out Vector3 point)
        {
            point = default;
            Vector3 direction = FlatDirection(destination);
            float distance = direction.magnitude;
            if (distance <= 0f) return false;
            direction /= distance;
            Health nearestObstacle = null;
            Bounds nearestBounds = default;
            float nearestDistance = distance;
            var active = Health.Active;
            for (int i = 0; i < active.Count; i++)
            {
                Health candidate = active[i];
                if (candidate == null || !candidate.IsStructure || candidate.CurrentHp <= 0 ||
                    candidate.Side != health.Side || !candidate.TryGetColliderBounds(out Bounds bounds)) continue;
                bounds.Expand((unitClearance + towerPadding) * 2f);
                Vector3 origin = transform.position;
                origin.y = bounds.center.y;
                if (!bounds.IntersectRay(new Ray(origin, direction), out float hit) ||
                    hit < 0f || hit > nearestDistance) continue;
                nearestDistance = hit;
                nearestObstacle = candidate;
                nearestBounds = bounds;
            }
            if (nearestObstacle == null)
            {
                Reset();
                return false;
            }
            if (obstacle != nearestObstacle)
            {
                obstacle = nearestObstacle;
                reachedNear = false;
                SetCorners(nearestBounds, direction, destination);
            }
            if (!reachedNear && FlatDirection(nearPoint).magnitude <= movement.WaypointTolerance)
                reachedNear = true;
            point = reachedNear ? farPoint : nearPoint;
            return true;
        }

        public bool IsInsideFriendlyStructure(Vector3 position)
        {
            if (health == null || health.Unit == null) return false;
            var active = Health.Active;
            for (int i = 0; i < active.Count; i++)
            {
                Health candidate = active[i];
                if (candidate == null || !candidate.IsStructure || candidate.CurrentHp <= 0 ||
                    candidate.Side != health.Side || !candidate.TryGetColliderBounds(out Bounds bounds)) continue;
                bounds.Expand((unitClearance + towerPadding) * 2f);
                if (position.x >= bounds.min.x && position.x <= bounds.max.x &&
                    position.z >= bounds.min.z && position.z <= bounds.max.z) return true;
            }
            return false;
        }

        private void SetCorners(Bounds bounds, Vector3 direction, Vector3 destination)
        {
            bool alongZ = Mathf.Abs(direction.z) >= Mathf.Abs(direction.x);
            float forward = alongZ ? Mathf.Sign(direction.z) : Mathf.Sign(direction.x);
            Vector3 nearLeft = bounds.center;
            Vector3 farLeft = bounds.center;
            Vector3 nearRight = bounds.center;
            Vector3 farRight = bounds.center;
            if (alongZ)
            {
                nearLeft.z = nearRight.z = bounds.center.z - forward * (bounds.extents.z + towerPadding);
                farLeft.z = farRight.z = bounds.center.z + forward * (bounds.extents.z + towerPadding);
                nearLeft.x = farLeft.x = bounds.min.x - towerPadding;
                nearRight.x = farRight.x = bounds.max.x + towerPadding;
            }
            else
            {
                nearLeft.x = nearRight.x = bounds.center.x - forward * (bounds.extents.x + towerPadding);
                farLeft.x = farRight.x = bounds.center.x + forward * (bounds.extents.x + towerPadding);
                nearLeft.z = farLeft.z = bounds.min.z - towerPadding;
                nearRight.z = farRight.z = bounds.max.z + towerPadding;
            }
            float left = FlatDirection(nearLeft).magnitude + Vector3.Distance(nearLeft, farLeft) +
                Vector3.Distance(farLeft, destination);
            float right = FlatDirection(nearRight).magnitude + Vector3.Distance(nearRight, farRight) +
                Vector3.Distance(farRight, destination);
            nearPoint = left <= right ? nearLeft : nearRight;
            farPoint = left <= right ? farLeft : farRight;
        }

        private Vector3 FlatDirection(Vector3 position)
        {
            Vector3 direction = position - transform.position;
            direction.y = 0f;
            return direction;
        }
    }
}
