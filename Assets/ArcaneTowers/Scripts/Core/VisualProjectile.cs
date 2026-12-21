using System;
using UnityEngine;

namespace ArcaneTowers
{
    public class VisualProjectile : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float speed = 12f;
        [SerializeField, Min(0)] private float arcHeight = .35f;
        private Vector3 start;
        private Vector3 end;
        private float duration;
        private float elapsed;
        private Action<VisualProjectile> onComplete;

        public void Launch(Vector3 from, Vector3 to, Action<VisualProjectile> complete)
        {
            start = from;
            end = to;
            duration = Mathf.Max(Vector3.Distance(from, to) / speed, Mathf.Epsilon);
            elapsed = 0;
            onComplete = complete;
            transform.position = start;
            Orient(end - start + Vector3.up * (4f * arcHeight));
            gameObject.SetActive(true);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.position = Vector3.Lerp(start, end, t) + Vector3.up * (4f * arcHeight * t * (1f - t));
            Orient(end - start + Vector3.up * (4f * arcHeight * (1f - 2f * t)));
            if (t < 1f) return;
            var complete = onComplete;
            onComplete = null;
            complete?.Invoke(this);
        }

        private void Orient(Vector3 direction)
        {
            if (direction.sqrMagnitude > 0) transform.rotation = Quaternion.LookRotation(direction);
        }
    }
}
