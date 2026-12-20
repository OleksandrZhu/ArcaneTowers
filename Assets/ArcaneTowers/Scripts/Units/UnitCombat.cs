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
            targets = data.targets | TargetMask.Buildings;
            detectionRadius = data.detectionRadius;
            attackRange = data.attackRange;
            attackInterval = data.attackInterval;
            damage = data.attackDamage;
        }

        private void Update()
        {
            if (health == null || health.CurrentHp <= 0 || Time.deltaTime <= 0) return;
            Health target = TargetFinder.FindClosest(health, transform.position, Mathf.Max(detectionRadius, attackRange),
                targets & (TargetMask.GroundUnits | TargetMask.AirUnits));
            if ((targets & TargetMask.Buildings) != TargetMask.None && movement.Route != null)
            {
                Health building = movement.Route.GetEnemyTower(health.Side);
                if (building == null || building.CurrentHp <= 0)
                    building = movement.Route.GetEnemyFortress(health.Side);
                if (building != null && building.CurrentHp > 0 &&
                    (target == null || InAttackRange(building)))
                    target = building;
            }

            bool isPursuingUnit = target != null && !target.IsStructure;
            if (pursuingUnit && !isPursuingUnit) movement.ResumeRoute(health.Side);
            pursuingUnit = isPursuingUnit;
            if (target != null)
            {
                Vector3 point = target.InteractionPoint(transform.position);
                if (InAttackRange(target))
                {
                    movement.Face(point);
                    if (Time.time >= nextAttack)
                    {
                        nextAttack = Time.time + attackInterval;
                        Combat.Attack(health, target, damage);
                    }
                    return;
                }

                if (pursuingUnit)
                {
                    movement.MoveTo(point, attackRange);
                    return;
                }
            }

            Health tower = movement.Route != null ? movement.Route.GetEnemyTower(health.Side) : null;
            if (movement.FollowRoute(tower != null && tower.CurrentHp > 0 ? tower : null, health.Side)) return;
            if (target != null) movement.MoveTo(target.InteractionPoint(transform.position), attackRange);
        }

        private bool InAttackRange(Health target)
        {
            Vector3 direction = target.InteractionPoint(transform.position) - transform.position;
            direction.y = 0;
            return direction.sqrMagnitude <= attackRange * attackRange;
        }
    }
}
