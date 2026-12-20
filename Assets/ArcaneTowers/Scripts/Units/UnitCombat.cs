using UnityEngine;

namespace ArcaneTowers
{
    [RequireComponent(typeof(Health), typeof(UnitMovement))]
    public class UnitCombat : MonoBehaviour
    {
        [SerializeField] private TargetMask targets;
        [SerializeField, Min(.1f)] private float detectionRadius;
        [SerializeField, Min(.1f)] private float attackRange;
        [SerializeField, Min(.1f)] private float attackInterval;
        [SerializeField, Min(1)] private int damage;
        private Health health;
        private UnitMovement movement;
        private float nextAttack;
        private bool pursuingUnit;

        private void Awake()
        {
            health = GetComponent<Health>();
            movement = GetComponent<UnitMovement>();
        }

        public void Initialize(UnitData data)
        {
            targets = data.targets;
            detectionRadius = data.detectionRadius;
            attackRange = data.attackRange;
            attackInterval = data.attackInterval;
            damage = data.attackDamage;
        }

        private bool IsLaneTower(Health target)
        {
            float x = target.transform.position.x;
            return !Mathf.Approximately(x, movement.LaneCenterX) && (x < movement.LaneCenterX) == movement.IsLeftLane;
        }

        private bool IsFortress(Health target) =>
            Mathf.Approximately(target.transform.position.x, movement.LaneCenterX);

        private void Update()
        {
            if (health == null || health.CurrentHp <= 0 || Time.deltaTime <= 0) return;
            movement.UpdateLane();
            Health target = TargetFinder.FindClosest(health, transform.position, detectionRadius,
                targets & (TargetMask.GroundUnits | TargetMask.AirUnits));
            if (pursuingUnit && target == null) movement.ResumeRoute();
            pursuingUnit = target != null;
            if (!pursuingUnit)
            {
                if (movement.FollowRoute()) return;
                target = TargetFinder.FindClosest(health, transform.position, float.PositiveInfinity,
                    targets & TargetMask.Buildings, IsLaneTower);
                if (target == null)
                    target = TargetFinder.FindClosest(health, transform.position, float.PositiveInfinity,
                        targets & TargetMask.Buildings, IsFortress);
            }
            if (target == null) return;
            Vector3 point = target.InteractionPoint(transform.position);
            Vector3 direction = point - transform.position;
            direction.y = 0;
            if (direction.magnitude > attackRange)
            {
                movement.MoveTo(point, attackRange, target);
                return;
            }
            movement.Face(point);
            if (Time.time < nextAttack) return;
            nextAttack = Time.time + attackInterval;
            Combat.Attack(health, target, damage);
        }
    }
}
