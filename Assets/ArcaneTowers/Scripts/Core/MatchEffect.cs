using UnityEngine;

namespace ArcaneTowers
{
    public class MatchEffect : MonoBehaviour
    {
        private LineRenderer line;
        private Material material;
        private Color tint;
        private float radius;
        private float age;
        private const float Lifetime = .7f;

        public static void Ring(Vector3 position, Color color, float radius, string sound = null)
        {
            var go = new GameObject("EffectRing");
            go.transform.position = new Vector3(position.x, .15f, position.z);
            var effect = go.AddComponent<MatchEffect>();
            effect.Setup(color, radius);
            if (!string.IsNullOrEmpty(sound))
            {
                var clip = Resources.Load<AudioClip>("Audio/" + sound);
                if (clip != null)
                {
                    var source = go.AddComponent<AudioSource>();
                    source.spatialBlend = 0;
                    source.volume = .4f;
                    source.PlayOneShot(clip);
                }
            }
        }

        private void Setup(Color color, float size)
        {
            tint = color;
            radius = Mathf.Max(.3f, size);
            line = gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 48;
            line.widthMultiplier = .09f;
            var shader = Shader.Find("Sprites/Default");
            if (shader != null) line.material = material = new Material(shader);
            line.startColor = line.endColor = tint;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float progress = Mathf.Clamp01(age / Lifetime);
            float r = Mathf.Lerp(radius * .25f, radius, progress);
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / line.positionCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * r, 0, Mathf.Sin(angle) * r));
            }
            var color = tint;
            color.a = 1f - progress;
            line.startColor = line.endColor = color;
            if (progress >= 1f) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
