using UnityEngine;

namespace ArcaneTowers
{
    public enum ArenaSide { None, A, B }

    public class Unit : MonoBehaviour
    {
        public UnitData Data { get; private set; }
        public bool IsFlying => Data != null && Data.isFlying;
        public bool SuppressAttackEffects => Data != null &&
            (Data.displayName == "Knight" || Data.displayName == "Golem" || Data.displayName == "Dragon");

        public void Initialize(UnitData data) => Data = data;
    }
}
