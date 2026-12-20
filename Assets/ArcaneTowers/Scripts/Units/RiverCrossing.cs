using UnityEngine;

namespace ArcaneTowers
{
    public static class RiverCrossing
    {
        public const float HalfWidth = 0.75f;

        public static int Bank(float z) => z < -HalfWidth ? -1 : z > HalfWidth ? 1 : 0;

        public static bool OppositeBanks(Vector3 a, Vector3 b) => Bank(a.z) * Bank(b.z) == -1;

        public static float NearestBridgeX(float x, LaneRoute fallback)
        {
            float result = fallback != null ? fallback.GetBridgeX() : x;
            float distance = Mathf.Abs(result - x);
            foreach (LaneRoute route in LaneRoute.Active)
            {
                if (route == null) continue;
                float bridgeX = route.GetBridgeX();
                float candidate = Mathf.Abs(bridgeX - x);
                if (candidate < distance)
                {
                    result = bridgeX;
                    distance = candidate;
                }
            }
            return result;
        }
    }
}
