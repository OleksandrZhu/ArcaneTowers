using UnityEngine;

namespace ArcaneTowers
{
    public class TeamTint : MonoBehaviour
    {
        [SerializeField] private Color player = new Color(.32f, .65f, 1f);
        [SerializeField] private Color opponent = new Color(1f, .36f, .3f);
        [SerializeField, Range(0, 1)] private float strength = .3f;
        [SerializeField] private Renderer teamMarker;
        private Health health;
        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private ArenaSide applied = ArenaSide.None;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            health = GetComponentInParent<Health>();
            renderers = GetComponentsInChildren<Renderer>(true);
            block = new MaterialPropertyBlock();
            if (health != null) health.Died += OnDied;
        }

        private void OnDied(Health value)
        {
            if (!value.IsStructure) return;
            foreach (Renderer renderer in renderers) if (renderer != null) renderer.enabled = false;
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= OnDied;
        }

        private void LateUpdate()
        {
            if (health == null || health.Side == ArenaSide.None || applied == health.Side) return;
            Color tint = health.Side == ArenaSide.A ? player : opponent;
            if (teamMarker != null)
            {
                teamMarker.GetPropertyBlock(block);
                block.SetColor(BaseColor, tint);
                teamMarker.SetPropertyBlock(block);
            }
            foreach (Renderer renderer in renderers)
            {
                if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (material == null || !material.HasProperty(BaseColor)) continue;
                    renderer.GetPropertyBlock(block, i);
                    Color original = material.GetColor(BaseColor);
                    Color color = original * Color.Lerp(Color.white, tint, strength);
                    color.a = original.a;
                    block.SetColor(BaseColor, color);
                    renderer.SetPropertyBlock(block, i);
                }
            }
            applied = health.Side;
        }
    }
}
