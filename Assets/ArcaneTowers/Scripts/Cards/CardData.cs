using UnityEngine;

namespace ArcaneTowers
{
    [CreateAssetMenu(menuName = "Arcane Towers/Card")]
    public class CardData : ScriptableObject
    {
        public string displayName;
        [Min(1)] public int cost = 3;
        public Sprite icon;
    }
}
