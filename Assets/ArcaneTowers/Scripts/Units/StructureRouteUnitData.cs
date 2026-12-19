using UnityEngine;

namespace ArcaneTowers
{
    public abstract class StructureRouteUnitData : UnitData
    {
        public override InteractionMode Mode => InteractionMode.StructuresOnly;
    }
}
