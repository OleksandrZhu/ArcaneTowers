using UnityEngine;

namespace ArcaneTowers
{
    [RequireComponent(typeof(Health))]
    public class Tower : MonoBehaviour
    {
        [SerializeField] private TowerData data;
        [SerializeField] private Transform arenaOrigin;
        [SerializeField] private float halfBoundaryZ;
        [SerializeField] private Transform turret;
        [SerializeField] private Transform muzzle;
        private Health health;
        private float nextAttack;
        private bool waitsForDamage;
        private bool activated;
        private int previousHp;
        private Health target;
        private ObjectPool projectilePool;

        public TowerData Data => data;
        public Vector3 EffectOrigin => muzzle != null ? muzzle.position :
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
            if (data == null) return;
            target = TargetFinder.FindClosest(health, transform.position, data.range,
                TargetMask.GroundUnits | TargetMask.AirUnits, OnOwnHalf);
            if (target == null) return;
            if (turret != null)
            {
                Vector3 direction = target.transform.position - turret.position;
                direction.y = 0;
                if (direction.sqrMagnitude > 0)
                    turret.rotation = Quaternion.RotateTowards(turret.rotation,
                        Quaternion.LookRotation(direction), data.turretTurnSpeed * Time.deltaTime);
            }
            if (Time.time < nextAttack) return;
            nextAttack = Time.time + data.interval;
            Combat.Attack(health, target, data.damage);
        }

        public void ShowProjectile(Health hitTarget)
        {
            if (data == null || data.projectilePrefab == null || hitTarget == null) return;
            if (projectilePool == null) projectilePool = new ObjectPool(data.projectilePrefab);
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
            if (data != null) Gizmos.DrawWireSphere(transform.position, data.range);
        }
    }
}
