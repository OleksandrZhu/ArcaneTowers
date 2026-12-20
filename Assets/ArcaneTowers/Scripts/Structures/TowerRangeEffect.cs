using UnityEngine;

namespace ArcaneTowers
{
    [RequireComponent(typeof(Health))]
    public class TowerRangeEffect : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float range = 8f;
        [SerializeField, Min(.1f)] private float interval = 1f;
        [SerializeField, Min(1)] private int power = 100;
        [SerializeField] private Transform arenaOrigin;
        [SerializeField] private float halfBoundaryZ;
        [SerializeField] private Transform effectOrigin;
        [SerializeField] private AudioClip interactionSound;
        private Health health;
        private float nextInteraction;

        private void Awake() => health = GetComponent<Health>();

        private void Update()
        {
            if (health == null || health.CurrentHp <= 0 || health.Side == ArenaSide.None ||
                Time.deltaTime <= 0 || Time.time < nextInteraction) return;

            Health closest = null;
            float best = range * range;
            foreach (Health candidate in Health.Active)
            {
                if (candidate == null || candidate == health || candidate.CurrentHp <= 0 ||
                    candidate.GetComponent<UnitSide>() == null ||
                    candidate.Side == ArenaSide.None || candidate.Side == health.Side ||
                    !OnOwnHalf(candidate.transform.position)) continue;
                float distance = (candidate.transform.position - transform.position).sqrMagnitude;
                if (distance > best || (closest != null && distance >= best)) continue;
                closest = candidate;
                best = distance;
            }

            if (closest == null) return;
            nextInteraction = Time.time + interval;
            Vector3 end = closest.transform.position;
            closest.SetHp(closest.CurrentHp - power);
            Vector3 start = effectOrigin != null ? effectOrigin.position :
                transform.position + Vector3.up * (transform.lossyScale.y * .5f);
            MatchEffect.Beam(start, end, new Color(.45f, .8f, 1f), interactionSound);
        }

        private bool OnOwnHalf(Vector3 position)
        {
            float z = arenaOrigin != null ? arenaOrigin.InverseTransformPoint(position).z : position.z;
            return health.Side == ArenaSide.A ? z <= halfBoundaryZ : z >= halfBoundaryZ;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.3f, .75f, 1f, .75f);
            Gizmos.DrawWireSphere(transform.position, range);
            Vector3 left = new Vector3(-12f, .2f, halfBoundaryZ);
            Vector3 right = new Vector3(12f, .2f, halfBoundaryZ);
            if (arenaOrigin != null)
            {
                left = arenaOrigin.TransformPoint(left);
                right = arenaOrigin.TransformPoint(right);
            }
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(left, right);
        }
    }
}
