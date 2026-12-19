using System;
using UnityEngine;

namespace ArcaneTowers
{
    public class Health : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHp = 1500;
        public int MaxHp => maxHp;
        public int CurrentHp { get; private set; }
        public bool IsDead { get; private set; }
        public event Action<Health> Changed;
        public event Action<Health> Died;

        private void Awake() => CurrentHp = maxHp;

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