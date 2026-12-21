using UnityEngine;

namespace ArcaneTowers
{
    public class UnitMovement : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float speed = 3f;
        [SerializeField, Min(0.01f)] private float waypointTolerance = 0.03f;
        [SerializeField, Min(0f)] private float unitClearance = 0.35f;
        [SerializeField, Min(0.01f)] private float towerPadding = 0.15f;
        [SerializeField, Min(0.01f)] private float maxDepenetrationVelocity = 2f;
        [SerializeField, Min(0f)] private float separationRadius = 0.6f;
        [SerializeField, Min(0f)] private float separationStrength = 2f;
        private PlacementZone arena;
        private Transform[] waypoints;
        private int nextPoint;
        private Health health;
        private Health detourObstacle;
        private Vector3 detourNear;
        private Vector3 detourFar;
        private bool reachedNear;
        private float? crossingBridgeX;
        private int crossingBank;

        private void Awake()
        {
            health = GetComponent<Health>();
            var body = GetComponent<Rigidbody>();
            if (body == null) return;
            body.useGravity = false;
            body.isKinematic = true;
            body.constraints |= RigidbodyConstraints.FreezeRotation;
            body.maxDepenetrationVelocity = maxDepenetrationVelocity;
        }

        public LaneRoute Route { get; private set; }
        public void SetSpeed(float value) => speed = Mathf.Max(0.1f, value);
        public void SetArena(PlacementZone zone) => arena = zone;

        private bool IsGroundUnit => health != null && health.Unit != null && !health.Unit.IsFlying;

        public void SetRoute(LaneRoute route, ArenaSide side)
        {
            Route = route;
            waypoints = route != null ? route.GetWaypoints(side) : System.Array.Empty<Transform>();
            nextPoint = 0;
            if (IsGroundUnit)
            {
                nextPoint = LaneRoute.FindForwardWaypoint(waypoints, transform.position, side, waypointTolerance);
                return;
            }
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
                if (IsGroundUnit && (point.position.z - transform.position.z) * forward <= waypointTolerance)
                {
                    nextPoint++;
                    continue;
                }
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
            detourObstacle = null;
            reachedNear = false;
            if (waypoints == null) return;
            if (IsGroundUnit)
            {
                nextPoint = LaneRoute.FindForwardWaypoint(waypoints, transform.position, side, waypointTolerance);
                return;
            }
            float forward = side == ArenaSide.B ? -1f : 1f;
            while (nextPoint < waypoints.Length)
            {
                Transform point = waypoints[nextPoint];
                if (point != null && (point.position.z - transform.position.z) * forward >= 0f)
                    return;
                nextPoint++;
            }
        }

        private void LateUpdate()
        {
            if (!IsGroundUnit || arena == null || Time.deltaTime <= 0f ||
                separationRadius <= 0f || separationStrength <= 0f) return;

            Vector3 separation = Vector3.zero;
            foreach (Health other in Health.Active)
            {
                if (other == null || other == health || other.CurrentHp <= 0 ||
                    other.Unit == null || other.Unit.IsFlying) continue;
                var otherMovement = other.GetComponent<UnitMovement>();
                if (otherMovement == null) continue;
                float distanceLimit = separationRadius + otherMovement.separationRadius;
                Vector3 offset = transform.position - other.transform.position;
                offset.y = 0f;
                float distance = offset.magnitude;
                if (distanceLimit <= 0f || distance >= distanceLimit) continue;
                Vector3 direction = distance > 0f ? offset / distance :
                    (GetEntityId().CompareTo(otherMovement.GetEntityId()) < 0 ? Vector3.left : Vector3.right);
                separation += direction * (1f - distance / distanceLimit);
            }

            if (separation.sqrMagnitude <= 0f) return;
            Vector3 next = transform.position + Vector3.ClampMagnitude(separation, 1f) *
                (separationStrength * Time.deltaTime);
            // Keep separation on the bank while crossing the river.
            int bank = RiverCrossing.Bank(transform.position.z);
            if (bank == 0 || RiverCrossing.Bank(next.z) != bank) return;

            Bounds field = arena.GetBounds(health.Side, true);
            Vector3 local = arena.transform.InverseTransformPoint(next);
            Vector3 localRight = arena.transform.InverseTransformVector(Vector3.right * separationRadius);
            Vector3 localForward = arena.transform.InverseTransformVector(Vector3.forward * separationRadius);
            float radiusX = Mathf.Sqrt(localRight.x * localRight.x + localForward.x * localForward.x);
            float radiusZ = Mathf.Sqrt(localRight.z * localRight.z + localForward.z * localForward.z);
            local.x = Mathf.Clamp(local.x, field.min.x + radiusX, field.max.x - radiusX);
            local.z = Mathf.Clamp(local.z, field.min.z + radiusZ, field.max.z - radiusZ);
            local.y = arena.transform.InverseTransformPoint(transform.position).y;
            next = arena.transform.TransformPoint(local);
            if (RiverCrossing.Bank(next.z) != bank) return;

            foreach (Health structure in Health.Active)
            {
                if (structure == null || !structure.IsStructure || structure.CurrentHp <= 0 ||
                    !structure.TryGetColliderBounds(out Bounds bounds)) continue;
                bounds.Expand(separationRadius * 2f);
                if (next.x > bounds.min.x && next.x < bounds.max.x &&
                    next.z > bounds.min.z && next.z < bounds.max.z &&
                    !(transform.position.x > bounds.min.x && transform.position.x < bounds.max.x &&
                      transform.position.z > bounds.min.z && transform.position.z < bounds.max.z)) return;
            }
            transform.position = next;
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
                if (crossingBridgeX.HasValue && (targetBank == -crossingBank || currentBank == crossingBank))
                    crossingBridgeX = null;
                if (!crossingBridgeX.HasValue && currentBank != 0 && targetBank != currentBank)
                {
                    crossingBridgeX = RiverCrossing.NearestBridgeX(transform.position.x, Route);
                    crossingBank = -currentBank;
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
                    else if (currentBank != 0)
                        crossingPoint.z = -crossingBank * (RiverCrossing.HalfWidth + waypointTolerance);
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
