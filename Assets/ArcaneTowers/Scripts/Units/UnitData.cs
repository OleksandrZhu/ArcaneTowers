using System;
using UnityEngine;

namespace ArcaneTowers
{
    [Flags]
    public enum TargetMask
    {
        None = 0,
        GroundUnits = 1 << 0,
        AirUnits = 1 << 1,
        Buildings = 1 << 2
    }

    [CreateAssetMenu(menuName = "Arcane Towers/Unit")]
    public class UnitData : ScriptableObject
    {
        public string displayName;
        [Min(1)] public int maxHp = 500;
        [Min(0.1f)] public float speed = 2f;
        public GameObject prefab;
        public bool isFlying;
        public TargetMask targets = TargetMask.GroundUnits | TargetMask.Buildings;
        [Min(1)] public int attackDamage = 100;
        [Min(0.1f)] public float attackRange = 1.5f;
        [Min(0.1f)] public float attackInterval = 1f;
        [Min(0.1f)] public float detectionRadius = 7f;
        [Min(0f)] public float spawnClearance = 0.1f;
        [Min(0f)] public float flyingSpawnOffset = 1.5f;
        public AudioClip[] attackSounds;
        public bool useAttackBeam = true;
        public GameObject hitVfx;
    }
}
