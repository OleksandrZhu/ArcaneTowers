using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    public class Health : MonoBehaviour
    {
        private static readonly List<Health> active = new List<Health>();
        public static IReadOnlyList<Health> Active => active;

        [SerializeField, Min(1)] private int maxHp = 1500;
        [SerializeField] private ArenaSide structureSide;
        public int MaxHp => maxHp;
        public int CurrentHp { get; private set; }
        public bool IsDead { get; private set; }
        public ArenaSide Side
        {
            get
            {
                var unit = GetComponent<UnitSide>();
                return unit != null ? (unit.IsComputer ? ArenaSide.B : ArenaSide.A) : structureSide;
            }
        }
        public bool IsStructure => GetComponent<UnitSide>() == null && structureSide != ArenaSide.None;
        public event Action<Health> Changed;
        public event Action<Health> Died;
        private Collider[] interactionColliders;

        private void Awake()
        {
            CurrentHp = maxHp;
            interactionColliders = GetComponentsInChildren<Collider>();
        }

        public Vector3 InteractionPoint(Vector3 from)
        {
            if (!IsStructure || interactionColliders == null) return transform.position;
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
        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        public void SetMaxHp(int value)
        {
            maxHp = Mathf.Max(1, value);
            CurrentHp = maxHp;
            IsDead = false;
            Changed?.Invoke(this);
        }

        public void SetHp(int value)
        {
            if (IsDead) return;
            CurrentHp = Mathf.Clamp(value, 0, maxHp);
            Changed?.Invoke(this);
            if (CurrentHp > 0) return;

            IsDead = true;
            MatchEffect.Ring(transform.position, new Color(1f, .5f, .16f), 1.5f, "Break");
            Died?.Invoke(this);
            if (GetComponent<UnitSide>() != null)
            {
                Destroy(gameObject);
                return;
            }

            // Keep structure health available to the match result calculation.
            foreach (var renderer in GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            foreach (var collider in GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        }
    }
}
