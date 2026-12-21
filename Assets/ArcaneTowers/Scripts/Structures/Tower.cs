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
        [SerializeField] private Transform turret;
        [SerializeField] private Transform muzzle;
        [SerializeField] private VisualProjectile projectilePrefab;
        [SerializeField, Min(0)] private float turretTurnSpeed = 180f;
        private Health health;
        private float nextAttack;
        private bool waitsForDamage;
        private bool activated;
        private int previousHp;
        private Health target;
        private ObjectPool projectilePool;
        private AudioSource attackAudio;

        public Vector3 EffectOrigin => muzzle != null ? muzzle.position : effectOrigin != null ? effectOrigin.position :
            transform.position + Vector3.up * (transform.lossyScale.y * .5f);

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
            projectilePool?.Dispose();
        }

        private void Update()
        {
            if (waitsForDamage && !activated) return;
            if (health == null || health.CurrentHp <= 0 || Time.deltaTime <= 0) return;
            target = TargetFinder.FindClosest(health, transform.position, range,
                TargetMask.GroundUnits | TargetMask.AirUnits, OnOwnHalf);
            if (target == null) return;
            if (turret != null)
            {
                Vector3 direction = target.transform.position - turret.position;
                direction.y = 0;
                if (direction.sqrMagnitude > 0)
                    turret.rotation = Quaternion.RotateTowards(turret.rotation,
                        Quaternion.LookRotation(direction), turretTurnSpeed * Time.deltaTime);
            }
            if (Time.time < nextAttack) return;
            nextAttack = Time.time + interval;
            Combat.Attack(health, target, power);
        }

        public void ShowProjectile(Health hitTarget)
        {
            if (interactionSound != null)
            {
                if (attackAudio == null)
                {
                    attackAudio = gameObject.AddComponent<AudioSource>();
                    attackAudio.playOnAwake = false;
                }
                attackAudio.PlayOneShot(interactionSound);
            }
            if (projectilePrefab == null || hitTarget == null) return;
            if (projectilePool == null) projectilePool = new ObjectPool(projectilePrefab);
            Vector3 start = EffectOrigin;
            projectilePool.Launch(start, hitTarget.InteractionPoint(start));
        }

        private bool OnOwnHalf(Health candidate)
        {
            float z = arenaOrigin != null ? arenaOrigin.InverseTransformPoint(candidate.transform.position).z :
                candidate.transform.position.z;
            return health.Side == ArenaSide.A ? z <= halfBoundaryZ : z >= halfBoundaryZ;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.3f, .75f, 1f, .75f);
            Gizmos.DrawWireSphere(transform.position, range);
        }
    }
}
