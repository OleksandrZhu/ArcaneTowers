using UnityEngine;

namespace ArcaneTowers
{
    public static class UnitCollisionLayers
    {
        public const string Ground = "GroundUnits";
        public const string Air = "AirUnits";

        public static int GetLayer(bool flying) => LayerMask.NameToLayer(flying ? Air : Ground);

        public static bool ConfigureMatrix()
        {
            int ground = GetLayer(false);
            int air = GetLayer(true);
            if (ground < 0 || air < 0) return false;
            if (!Physics.GetIgnoreLayerCollision(ground, air)) Physics.IgnoreLayerCollision(ground, air, true);
            if (!Physics.GetIgnoreLayerCollision(ground, ground)) Physics.IgnoreLayerCollision(ground, ground, true);
            if (!Physics.GetIgnoreLayerCollision(air, air)) Physics.IgnoreLayerCollision(air, air, true);
            return true;
        }

        public static void Assign(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
                collider.gameObject.layer = layer;
        }
    }
}
