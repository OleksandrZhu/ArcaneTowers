using UnityEngine;

namespace ArcaneTowers
{
    public abstract class SpellData : ScriptableObject
    {
        public abstract void Cast(Vector3 position, ArenaSide side);
    }
}
