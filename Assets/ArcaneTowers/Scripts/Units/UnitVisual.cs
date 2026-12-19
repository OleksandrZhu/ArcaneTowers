using UnityEngine;

namespace ArcaneTowers
{
    public class UnitVisual : MonoBehaviour
    {
        private Transform body;
        private Vector3 rest;
        private Quaternion rotation;
        private float phase;

        private void Start()
        {
            body = transform.Find("Body");
            if (body == null) return;
            rest = body.localPosition;
            rotation = body.localRotation;
            phase = Random.Range(0f, 6.28f);
        }

        private void Update()
        {
            if (body == null) return;
            float step = Time.time * 7f + phase;
            body.localPosition = rest + Vector3.up * (Mathf.Abs(Mathf.Sin(step)) * .07f);
            body.localRotation = rotation * Quaternion.Euler(0, 0, Mathf.Sin(step) * 4f);
        }
    }
}
