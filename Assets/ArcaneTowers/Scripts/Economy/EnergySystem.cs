using System;
using UnityEngine;

namespace ArcaneTowers
{
    public class EnergySystem : MonoBehaviour
    {
        [SerializeField] private GameManager match;
        [SerializeField, Min(1)] private int capacity = 10;
        [SerializeField, Min(0)] private int initialEnergy = 5;
        private float energy;

        public float Current => energy;
        public int Capacity => capacity;
        public event Action<float> Changed;

        private void Awake() => energy = Mathf.Clamp(initialEnergy, 0, capacity);

        private void Update()
        {
            if (match == null || match.State != MatchState.Playing) return;
            float rate = match.TimeRemaining <= 60f ? 1f : 0.5f;
            float next = Mathf.Min(capacity, energy + rate * Time.deltaTime);
            if (next == energy) return;
            energy = next;
            Changed?.Invoke(energy);
        }

        public bool CanSpend(int amount) =>
            match != null && match.State == MatchState.Playing &&
            amount > 0 && energy >= amount;

        public bool TrySpend(int amount)
        {
            if (!CanSpend(amount)) return false;
            energy -= amount;
            Changed?.Invoke(energy);
            return true;
        }
    }
}
