using System;
using UnityEngine;

namespace ArcaneTowers
{
    public class Health : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHp = 1500;
        public int MaxHp => maxHp;
        public int CurrentHp { get; private set; }
        public event Action<Health> Changed;

        private void Awake() => CurrentHp = maxHp;

        public void SetMaxHp(int value)
        {
            maxHp = Mathf.Max(1, value);
            CurrentHp = maxHp;
            Changed?.Invoke(this);
        }

        public void SetHp(int value)
        {
            CurrentHp = Mathf.Clamp(value, 0, maxHp);
            Changed?.Invoke(this);
        }
    }
}
