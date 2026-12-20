using UnityEngine;

namespace ArcaneTowers
{
    public enum ArenaSide { None, A, B }

    public class Unit : MonoBehaviour
    {
        public UnitData Data { get; private set; }
        public bool IsFlying => Data != null && Data.isFlying;

        public void Initialize(UnitData data) => Data = data;
    }
}
