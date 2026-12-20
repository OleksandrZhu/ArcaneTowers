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
            Vector3 start = tower != null ? tower.EffectOrigin : attacker.transform.position + Vector3.up;
            MatchEffect.Beam(start, target.InteractionPoint(start),
                tower != null ? new Color(.45f, .8f, 1f) : new Color(.35f, .85f, 1f),
                tower != null ? tower.AttackSound : null);
        }
    }
}
