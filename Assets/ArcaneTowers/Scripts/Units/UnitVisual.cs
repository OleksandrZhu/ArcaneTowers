using UnityEngine;

namespace ArcaneTowers
{
    public class UnitVisual : MonoBehaviour
    {
        [SerializeField] private float tilt = 7f;
        [SerializeField] private float frequency = 7f;
        [SerializeField] private float bob = .045f;
        [SerializeField] private float attackScale = .08f;
        [SerializeField] private float attackDuration = .18f;
        private Transform body;
        private Animator animator;
        private Vector3 rest, scale, previous;
        private Quaternion rotation;
        private float phase, attackUntil;
        private Health health;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Attack = Animator.StringToHash("Attack");
        private static readonly int Die = Animator.StringToHash("Die");

        private void Start()
        {
            body = transform.Find("Body");
            if (body == null) return;
            rest = body.localPosition;
            rotation = body.localRotation;
            scale = body.localScale;
            animator = body.GetComponentInChildren<Animator>();
            if (animator != null && animator.runtimeAnimatorController == null) animator = null;
            previous = transform.position;
            phase = Random.value * Mathf.PI * 2;
            health = GetComponent<Health>();
            Combat.OnAttack += OnAttack;
            if (health != null) health.Died += OnDied;
        }

        private void OnAttack(Health attacker, Health target)
        {
            if (attacker != health) return;
            attackUntil = Time.time + attackDuration;
            if (animator != null) animator.SetTrigger(Attack);
        }

        private void OnDied(Health value)
        {
            if (animator != null) animator.SetTrigger(Die);
        }

        private void Update()
        {
            if (body == null) return;
            float speed = Time.deltaTime > 0 ? (transform.position - previous).magnitude / Time.deltaTime : 0;
            previous = transform.position;
            if (animator != null) { animator.SetFloat(Speed, speed); return; }
            float motion = Mathf.Clamp01(speed);
            float step = Time.time * frequency + phase;
            float recoil = attackDuration > 0 ? Mathf.Clamp01((attackUntil - Time.time) / attackDuration) : 0;
            body.localPosition = rest + Vector3.up * (Mathf.Abs(Mathf.Sin(step)) * bob * motion);
            body.localRotation = rotation * Quaternion.Euler(tilt * motion + tilt * recoil, 0, Mathf.Sin(step) * tilt * motion);
            body.localScale = scale * (1 + attackScale * recoil);
        }

        private void OnDestroy()
        {
            Combat.OnAttack -= OnAttack;
            if (health != null) health.Died -= OnDied;
        }
    }
}
