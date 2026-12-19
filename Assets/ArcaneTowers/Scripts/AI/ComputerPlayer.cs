using UnityEngine;

namespace ArcaneTowers
{
    public class ComputerPlayer : MonoBehaviour
    {
        [SerializeField] private CardSystem cards;
        [SerializeField] private EnergySystem energy;
        [SerializeField] private GameManager match;
        [SerializeField] private Transform leftRoute;
        [SerializeField] private Transform rightRoute;
        [SerializeField, Min(1)] private float interval = 4f;
        private float remaining;

        private void Update()
        {
            if (match == null || match.State != MatchState.Playing) return;
            remaining -= Time.deltaTime;
            if (remaining > 0) return;
            remaining = interval;
            if (cards == null || energy == null) return;

            var available = new System.Collections.Generic.List<int>();
            for (int i = 0; i < CardSystem.HandSize; i++)
            {
                CardData card = cards.GetCard(i);
                if (card != null && energy.CanSpend(card.cost)) available.Add(i);
            }
            if (available.Count == 0) return;
            Transform route = Random.value < 0.5f ? leftRoute : rightRoute;
            if (route == null || route.childCount < 2) return;

            int slot = available[Random.Range(0, available.Count)];
            string label = cards.GetCard(slot).displayName;
            if (!cards.TryPlay(slot)) return;

            var token = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            token.name = label;
            token.GetComponent<Renderer>().material.color = new Color(.72f,.22f,.21f);
            token.transform.position = route.GetChild(route.childCount - 1).position + Vector3.up;
            Destroy(token.GetComponent<Collider>());
            var points = new Transform[route.childCount];
            for (int i = 0; i < points.Length; i++) points[i] = route.GetChild(points.Length - 1 - i);
            token.AddComponent<UnitMovement>().SetRoute(points);
        }
    }
}
