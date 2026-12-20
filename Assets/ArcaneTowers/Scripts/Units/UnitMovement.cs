using UnityEngine;

namespace ArcaneTowers
{
    public class UnitMovement : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float speed = 3f;
        [SerializeField, Min(0.05f)] private float clearanceRadius = 0.35f;
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private TargetMask targets;
        [SerializeField, Min(0.1f)] private float detectionRadius = 7f;
        [SerializeField, Min(0.1f)] private float attackRange = 1.25f;
        [SerializeField, Min(0.1f)] private float attackInterval = 1f;
        [SerializeField, Min(1)] private int damage = 100;
        [SerializeField] private AudioClip attackSound;
        private int nextPoint;
        private float nextAttack;
        private Health target;
        private Health health;
        private bool pursuing;

        private void Awake() => health = GetComponent<Health>();
        public void SetSpeed(float value) => speed = Mathf.Max(0.1f, value);
        public void SetRoute(Transform[] points) { waypoints = points; nextPoint = 0; }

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
            target = FindTarget(detectionRadius);
            if (pursuing && target == null) ResumeNearestWaypoint();
            pursuing = target != null;
            if (target == null)
                target = FindTarget(float.PositiveInfinity, true);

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

            while (waypoints != null && nextPoint < waypoints.Length)
            {
                Transform point = waypoints[nextPoint];
                if (point == null) { nextPoint++; continue; }
                Vector3 direction = FlatDirection(point.position);
                float distance = direction.magnitude;
                if (distance < .03f) { nextPoint++; continue; }
                Move(direction, distance, null);
                return;
            }

        }

        private Health FindTarget(float radius, bool buildingsOnly = false)
        {
            Health closest = null;
            float best = radius * radius;
            foreach (Health candidate in Health.Active)
            {
                if (candidate == null || candidate == health || candidate.CurrentHp <= 0 ||
                    candidate.Side == ArenaSide.None || candidate.Side == health.Side ||
                    (buildingsOnly && !candidate.IsStructure)) continue;
                var unit = candidate.GetComponent<UnitSide>();
                TargetMask category = candidate.IsStructure ? TargetMask.Buildings :
                    unit == null ? TargetMask.None : unit.IsAirborne ? TargetMask.AirUnits : TargetMask.GroundUnits;
                if ((targets & category) == TargetMask.None) continue;
                float distance = FlatDirection(candidate.InteractionPoint(transform.position)).sqrMagnitude;
                if (distance > best || (closest != null && distance >= best)) continue;
                best = distance;
                closest = candidate;
            }
            return closest;
        }

        private Vector3 FlatDirection(Vector3 position)
        {
            Vector3 direction = position - transform.position;
            direction.y = 0;
            return direction;
        }

        private void ResumeNearestWaypoint()
        {
            if (waypoints == null) return;
            float best = float.PositiveInfinity;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                float distance = FlatDirection(waypoints[i].position).sqrMagnitude;
                if (distance > best) continue;
                best = distance;
                nextPoint = i;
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
