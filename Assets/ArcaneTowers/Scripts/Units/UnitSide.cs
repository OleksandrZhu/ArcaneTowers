using UnityEngine;

namespace ArcaneTowers
{
    public enum ArenaSide { None, A, B }

    public class UnitSide : MonoBehaviour
    {
        public bool IsComputer { get; set; }
        public bool IsAirborne { get; set; }
    }
}
