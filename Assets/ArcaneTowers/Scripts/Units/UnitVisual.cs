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
        [SerializeField, Min(0f)] private float attackLunge = .12f;
        private Transform body;
        private Animator animator;
        private Vector3 rest, scale, previous, lastDirection = Vector3.forward;
        private Quaternion rotation;
        private float phase, attackUntil;
        private Health health;
        private Unit unit;
        private bool proceduralMovement;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int WalkState = Animator.StringToHash("Base Layer.Walk");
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
            unit = GetComponent<Unit>();
            proceduralMovement = animator == null || (unit != null && !unit.IsFlying && !animator.HasState(0, WalkState));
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
            Vector3 movement = transform.position - previous;
            if (movement.sqrMagnitude > .0001f) lastDirection = transform.InverseTransformDirection(movement.normalized);
            previous = transform.position;
            bool flying = unit != null && unit.IsFlying;
            if (animator != null) animator.SetFloat(Speed, flying ? 1f : speed);
            float motion = proceduralMovement ? Mathf.Clamp01(speed) : 0f;
            float step = Time.time * frequency + phase;
            float recoil = attackDuration > 0 ? Mathf.Clamp01((attackUntil - Time.time) / attackDuration) : 0;
            body.localPosition = rest + Vector3.up * (Mathf.Abs(Mathf.Sin(step)) * bob * motion) +
                lastDirection * (attackLunge * recoil);
            body.localRotation = rotation * Quaternion.Euler(tilt * motion + tilt * recoil, 0,
                Mathf.Sin(step) * tilt * motion);
            body.localScale = scale * (1 + attackScale * recoil);
        }

        private void OnDestroy()
        {
            Combat.OnAttack -= OnAttack;
            if (health != null) health.Died -= OnDied;
        }
    }
}
