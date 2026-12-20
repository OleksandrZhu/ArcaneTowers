using UnityEngine;

namespace ArcaneTowers
{
    [RequireComponent(typeof(Health))]
    public class Tower : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float range = 8f;
        [SerializeField, Min(.1f)] private float interval = 1f;
        [SerializeField, Min(1)] private int power = 100;
        [SerializeField] private Transform arenaOrigin;
        [SerializeField] private float halfBoundaryZ;
        [SerializeField] private Transform effectOrigin;
        [SerializeField] private AudioClip interactionSound;
        private Health health;
        private float nextAttack;
        private bool waitsForDamage;
        private bool activated;
        private int previousHp;

        public Vector3 EffectOrigin => effectOrigin != null ? effectOrigin.position :
            transform.position + Vector3.up * (transform.lossyScale.y * .5f);
        public AudioClip AttackSound => interactionSound;

        private void Awake() => health = GetComponent<Health>();

        private void Start()
        {
            var match = FindAnyObjectByType<GameManager>();
            waitsForDamage = match != null && match.IsFortress(health);
            if (!waitsForDamage) return;
            previousHp = health.MaxHp;
            HealthChanged(health);
            health.Changed += HealthChanged;
        }

        private void HealthChanged(Health value)
        {
            if (value.CurrentHp < previousHp) activated = true;
            previousHp = value.CurrentHp;
        }

        private void OnDestroy()
        {
            if (health != null) health.Changed -= HealthChanged;
        }

        private void Update()
        {
            if (waitsForDamage && !activated) return;
            if (health == null || health.CurrentHp <= 0 || Time.deltaTime <= 0 || Time.time < nextAttack) return;
            Health target = TargetFinder.FindClosest(health, transform.position, range,
                TargetMask.GroundUnits | TargetMask.AirUnits, OnOwnHalf);
            if (target == null) return;
            nextAttack = Time.time + interval;
            Combat.Attack(health, target, power);
        }

        private bool OnOwnHalf(Health target)
        {
            float z = arenaOrigin != null ? arenaOrigin.InverseTransformPoint(target.transform.position).z :
                target.transform.position.z;
            return health.Side == ArenaSide.A ? z <= halfBoundaryZ : z >= halfBoundaryZ;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.3f, .75f, 1f, .75f);
            Gizmos.DrawWireSphere(transform.position, range);
        }
    }
}
