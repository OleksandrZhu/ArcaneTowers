using UnityEngine;

namespace ArcaneTowers
{
    [CreateAssetMenu(menuName = "Arcane Towers/Air Adaptive Unit")]
    public class AirAdaptiveUnitData : AdaptiveUnitData { public override bool IsAirborne => true; }
}