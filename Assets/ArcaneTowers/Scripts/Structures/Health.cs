using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace ArcaneTowers
{
    public class Health : MonoBehaviour
    {
        private static readonly List<Health> active = new List<Health>();
        public static IReadOnlyList<Health> Active => active;
        public static event Action<Health> AnyDied;
        public static event Action<Health> AnyHealed;

        [SerializeField, Min(1)] private int maxHp = 1500;
        [FormerlySerializedAs("structureSide"), SerializeField] private ArenaSide side;
        private Unit unit;
        private Collider[] interactionColliders;
        public int MaxHp => maxHp;
        public int CurrentHp { get; private set; }
        public bool IsDead { get; private set; }
        public ArenaSide Side => side;
        public Unit Unit => unit;
        public bool IsStructure => unit == null && side != ArenaSide.None;
        public event Action<Health> Changed;
        public event Action<Health> Died;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            active.Clear();
            AnyDied = null;
            AnyHealed = null;
        }

        private void Awake()
        {
            CurrentHp = maxHp;
            unit = GetComponent<Unit>();
            interactionColliders = GetComponentsInChildren<Collider>();
        }

        public void SetSide(ArenaSide value)
        {
            side = value;
            // A spawned unit may be added after Health.Awake.
            unit = GetComponent<Unit>();
        }

        public Vector3 InteractionPoint(Vector3 from)
        {
            if (interactionColliders == null) return transform.position;
            Vector3 point = transform.position;
            float best = float.PositiveInfinity;
            foreach (Collider collider in interactionColliders)
            {
                if (collider == null || !collider.enabled || collider.isTrigger) continue;
                Vector3 candidate = collider.ClosestPoint(from);
                Vector3 offset = candidate - from;
                offset.y = 0;
                if (offset.sqrMagnitude >= best) continue;
                best = offset.sqrMagnitude;
                point = candidate;
            }
            return point;
        }

        public bool TryGetColliderBounds(out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            if (interactionColliders == null) return false;
            foreach (Collider collider in interactionColliders)
            {
                if (collider == null || !collider.enabled || collider.isTrigger) continue;
                if (!found) bounds = collider.bounds;
                else bounds.Encapsulate(collider.bounds);
                found = true;
            }
            return found;
        }

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        public void SetMaxHp(int value)
        {
            maxHp = Mathf.Max(1, value);
            CurrentHp = maxHp;
            IsDead = false;
            Changed?.Invoke(this);
        }

        public void TakeDamage(int damage) => SetHp(CurrentHp - damage);
        public void Heal(int amount)
        {
            int previousHp = CurrentHp;
            SetHp(CurrentHp + amount);
            if (CurrentHp > previousHp) AnyHealed?.Invoke(this);
        }

        private void SetHp(int value)
        {
            if (IsDead) return;
            CurrentHp = Mathf.Clamp(value, 0, maxHp);
            Changed?.Invoke(this);
            if (CurrentHp > 0) return;

            IsDead = true;
            Died?.Invoke(this);
            AnyDied?.Invoke(this);
            if (unit != null)
            {
                Destroy(gameObject);
                return;
            }

            // Keep structure health available to the match result calculation.
            foreach (var renderer in GetComponents<Renderer>()) renderer.enabled = false;
            foreach (var collider in GetComponents<Collider>()) collider.enabled = false;
        }
    }
}
