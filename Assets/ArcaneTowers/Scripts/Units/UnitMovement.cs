using UnityEngine;

namespace ArcaneTowers
{
    public class UnitMovement : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float speed = 3f;
        [SerializeField, Min(0.01f)] private float waypointTolerance = 0.03f;
        [SerializeField, Min(0f)] private float unitClearance = 0.35f;
        [SerializeField, Min(0.01f)] private float towerPadding = 0.15f;
        private Transform[] waypoints;
        private int nextPoint;
        private Health health;
        private Health detourObstacle;
        private Vector3 detourNear;
        private Vector3 detourFar;
        private bool reachedNear;
        private float? crossingBridgeX;
        private int crossingBank;

        private void Awake() => health = GetComponent<Health>();

        public LaneRoute Route { get; private set; }
        public void SetSpeed(float value) => speed = Mathf.Max(0.1f, value);

        public void SetRoute(LaneRoute route, ArenaSide side)
        {
            Route = route;
            waypoints = route != null ? route.GetWaypoints(side) : System.Array.Empty<Transform>();
            nextPoint = 0;
            float forward = side == ArenaSide.B ? -1f : 1f;
            while (nextPoint < waypoints.Length)
            {
                Transform point = waypoints[nextPoint];
                if (point != null && (point.position.z - transform.position.z) * forward >= -waypointTolerance)
                    break;
                nextPoint++;
            }
        }

        public void MoveTo(Vector3 point, float range)
        {
            Vector3 direction = FlatDirection(point);
            float distance = direction.magnitude;
            if (distance <= range || distance <= 0) return;
            Move(direction, distance - range);
        }

        public void Face(Vector3 point)
        {
            Vector3 direction = FlatDirection(point);
            if (direction.sqrMagnitude > 0) transform.rotation = Quaternion.LookRotation(direction);
        }

        public bool FollowRoute(Health enemyTower, ArenaSide side)
        {
            while (waypoints != null && nextPoint < waypoints.Length)
            {
                Transform point = waypoints[nextPoint];
                if (point == null) { nextPoint++; continue; }
                float forward = side == ArenaSide.B ? -1f : 1f;
                if (enemyTower != null &&
                    (point.position.z - enemyTower.transform.position.z) * forward > waypointTolerance)
                    return false;
                if (IsInsideFriendlyStructure(point.position))
                {
                    nextPoint++;
                    continue;
                }
                Vector3 direction = FlatDirection(point.position);
                float distance = direction.magnitude;
                if (distance <= waypointTolerance) { nextPoint++; continue; }
                Move(direction, distance);
                return true;
            }
            return false;
        }

        public void ResumeRoute(ArenaSide side)
        {
            if (waypoints == null) return;
            float forward = side == ArenaSide.B ? -1f : 1f;
            while (nextPoint < waypoints.Length)
            {
                Transform point = waypoints[nextPoint];
                if (point != null && (point.position.z - transform.position.z) * forward >= 0f)
                    return;
                nextPoint++;
            }
        }

        private Vector3 FlatDirection(Vector3 position)
        {
            Vector3 direction = position - transform.position;
            direction.y = 0;
            return direction;
        }

        private void Move(Vector3 direction, float distance)
        {
            if (direction.sqrMagnitude <= 0 || distance <= 0) return;
            direction.Normalize();
            Vector3 destination = transform.position + direction * distance;
            if (health != null && health.Unit != null && !health.Unit.IsFlying)
            {
                int currentBank = RiverCrossing.Bank(transform.position.z);
                int targetBank = RiverCrossing.Bank(destination.z);
                if (crossingBridgeX.HasValue && (targetBank != crossingBank || currentBank == crossingBank))
                    crossingBridgeX = null;
                if (!crossingBridgeX.HasValue && currentBank * targetBank == -1)
                {
                    crossingBridgeX = RiverCrossing.NearestBridgeX(transform.position.x, Route);
                    crossingBank = targetBank;
                }
                if (crossingBridgeX.HasValue)
                {
                    Vector3 crossingPoint = transform.position;
                    crossingPoint.x = crossingBridgeX.Value;
                    if (Mathf.Abs(crossingPoint.x - transform.position.x) <= waypointTolerance)
                    {
                        crossingPoint = destination;
                        crossingPoint.x = crossingBridgeX.Value;
                    }
                    Vector3 crossingDirection = FlatDirection(crossingPoint);
                    if (crossingDirection.sqrMagnitude > 0)
                    {
                        distance = crossingDirection.magnitude;
                        direction = crossingDirection.normalized;
                    }
                }
            }
            float step = Mathf.Min(speed * Time.deltaTime, distance);
            if (health != null && health.Unit != null)
            {
                if (TryGetDetour(transform.position + direction * distance, out Vector3 detour))
                {
                    direction = FlatDirection(detour);
                    if (direction.sqrMagnitude <= 0) return;
                    step = Mathf.Min(speed * Time.deltaTime, direction.magnitude);
                    direction.Normalize();
                }
            }
            transform.rotation = Quaternion.LookRotation(direction);
            transform.position += direction * step;
        }

        private bool TryGetDetour(Vector3 destination, out Vector3 point)
        {
            point = default;
            Vector3 direction = FlatDirection(destination);
            float distance = direction.magnitude;
            if (distance <= 0) return false;
            direction /= distance;
            Health obstacle = null;
            Bounds obstacleBounds = default;
            float nearest = distance;
            foreach (Health candidate in Health.Active)
            {
                if (candidate == null || !candidate.IsStructure || candidate.CurrentHp <= 0 ||
                    candidate.Side != health.Side || !candidate.TryGetColliderBounds(out Bounds bounds)) continue;
                bounds.Expand((unitClearance + towerPadding) * 2f);
                Vector3 origin = transform.position;
                origin.y = bounds.center.y;
                if (!bounds.IntersectRay(new Ray(origin, direction), out float hit) ||
                    hit < 0 || hit > nearest) continue;
                nearest = hit;
                obstacle = candidate;
                obstacleBounds = bounds;
            }

            if (obstacle == null)
            {
                detourObstacle = null;
                return false;
            }

            if (detourObstacle != obstacle)
            {
                detourObstacle = obstacle;
                reachedNear = false;
                SetDetourCorners(obstacleBounds, direction, destination);
            }

            if (!reachedNear && FlatDirection(detourNear).magnitude <= waypointTolerance)
                reachedNear = true;
            point = reachedNear ? detourFar : detourNear;
            return true;
        }

        private bool IsInsideFriendlyStructure(Vector3 position)
        {
            if (health == null || health.Unit == null) return false;
            foreach (Health candidate in Health.Active)
            {
                if (candidate == null || !candidate.IsStructure || candidate.CurrentHp <= 0 ||
                    candidate.Side != health.Side || !candidate.TryGetColliderBounds(out Bounds bounds)) continue;
                bounds.Expand((unitClearance + towerPadding) * 2f);
                if (position.x >= bounds.min.x && position.x <= bounds.max.x &&
                    position.z >= bounds.min.z && position.z <= bounds.max.z) return true;
            }
            return false;
        }

        private void SetDetourCorners(Bounds bounds, Vector3 direction, Vector3 destination)
        {
            bool alongZ = Mathf.Abs(direction.z) >= Mathf.Abs(direction.x);
            float forward = alongZ ? Mathf.Sign(direction.z) : Mathf.Sign(direction.x);
            Vector3 nearLeft = bounds.center;
            Vector3 farLeft = bounds.center;
            Vector3 nearRight = bounds.center;
            Vector3 farRight = bounds.center;
            float margin = towerPadding;
            if (alongZ)
            {
                nearLeft.z = nearRight.z = bounds.center.z - forward * (bounds.extents.z + margin);
                farLeft.z = farRight.z = bounds.center.z + forward * (bounds.extents.z + margin);
                nearLeft.x = farLeft.x = bounds.min.x - margin;
                nearRight.x = farRight.x = bounds.max.x + margin;
            }
            else
            {
                nearLeft.x = nearRight.x = bounds.center.x - forward * (bounds.extents.x + margin);
                farLeft.x = farRight.x = bounds.center.x + forward * (bounds.extents.x + margin);
                nearLeft.z = farLeft.z = bounds.min.z - margin;
                nearRight.z = farRight.z = bounds.max.z + margin;
            }
            float left = FlatDirection(nearLeft).magnitude + Vector3.Distance(nearLeft, farLeft) +
                Vector3.Distance(farLeft, destination);
            float right = FlatDirection(nearRight).magnitude + Vector3.Distance(nearRight, farRight) +
                Vector3.Distance(farRight, destination);
            detourNear = left <= right ? nearLeft : nearRight;
            detourFar = left <= right ? farLeft : farRight;
        }
    }
}
