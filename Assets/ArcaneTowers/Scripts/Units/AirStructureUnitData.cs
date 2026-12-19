using UnityEngine;

namespace ArcaneTowers
{
    [CreateAssetMenu(menuName = "Arcane Towers/Air Structure Route Unit")]
    public class AirStructureUnitData : StructureRouteUnitData { public override bool IsAirborne => true; }
}