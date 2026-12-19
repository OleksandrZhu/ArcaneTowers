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
        private bool beam;
        private const float BeamLifetime = .15f;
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

        public static void Beam(Vector3 start, Vector3 end, Color color, AudioClip sound = null)
        {
            var go = new GameObject("Interaction");
            var effect = go.AddComponent<MatchEffect>();
            effect.beam = true;
            effect.tint = color;
            effect.line = go.AddComponent<LineRenderer>();
            effect.line.positionCount = 2;
            effect.line.SetPosition(0, start);
            effect.line.SetPosition(1, end);
            effect.line.widthMultiplier = .09f;
            var shader = Shader.Find("Sprites/Default");
            if (shader != null) effect.line.material = effect.material = new Material(shader);
            effect.line.startColor = effect.line.endColor = color;
            if (sound != null)
            {
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
                source.volume = .4f;
                source.PlayOneShot(sound);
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
            if (beam)
            {
                float fade = 1f - Mathf.Clamp01(age / BeamLifetime);
                var beamColor = tint;
                beamColor.a *= fade;
                line.startColor = line.endColor = beamColor;
                line.enabled = fade > 0;
                // Let a configured sound finish after the beam disappears.
                var source = GetComponent<AudioSource>();
                if (fade <= 0 && (source == null || !source.isPlaying)) Destroy(gameObject);
                return;
            }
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
