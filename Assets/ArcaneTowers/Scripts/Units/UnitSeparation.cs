using UnityEngine;

namespace ArcaneTowers
{
    public class UnitSeparation : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float separationRadius = 0.6f;
        [SerializeField, Min(0f)] private float separationStrength = 2f;

        private Health health;
        private UnitMovement movement;
        private PlacementZone arena;

        private void Awake()
        {
            health = GetComponent<Health>();
            movement = GetComponent<UnitMovement>();
        }

        public void SetParameters(float radius, float strength)
        {
            separationRadius = radius;
            separationStrength = strength;
        }

        public void SetArena(PlacementZone zone) => arena = zone;

        private void LateUpdate()
        {
            if (health == null || health.Unit == null || health.Unit.IsFlying || arena == null ||
                Time.deltaTime <= 0f || separationRadius <= 0f || separationStrength <= 0f) return;
            Vector3 separation = Vector3.zero;
            var units = UnitMovement.Active;
            for (int i = 0; i < units.Count; i++)
            {
                UnitMovement other = units[i];
                if (other == null || other == movement || other.Health == null ||
                    other.Health.CurrentHp <= 0 || other.Health.Unit == null || other.Health.Unit.IsFlying) continue;
                float limit = separationRadius + other.Separation.separationRadius;
                Vector3 offset = transform.position - other.transform.position;
                offset.y = 0f;
                float distance = offset.magnitude;
                if (limit <= 0f || distance >= limit) continue;
                Vector3 direction = distance > 0f ? offset / distance :
                    (GetEntityId().CompareTo(other.GetEntityId()) < 0 ? Vector3.left : Vector3.right);
                separation += direction * (1f - distance / limit);
            }
            if (separation.sqrMagnitude <= 0f) return;
            Vector3 next = transform.position + Vector3.ClampMagnitude(separation, 1f) *
                (separationStrength * Time.deltaTime);
            int bank = RiverCrossing.Bank(transform.position.z);
            if (bank == 0 || RiverCrossing.Bank(next.z) != bank) return;
            Bounds field = arena.GetBounds(health.Side, true);
            Vector3 local = arena.transform.InverseTransformPoint(next);
            Vector3 right = arena.transform.InverseTransformVector(Vector3.right * separationRadius);
            Vector3 forward = arena.transform.InverseTransformVector(Vector3.forward * separationRadius);
            float radiusX = Mathf.Sqrt(right.x * right.x + forward.x * forward.x);
            float radiusZ = Mathf.Sqrt(right.z * right.z + forward.z * forward.z);
            local.x = Mathf.Clamp(local.x, field.min.x + radiusX, field.max.x - radiusX);
            local.z = Mathf.Clamp(local.z, field.min.z + radiusZ, field.max.z - radiusZ);
            local.y = arena.transform.InverseTransformPoint(transform.position).y;
            next = arena.transform.TransformPoint(local);
            if (RiverCrossing.Bank(next.z) != bank || EntersStructure(next)) return;
            transform.position = next;
        }

        private bool EntersStructure(Vector3 next)
        {
            var structures = Health.Active;
            for (int i = 0; i < structures.Count; i++)
            {
                Health structure = structures[i];
                if (structure == null || !structure.IsStructure || structure.CurrentHp <= 0 ||
                    !structure.TryGetColliderBounds(out Bounds bounds)) continue;
                bounds.Expand(separationRadius * 2f);
                if (next.x > bounds.min.x && next.x < bounds.max.x &&
                    next.z > bounds.min.z && next.z < bounds.max.z &&
                    !(transform.position.x > bounds.min.x && transform.position.x < bounds.max.x &&
                      transform.position.z > bounds.min.z && transform.position.z < bounds.max.z)) return true;
            }
            return false;
        }
    }
}
