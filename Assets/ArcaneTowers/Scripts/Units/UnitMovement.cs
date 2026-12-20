using UnityEngine;

namespace ArcaneTowers
{
    public class UnitMovement : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float speed = 3f;
        [SerializeField, Min(0.05f)] private float clearanceRadius = 0.35f;
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private InteractionMode mode;
        [SerializeField, Min(0.1f)] private float detectionRadius = 7f;
        [SerializeField, Min(0.1f)] private float interactionRange = 1.25f;
        [SerializeField, Min(0.1f)] private float interactionInterval = 1f;
        [SerializeField, Min(1)] private int power = 100;
        [SerializeField] private bool canInteractWithAir;
        [SerializeField] private AudioClip interactionSound;
        private int nextPoint;
        private float nextInteraction;
        private Health target;
        private Health health;
        private bool pursuing;

        private void Awake() => health = GetComponent<Health>();
        public void SetSpeed(float value) => speed = Mathf.Max(0.1f, value);
        public void SetRoute(Transform[] points) { waypoints = points; nextPoint = 0; }

        public void SetInteraction(InteractionMode interactionMode, float detection, float range,
            float interval, int interactionPower, bool interactWithAir)
        {
            mode = interactionMode;
            detectionRadius = Mathf.Max(.1f, detection);
            interactionRange = Mathf.Max(.1f, range);
            interactionInterval = Mathf.Max(.1f, interval);
            power = Mathf.Max(1, interactionPower);
            canInteractWithAir = interactWithAir;
        }

        private void Update()
        {
            if (health == null || health.CurrentHp <= 0 || Time.deltaTime <= 0) return;
            target = FindTarget(mode == InteractionMode.StructuresOnly,
                mode == InteractionMode.StructuresOnly ? float.PositiveInfinity : detectionRadius);
            if (mode == InteractionMode.StructuresOnly && target == null) return;
            if (pursuing && target == null) ResumeNearestWaypoint();
            pursuing = target != null;
            if (target == null)
                target = FindTarget(true, float.PositiveInfinity);

            if (target != null)
            {
                Vector3 point = target.InteractionPoint(transform.position);
                Vector3 direction = FlatDirection(point);
                float distance = direction.magnitude;
                Vector3 facing = FlatDirection(target.transform.position);
                if (facing.sqrMagnitude > .000001f) transform.rotation = Quaternion.LookRotation(facing);
                if (distance <= interactionRange + .01f)
                {
                    if (Time.time >= nextInteraction)
                    {
                        nextInteraction = Time.time + interactionInterval;
                        Health recipient = target;
                        Vector3 end = point;
                        recipient.SetHp(recipient.CurrentHp - power);
                        MatchEffect.Beam(transform.position + Vector3.up, end,
                            new Color(.35f, .85f, 1f), interactionSound);
                    }
                    return;
                }
                Move(direction, distance - interactionRange, target);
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

        private Health FindTarget(bool structuresOnly, float radius)
        {
            Health closest = null;
            float best = radius * radius;
            foreach (Health candidate in Health.Active)
            {
                if (candidate == null || candidate == health || candidate.CurrentHp <= 0 ||
                    candidate.Side == ArenaSide.None || candidate.Side == health.Side ||
                    (structuresOnly && !candidate.IsStructure)) continue;
                var unit = candidate.GetComponent<UnitSide>();
                if (unit != null && unit.IsAirborne && !canInteractWithAir) continue;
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
