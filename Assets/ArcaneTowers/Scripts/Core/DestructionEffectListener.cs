using UnityEngine;

namespace ArcaneTowers
{
    public static class DestructionEffectListener
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Subscribe()
        {
            Health.AnyDied -= OnDied;
            Health.AnyDied += OnDied;
        }

        private static void OnDied(Health health)
        {
            MatchEffect.Ring(health.transform.position, new Color(1f, .5f, .16f), 1.5f, "Break");
        }
    }
}
