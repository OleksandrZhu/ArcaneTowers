using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace ArcaneTowers
{
    public class CardPlacement : MonoBehaviour
    {
        [SerializeField] private MatchHud hud;
        [SerializeField] private CardSystem cards;
        [SerializeField] private Transform leftRoute;
        [SerializeField] private Transform rightRoute;

        private void Update()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame ||
                hud == null || cards == null || hud.SelectedSlot < 0 || Camera.main == null) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return;
            Vector3 position = ray.GetPoint(distance);
            CardData selected = cards.GetCard(hud.SelectedSlot);
            if (selected != null && selected.isHealingSpell)
            {
                if (Mathf.Abs(position.x) <= 12 && Mathf.Abs(position.z) <= 17 && cards.TryPlay(hud.SelectedSlot))
                {
                    HealingSpell.Apply(position, selected.healRadius, selected.healAmount, false);
                    hud.ClearSelection();
                }
                return;
            }
            if (position.z < -15 || position.z > -2 || Mathf.Abs(position.x) > 11) return;
            Transform route = position.x < 0 ? leftRoute : rightRoute;
            if (route == null || route.childCount < 4) return;
            CardData card = cards.GetCard(hud.SelectedSlot);
            if (card == null || card.unit == null || card.unit.prefab == null) return;
            if (!cards.TryPlay(hud.SelectedSlot)) return;
            var points = new System.Collections.Generic.List<Transform>();
            foreach (Transform point in route)
                if (point.position.z > position.z + 0.05f) points.Add(point);
            UnitFactory.Spawn(card.unit, new Vector3(route.GetChild(0).position.x, 1, position.z), points.ToArray());
            hud.ClearSelection();
        }
    }
}