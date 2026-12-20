using System;

namespace ArcaneTowers
{
    public static class Combat
    {
        public static event Action<Health, Health> OnAttack;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => OnAttack = null;

        public static void Attack(Health attacker, Health target, int damage)
        {
            if (attacker == null || target == null || attacker.CurrentHp <= 0 || target.CurrentHp <= 0) return;
            target.TakeDamage(damage);
            OnAttack?.Invoke(attacker, target);
        }
    }
}
