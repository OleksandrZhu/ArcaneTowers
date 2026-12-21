using UnityEngine;

namespace ArcaneTowers
{
    public static class AttackEffectListener
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Subscribe()
        {
            Combat.OnAttack -= OnAttack;
            Combat.OnAttack += OnAttack;
        }

        private static void OnAttack(Health attacker, Health target)
        {
            if (attacker == null || target == null) return;
            var tower = attacker.GetComponent<Tower>();
            if (tower != null)
            {
                tower.ShowProjectile(target);
                return;
            }
            var unit = attacker.GetComponent<Unit>();
            if (unit == null || unit.Data == null || !unit.Data.useAttackBeam) return;
            Vector3 start = attacker.transform.position + Vector3.up;
            MatchEffect.Beam(start, target.InteractionPoint(start), new Color(.35f, .85f, 1f));
        }
    }
}
