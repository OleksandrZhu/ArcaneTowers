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
        [SerializeField, Min(1f)] private float aggroLeashMultiplier = 1.2f;
        [SerializeField, Range(0.5f, 0.99f)] private float approachRangeMultiplier = 0.9f;
        private Health health;
        private UnitMovement movement;
        private Health pursuedTarget;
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
            float aggroRange = Mathf.Max(detectionRadius, attackRange);
            if (pursuingUnit && (pursuedTarget == null ||
                !CanKeepTarget(pursuedTarget, aggroRange * aggroLeashMultiplier)))
            {
                pursuedTarget = null;
                pursuingUnit = false;
                movement.ResumeRoute(health.Side);
            }
            Health target = pursuedTarget;
            if (target == null)
                target = TargetFinder.FindClosest(health, transform.position, aggroRange,
                    targets & (TargetMask.GroundUnits | TargetMask.AirUnits), CanTargetAcrossRiver);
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
            pursuedTarget = isPursuingUnit ? target : null;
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
                    movement.MoveTo(point, attackRange * approachRangeMultiplier);
                    return;
                }

                Health tower = movement.Route != null ? movement.Route.GetEnemyTower(health.Side) : null;
                if (target != tower || tower == null || tower.CurrentHp <= 0)
                {
                    movement.MoveTo(point, attackRange * approachRangeMultiplier);
                    return;
                }
            }

            Health routeTower = movement.Route != null ? movement.Route.GetEnemyTower(health.Side) : null;
            if (movement.FollowRoute(routeTower != null && routeTower.CurrentHp > 0 ? routeTower : null, health.Side)) return;
            if (target != null)
                movement.MoveTo(target.InteractionPoint(transform.position), attackRange * approachRangeMultiplier);
        }

        private bool CanTargetAcrossRiver(Health target)
        {
            return health.Unit == null || health.Unit.IsFlying || target.Unit == null ||
                target.Unit.IsFlying || !RiverCrossing.OppositeBanks(transform.position, target.transform.position);
        }

        private bool CanKeepTarget(Health target, float range)
        {
            if (target.CurrentHp <= 0 || target.Side == health.Side || !CanTargetAcrossRiver(target)) return false;
            Vector3 offset = target.InteractionPoint(transform.position) - transform.position;
            offset.y = 0;
            return offset.sqrMagnitude <= range * range;
        }

        private bool InAttackRange(Health target)
        {
            Vector3 direction = target.InteractionPoint(transform.position) - transform.position;
            direction.y = 0;
            return direction.sqrMagnitude <= attackRange * attackRange;
        }
    }
}
