using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    [RequireComponent(typeof(UnitDetour), typeof(UnitSeparation))]
    public class UnitMovement : MonoBehaviour
    {
        private static readonly List<UnitMovement> active = new List<UnitMovement>();

        [SerializeField, Min(0.1f)] private float speed = 3f;
        [SerializeField, Min(0.01f)] private float waypointTolerance = 0.03f;
        [SerializeField, HideInInspector, Min(0f)] private float unitClearance = 0.35f;
        [SerializeField, HideInInspector, Min(0.01f)] private float towerPadding = 0.15f;
        [SerializeField, HideInInspector, Min(0f)] private float separationRadius = 0.6f;
        [SerializeField, HideInInspector, Min(0f)] private float separationStrength = 2f;
        [SerializeField, Min(0.01f)] private float maxDepenetrationVelocity = 2f;
        private PlacementZone arena;
        private Transform[] waypoints;
        private int nextPoint;
        private Health health;
        private UnitDetour detour;
        private UnitSeparation separation;
        private float? crossingBridgeX;
        private int crossingBank;

        public static IReadOnlyList<UnitMovement> Active => active;
        public LaneRoute Route { get; private set; }
        public Health Health => health;
        public float WaypointTolerance => waypointTolerance;
        public UnitSeparation Separation => separation;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetActive() => active.Clear();

        private void Awake()
        {
            health = GetComponent<Health>();
            detour = GetComponent<UnitDetour>() ?? gameObject.AddComponent<UnitDetour>();
            separation = GetComponent<UnitSeparation>() ?? gameObject.AddComponent<UnitSeparation>();
            detour.SetParameters(unitClearance, towerPadding);
            separation.SetParameters(separationRadius, separationStrength);
            Rigidbody body = GetComponent<Rigidbody>();
            if (body == null) return;
            body.useGravity = false;
            body.isKinematic = true;
            body.constraints |= RigidbodyConstraints.FreezeRotation;
            body.maxDepenetrationVelocity = maxDepenetrationVelocity;
        }

        private void OnEnable()
        {
            if (!active.Contains(this)) active.Add(this);
        }

        private void OnDisable() => active.Remove(this);
        private void OnDestroy() => active.Remove(this);

        public void SetSpeed(float value) => speed = Mathf.Max(0.1f, value);

        public void SetArena(PlacementZone zone)
        {
            arena = zone;
            separation.SetArena(zone);
        }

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
            if (distance > range && distance > 0f) Move(direction, distance - range);
        }

        public void Face(Vector3 point)
        {
            Vector3 direction = FlatDirection(point);
            if (direction.sqrMagnitude > 0f) transform.rotation = Quaternion.LookRotation(direction);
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
                if (detour.IsInsideFriendlyStructure(point.position))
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
            detour.Reset();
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
                if (point != null && (point.position.z - transform.position.z) * forward >= 0f) return;
                nextPoint++;
            }
        }

        private Vector3 FlatDirection(Vector3 position)
        {
            Vector3 direction = position - transform.position;
            direction.y = 0f;
            return direction;
        }

        private void Move(Vector3 direction, float distance)
        {
            if (direction.sqrMagnitude <= 0f || distance <= 0f) return;
            direction.Normalize();
            Vector3 destination = transform.position + direction * distance;
            if (IsGroundUnit)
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
                    if (crossingDirection.sqrMagnitude > 0f)
                    {
                        distance = crossingDirection.magnitude;
                        direction = crossingDirection.normalized;
                    }
                }
            }
            float step = Mathf.Min(speed * Time.deltaTime, distance);
            if (health != null && health.Unit != null &&
                detour.TryGetDetour(transform.position + direction * distance, out Vector3 detourPoint))
            {
                direction = FlatDirection(detourPoint);
                if (direction.sqrMagnitude <= 0f) return;
                step = Mathf.Min(speed * Time.deltaTime, direction.magnitude);
                direction.Normalize();
            }
            transform.rotation = Quaternion.LookRotation(direction);
            transform.position += direction * step;
        }
    }
}
