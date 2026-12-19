using UnityEngine;

namespace ArcaneTowers
{
    [CreateAssetMenu(menuName = "Arcane Towers/Healing Spell")]
    public class HealingSpellData : SpellData
    {
        [Min(1)] public int amount = 250;
        [Min(1)] public float radius = 4f;

        public override void Cast(Vector3 position, bool computer)
        {
            HealingSpell.Apply(position, radius, amount, computer);
        }
    }
}
