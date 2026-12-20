using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace ArcaneTowers
{
    public class CardPlacement : MonoBehaviour
    {
        [SerializeField] private MatchHud hud;
        [SerializeField] private CardSystem cards;
        [SerializeField] private LaneRoute leftRoute;
        [SerializeField] private LaneRoute rightRoute;

        private void Update()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame ||
                hud == null || cards == null || hud.SelectedSlot < 0 || Camera.main == null) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return;
            Vector3 position = ray.GetPoint(distance);
            CardData selected = cards.GetCard(hud.SelectedSlot);
            if (selected != null && selected.spell != null)
            {
                if (Mathf.Abs(position.x) <= 12 && Mathf.Abs(position.z) <= 17 && cards.TryPlay(hud.SelectedSlot))
                {
                    selected.spell.Cast(position, false);
                    hud.ClearSelection();
                }
                return;
            }
            if (position.z < -15 || position.z > -2 || Mathf.Abs(position.x) > 11) return;
            LaneRoute route = position.x < 0 ? leftRoute : rightRoute;
            if (route == null) return;
            Transform[] points = route.GetWaypoints(ArenaSide.A);
            if (points.Length == 0 || points[0] == null) return;
            CardData card = cards.GetCard(hud.SelectedSlot);
            if (card == null || card.unit == null || card.unit.prefab == null) return;
            if (!cards.TryPlay(hud.SelectedSlot)) return;
            UnitFactory.Spawn(card.unit, new Vector3(points[0].position.x, 1, position.z),
                route);
            hud.ClearSelection();
        }
    }
}
