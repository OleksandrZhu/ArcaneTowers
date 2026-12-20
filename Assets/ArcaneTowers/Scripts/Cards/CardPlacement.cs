using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace ArcaneTowers
{
    public class CardPlacement : MonoBehaviour
    {
        [SerializeField] private MatchHud hud;
        [SerializeField] private CardPlayService service;
        [SerializeField] private LaneRoute leftRoute;
        [SerializeField] private LaneRoute rightRoute;

        public LaneRoute LeftRoute => leftRoute;
        public LaneRoute RightRoute => rightRoute;

        private void Update()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame ||
                hud == null || service == null || hud.SelectedSlot < 0 || Camera.main == null) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return;
            if (service.TryPlay(ArenaSide.A, hud.SelectedSlot, ray.GetPoint(distance)) == PlayResult.Ok)
                hud.ClearSelection();
        }
    }
}
