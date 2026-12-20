using UnityEngine;

namespace ArcaneTowers
{
    public class UnitMovement : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float speed = 3f;
        [SerializeField, Min(0.05f)] private float clearanceRadius = 0.35f;
        [SerializeField] private float laneCenterX;
        [SerializeField, Min(0.01f)] private float waypointTolerance = 0.03f;
        private enum Lane { Left, Right }
        private Lane currentLane;
        private Transform[] leftWaypoints;
        private Transform[] rightWaypoints;
        private int nextPoint;
        private Health health;

        private void Awake() => health = GetComponent<Health>();
        public void SetSpeed(float value) => speed = Mathf.Max(0.1f, value);
        public void SetRoutes(Transform leftRoute, Transform rightRoute)
        {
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
                points[i] = route.GetChild(health.Side == ArenaSide.B ? points.Length - 1 - i : i);
            return points;
        }

        private Transform[] CurrentWaypoints => currentLane == Lane.Left ? leftWaypoints : rightWaypoints;

        public float LaneCenterX => laneCenterX;
        public bool IsLeftLane => currentLane == Lane.Left;

        public void MoveTo(Vector3 point, float range, Health target)
        {
            Vector3 direction = FlatDirection(point);
            if (direction.sqrMagnitude > 0)
                transform.rotation = Quaternion.LookRotation(direction);
            Move(direction, direction.magnitude - range, target);
        }

        public void Face(Vector3 point)
        {
            Vector3 direction = FlatDirection(point);
            if (direction.sqrMagnitude > 0) transform.rotation = Quaternion.LookRotation(direction);
        }

        public bool FollowRoute()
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

        private Vector3 FlatDirection(Vector3 position)
        {
            Vector3 direction = position - transform.position;
            direction.y = 0;
            return direction;
        }

        public void UpdateLane()
        {
            float x = transform.position.x;
            if (x == laneCenterX) return;
            Lane lane = x < laneCenterX ? Lane.Left : Lane.Right;
            if (lane == currentLane) return;
            currentLane = lane;
            ResumeRoute();
        }

        public void ResumeRoute()
        {
            Transform[] waypoints = CurrentWaypoints;
            nextPoint = 0;
            if (waypoints == null) return;
            float forward = health.Side == ArenaSide.B ? -1f : 1f;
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
