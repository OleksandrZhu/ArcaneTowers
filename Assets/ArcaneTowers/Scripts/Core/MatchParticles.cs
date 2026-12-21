using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    public class MatchParticles : MonoBehaviour
    {
        [SerializeField, Min(1)] private int capacity = 24;
        [SerializeField, Min(.1f)] private float lifetime = .6f;
        private readonly Queue<ParticleSystem> pool = new Queue<ParticleSystem>();
        private readonly List<ParticleSystem> active = new List<ParticleSystem>();
        private static MatchParticles instance;
        private Material particleMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance == null) new GameObject("Match Particles").AddComponent<MatchParticles>();
        }

        private void Awake()
        {
            instance = this;
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader != null) particleMaterial = new Material(shader);
            Combat.OnAttack += Attack;
            Health.AnyDied += Died;
        }

        private void Attack(Health attacker, Health target)
        {
            var unit = attacker != null ? attacker.GetComponent<Unit>() : null;
            if (unit != null && unit.Data != null)
            {
                if (!unit.Data.useAttackBeam) return;
                if (unit.Data.hitVfx != null)
                {
                    Instantiate(unit.Data.hitVfx, target.transform.position + Vector3.up, Quaternion.identity);
                    return;
                }
            }
            if (target != null) Emit(target.transform.position + Vector3.up, false);
        }

        private void Died(Health health)
        {
            if (health.IsStructure) Emit(health.transform.position + Vector3.up, true);
        }

        private void Emit(Vector3 position, bool large)
        {
            ParticleSystem effect;
            if (pool.Count > 0) effect = pool.Dequeue();
            else
            {
                if (active.Count >= capacity) return;
                var go = new GameObject("Impact");
                go.transform.SetParent(transform);
                effect = go.AddComponent<ParticleSystem>();
                effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (particleMaterial != null) effect.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMaterial;
                var main = effect.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = lifetime;
                main.startLifetime = lifetime;
                main.startSize = .12f;
                main.startSpeed = 3;
                var emission = effect.emission;
                emission.enabled = false;
            }
            effect.gameObject.SetActive(true);
            effect.transform.position = position;
            var settings = effect.main;
            settings.startColor = large ? new Color(1, .45f, .12f) : new Color(1, .8f, .4f);
            settings.startSize = large ? .25f : .12f;
            settings.startSpeed = large ? 5 : 3;
            effect.Play();
            effect.Emit(large ? 40 : 12);
            active.Add(effect);
        }

        private void Update()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                ParticleSystem effect = active[i];
                if (effect.IsAlive()) continue;
                effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                effect.gameObject.SetActive(false);
                pool.Enqueue(effect);
                active.RemoveAt(i);
            }
        }

        private void OnDestroy()
        {
            Combat.OnAttack -= Attack;
            Health.AnyDied -= Died;
            if (particleMaterial != null) Destroy(particleMaterial);
            if (instance == this) instance = null;
        }
    }
}
