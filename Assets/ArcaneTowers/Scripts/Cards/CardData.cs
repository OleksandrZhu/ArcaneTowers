using UnityEngine;

namespace ArcaneTowers
{
    [CreateAssetMenu(menuName = "Arcane Towers/Card")]
    public class CardData : ScriptableObject
    {
        public string displayName;
        [Min(1)] public int cost = 3;
        public Sprite icon;
        public UnitData unit;
        public SpellData spell;

        public Color accent = new Color(.12f,.2f,.3f,1f);
    }
}
