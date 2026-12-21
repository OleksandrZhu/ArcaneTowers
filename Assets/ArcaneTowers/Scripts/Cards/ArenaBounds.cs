using UnityEngine;

namespace ArcaneTowers
{
    [DisallowMultipleComponent]
    public sealed class ArenaBounds : MonoBehaviour
    {
        [SerializeField] private Collider fieldCollider;
        [SerializeField, Min(0)] private float horizontalTrimPerSide = 2f;

        public float HorizontalTrimPerSide => horizontalTrimPerSide;
        public float PlayableWidth => GetPlayableWorldBounds().size.x;

        public void Configure(Collider source)
        {
            fieldCollider = source;
        }

        public Bounds GetPlayableWorldBounds()
        {
            if (fieldCollider == null)
            {
                var field = GameObject.Find("Field");
                if (field != null) fieldCollider = field.GetComponent<Collider>();
            }

            if (fieldCollider == null) return new Bounds(transform.position, Vector3.zero);

            Bounds bounds = fieldCollider.bounds;
            float trim = Mathf.Min(horizontalTrimPerSide, bounds.extents.x);
            bounds.SetMinMax(
                new Vector3(bounds.min.x + trim, bounds.min.y, bounds.min.z),
                new Vector3(bounds.max.x - trim, bounds.max.y, bounds.max.z));
            return bounds;
        }

        public Bounds GetPlayableLocalBounds(Transform target)
        {
            Bounds world = GetPlayableWorldBounds();
            Vector3 min = world.min;
            Vector3 max = world.max;
            Bounds local = new Bounds(target.InverseTransformPoint(min), Vector3.zero);
            for (int x = 0; x < 2; x++)
            for (int y = 0; y < 2; y++)
            for (int z = 0; z < 2; z++)
                local.Encapsulate(target.InverseTransformPoint(new Vector3(
                    x == 0 ? min.x : max.x,
                    y == 0 ? min.y : max.y,
                    z == 0 ? min.z : max.z)));
            return local;
        }
    }
}
