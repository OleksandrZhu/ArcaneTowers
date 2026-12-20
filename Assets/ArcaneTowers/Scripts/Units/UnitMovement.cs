using UnityEngine;

namespace ArcaneTowers
{
    public class UnitMovement : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float speed = 3f;
        [SerializeField, Min(0.05f)] private float clearanceRadius = 0.35f;
        [SerializeField] private float laneCenterX;
        [SerializeField, Min(0.01f)] private float waypointTolerance = 0.03f;
        [SerializeField] private TargetMask targets;
        [SerializeField, Min(0.1f)] private float detectionRadius = 7f;
        [SerializeField, Min(0.1f)] private float attackRange = 1.25f;
        [SerializeField, Min(0.1f)] private float attackInterval = 1f;
        [SerializeField, Min(1)] private int damage = 100;
        [SerializeField] private AudioClip attackSound;
        private enum Lane { Left, Right }
        private Lane currentLane;
        private Transform[] leftWaypoints;
        private Transform[] rightWaypoints;
        private bool computer;
        private int nextPoint;
        private float nextAttack;
        private Health target;
        private Health health;
        private bool pursuingUnit;

        private void Awake() => health = GetComponent<Health>();
        public void SetSpeed(float value) => speed = Mathf.Max(0.1f, value);
        public void SetRoutes(Transform leftRoute, Transform rightRoute, bool isComputer)
        {
            computer = isComputer;
            leftWaypoints = GetWaypoints(leftRoute);
            rightWaypoints = GetWaypoints(rightRoute);
            currentLane = transform.position.x < laneCenterX ? Lane.Left : Lane.Right;
            ResumeRoute();
        }

        private Transform[] GetWaypoints(Transform route)
        {
            if (route == null) return System.Array.Empty<Transform>();
            var points = new Transform[route.childCount];
            for (int i = 0; i < points.Length; i++)
                points[i] = route.GetChild(computer ? points.Length - 1 - i : i);
            return points;
        }

        private Transform[] CurrentWaypoints => currentLane == Lane.Left ? leftWaypoints : rightWaypoints;

        public void SetAttack(TargetMask targetMask, float detection, float range, float interval, int attackDamage)
        {
            targets = targetMask;
            detectionRadius = Mathf.Max(.1f, detection);
            attackRange = Mathf.Max(.1f, range);
            attackInterval = Mathf.Max(.1f, interval);
            damage = Mathf.Max(1, attackDamage);
        }
        private void Update()
        {
            if (health == null || health.CurrentHp <= 0 || Time.deltaTime <= 0) return;
            UpdateLane();
            target = FindNearbyUnit();
            if (pursuingUnit && target == null) ResumeRoute();
            pursuingUnit = target != null;
            if (target == null) target = FindLaneBuilding();

            // Follow the road to its final waypoint before approaching the building.
            if (!pursuingUnit && FollowRoute()) return;

            if (target != null)
            {
                Vector3 point = target.InteractionPoint(transform.position);
                Vector3 direction = FlatDirection(point);
                float distance = direction.magnitude;
                Vector3 facing = FlatDirection(target.transform.position);
                if (facing.sqrMagnitude > .000001f) transform.rotation = Quaternion.LookRotation(facing);
                if (distance <= attackRange + .01f)
                {
                    if (Time.time >= nextAttack)
                    {
                        nextAttack = Time.time + attackInterval;
                        Health recipient = target;
                        Vector3 end = point;
                        recipient.SetHp(recipient.CurrentHp - damage);
                        MatchEffect.Beam(transform.position + Vector3.up, end,
                            new Color(.35f, .85f, 1f), attackSound);
                    }
                    return;
                }
                Move(direction, distance - attackRange, target);
                return;
            }

        }

        private bool FollowRoute()
        {
            Transform[] waypoints = CurrentWaypoints;
            while (waypoints != null && nextPoint < waypoints.Length)
            {
                Transform point = waypoints[nextPoint];
                if (point == null) { nextPoint++; continue; }
                Vector3 direction = FlatDirection(point.position);
                float distance = direction.magnitude;
                if (distance < waypointTolerance) { nextPoint++; continue; }
                Move(direction, distance, null);
                return true;
            }
            return false;
        }

        private Health FindNearbyUnit()
        {
            Health closest = null;
            float best = detectionRadius * detectionRadius;
            foreach (Health candidate in Health.Active)
            {
                if (candidate == null || candidate == health || candidate.CurrentHp <= 0 ||
                    candidate.Side == ArenaSide.None || candidate.Side == health.Side ||
                    candidate.IsStructure) continue;
                var unit = candidate.GetComponent<UnitSide>();
                TargetMask category = unit == null ? TargetMask.None :
                    unit.IsAirborne ? TargetMask.AirUnits : TargetMask.GroundUnits;
                if ((targets & category) == TargetMask.None) continue;
                float distance = FlatDirection(candidate.InteractionPoint(transform.position)).sqrMagnitude;
                if (distance > best || (closest != null && distance >= best)) continue;
                best = distance;
                closest = candidate;
            }
            return closest;
        }

        private Health FindLaneBuilding()
        {
            if ((targets & TargetMask.Buildings) == 0) return null;
            Health tower = null;
            Health fortress = null;
            float towerDistance = float.PositiveInfinity;
            float fortressDistance = float.PositiveInfinity;
            foreach (Health candidate in Health.Active)
            {
                if (candidate == null || !candidate.IsStructure || candidate.CurrentHp <= 0 ||
                    candidate.Side == ArenaSide.None || candidate.Side == health.Side) continue;

                float x = candidate.transform.position.x;
                float distance = FlatDirection(candidate.transform.position).sqrMagnitude;
                if (Mathf.Approximately(x, laneCenterX))
                {
                    if (distance < fortressDistance) { fortress = candidate; fortressDistance = distance; }
                }
                else if ((x < laneCenterX) == (currentLane == Lane.Left) && distance < towerDistance)
                {
                    tower = candidate;
                    towerDistance = distance;
                }
            }
            return tower != null ? tower : fortress;
        }

        private Vector3 FlatDirection(Vector3 position)
        {
            Vector3 direction = position - transform.position;
            direction.y = 0;
            return direction;
        }

        private void UpdateLane()
        {
            float x = transform.position.x;
            if (x == laneCenterX) return;
            Lane lane = x < laneCenterX ? Lane.Left : Lane.Right;
            if (lane == currentLane) return;
            currentLane = lane;
            ResumeRoute();
        }

        private void ResumeRoute()
        {
            Transform[] waypoints = CurrentWaypoints;
            nextPoint = 0;
            if (waypoints == null) return;
            float forward = computer ? -1f : 1f;
            while (nextPoint < waypoints.Length)
            {
                Transform point = waypoints[nextPoint];
                if (point != null && (point.position.z - transform.position.z) * forward >= -waypointTolerance &&
                    FlatDirection(point.position).sqrMagnitude >= waypointTolerance * waypointTolerance) return;
                nextPoint++;
            }
        }

        private void Move(Vector3 direction, float distance, Health ignoredTarget)
        {
            if (direction.sqrMagnitude < .000001f || distance <= 0) return;
            direction.Normalize();
            float step = Mathf.Min(speed * Time.deltaTime, distance);
            if (!CanMove(direction, step, ignoredTarget))
            {
                Vector3 alternative = Quaternion.Euler(0, 55, 0) * direction;
                if (CanMove(alternative, step, ignoredTarget)) direction = alternative;
                else
                {
                    alternative = Quaternion.Euler(0, -55, 0) * direction;
                    if (!CanMove(alternative, step, ignoredTarget)) return;
                    direction = alternative;
                }
            }
            transform.rotation = Quaternion.LookRotation(direction);
            transform.position += direction * step;
        }

        private bool CanMove(Vector3 direction, float step, Health ignoredTarget)
        {
            foreach (RaycastHit hit in Physics.SphereCastAll(transform.position, clearanceRadius,
                         direction, step + .1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
                if (ignoredTarget != null && hit.collider.GetComponentInParent<Health>() == ignoredTarget) continue;
                // The arena floor may touch the cast at low unit heights.
                if (hit.normal.y > .5f && hit.point.y <= transform.position.y) continue;
                return false;
            }
            return true;
        }
    }
}
