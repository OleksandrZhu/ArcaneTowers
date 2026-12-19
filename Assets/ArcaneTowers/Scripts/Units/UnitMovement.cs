using UnityEngine;

namespace ArcaneTowers
{
    public class UnitMovement : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float speed = 3f;
        [SerializeField] private Transform[] waypoints;
        private int nextPoint;

        private void Update()
        {
            if (waypoints == null || nextPoint >= waypoints.Length) return;
            Transform point = waypoints[nextPoint];
            if (point == null) return;
            Vector3 target = new Vector3(point.position.x, transform.position.y, point.position.z);
            Vector3 direction = target - transform.position;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction);
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            if ((transform.position - target).sqrMagnitude < 0.001f) nextPoint++;
        }
    }
}
