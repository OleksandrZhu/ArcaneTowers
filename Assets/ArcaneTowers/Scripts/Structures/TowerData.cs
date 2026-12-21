using UnityEngine;
using UnityEngine.Serialization;

namespace ArcaneTowers
{
    [CreateAssetMenu(menuName = "Arcane Towers/Tower")]
    public sealed class TowerData : ScriptableObject
    {
        [Min(.1f)] public float range = 8f;
        [Min(.1f)] public float interval = 1f;
        [FormerlySerializedAs("power"), Min(1)] public int damage = 75;
        public VisualProjectile projectilePrefab;
        public AudioClip[] shotSfx;
        public AudioClip[] hitSfx;
        [Min(0)] public float turretTurnSpeed = 180f;
    }
}
