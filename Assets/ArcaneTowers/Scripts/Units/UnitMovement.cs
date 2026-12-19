using UnityEngine;

namespace ArcaneTowers
{
    public class UnitMovement : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float speed = 3f;
        [SerializeField, Min(0.05f)] private float clearanceRadius = 0.35f;
        [SerializeField] private Transform[] waypoints;
        private int nextPoint;
        public void SetSpeed(float value) { speed = Mathf.Max(0.1f, value); }
        public void SetRoute(Transform[] points) { waypoints = points; nextPoint = 0; }

        private void Update()
        {
            if (waypoints == null || nextPoint >= waypoints.Length) return;
            Transform point = waypoints[nextPoint];
            if (point == null) return;
            Vector3 target = new Vector3(point.position.x, transform.position.y, point.position.z);
            Vector3 direction = target - transform.position;
            float distance = direction.magnitude;
            if (distance < 0.03f) { nextPoint++; return; }

            direction /= distance;
            float step = Mathf.Min(speed * Time.deltaTime, distance);
            foreach (RaycastHit hit in Physics.SphereCastAll(transform.position, clearanceRadius,
                        direction, step + 0.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
                return;
            }
            transform.rotation = Quaternion.LookRotation(direction);
            transform.position += direction * step;
        }
    }
}
