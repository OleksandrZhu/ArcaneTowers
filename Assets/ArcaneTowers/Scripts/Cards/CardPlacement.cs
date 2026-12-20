using System.Collections.Generic;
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
        [SerializeField] private Color playerZoneColor = new Color(.2f, .65f, 1f);
        [SerializeField, Range(0, 1)] private float playerTintOpacity = .15f;
        [SerializeField] private Color computerZoneColor = new Color(1f, .2f, .15f);
        [SerializeField, Range(0, 1)] private float computerTintOpacity = .15f;
        [SerializeField] private Renderer fieldRenderer;
        [SerializeField] private Collider fieldCollider;
        [SerializeField, Min(0)] private float zoneHeight = .05f;
        private readonly List<GameObject> indicators = new List<GameObject>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private Material playerMaterial, computerMaterial;
        private int indicatedSlot = -1;
        private CardData indicatedCard;

        public LaneRoute LeftRoute => leftRoute;
        public LaneRoute RightRoute => rightRoute;

        private void Update()
        {
            if (hud == null || service == null) return;
            if ((Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) ||
                (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
                hud.ClearSelection();

            int slot = hud.SelectedSlot;
            CardData card = hud.Cards != null ? hud.Cards.GetCard(slot) : null;
            if (slot != indicatedSlot || card != indicatedCard)
            {
                ClearIndicators();
                indicatedSlot = slot;
                indicatedCard = card;
                if (card != null) ShowIndicators(card.spell != null);
            }

            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame ||
                slot < 0 || Camera.main == null) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return;
            PlayResult result = service.TryPlay(ArenaSide.A, slot, ray.GetPoint(distance));
            hud.ShowResult(result);
            if (result == PlayResult.Ok) hud.ClearSelection();
        }

        private void ShowIndicators(bool spell)
        {
            if (playerMaterial == null || computerMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) return;
                if (playerMaterial == null) playerMaterial = CreateMaterial(shader, playerZoneColor, playerTintOpacity);
                if (computerMaterial == null) computerMaterial = CreateMaterial(shader, computerZoneColor, computerTintOpacity);
            }

            if (fieldCollider == null && fieldRenderer == null)
            {
                GameObject fieldObject = GameObject.Find("Field");
                if (fieldObject != null)
                {
                    fieldCollider = fieldObject.GetComponent<Collider>();
                    fieldRenderer = fieldObject.GetComponent<Renderer>();
                }
            }
            if (fieldCollider == null && fieldRenderer == null) return;
            Bounds field = fieldCollider != null ? fieldCollider.bounds : fieldRenderer.bounds;
            if (spell)
            {
                AddZone(field, field.min.z, field.max.z, playerMaterial);
                return;
            }

            float playerEnd = float.NegativeInfinity;
            float computerStart = float.PositiveInfinity;
            for (int i = 0; i < service.ZoneCount; i++)
            {
                PlacementZone zone = service.GetZone(i);
                if (zone == null) continue;
                Bounds player = WorldBounds(zone.transform, zone.GetBounds(ArenaSide.A, false));
                Bounds computer = WorldBounds(zone.transform, zone.GetBounds(ArenaSide.B, false));
                playerEnd = Mathf.Max(playerEnd, player.max.z);
                computerStart = Mathf.Min(computerStart, computer.min.z);
            }

            AddZone(field, field.min.z, Mathf.Min(field.max.z, playerEnd), playerMaterial);
            AddZone(field, Mathf.Max(field.min.z, computerStart), field.max.z, computerMaterial);
        }

        private static Bounds WorldBounds(Transform transform, Bounds local)
        {
            Vector3 min = local.min, max = local.max;
            var world = new Bounds(transform.TransformPoint(min), Vector3.zero);
            for (int x = 0; x < 2; x++)
            for (int y = 0; y < 2; y++)
            for (int z = 0; z < 2; z++)
                world.Encapsulate(transform.TransformPoint(new Vector3(
                    x == 0 ? min.x : max.x, y == 0 ? min.y : max.y, z == 0 ? min.z : max.z)));
            return world;
        }

        private static Material CreateMaterial(Shader shader, Color color, float opacity)
        {
            color.a *= opacity;
            return new Material(shader) { color = color };
        }

        private void AddZone(Bounds field, float startZ, float endZ, Material material)
        {
            if (endZ <= startZ) return;
            Vector3 min = new Vector3(field.min.x, field.min.y, startZ);
            Vector3 max = new Vector3(field.max.x, field.max.y, endZ);
            float y = field.max.y + zoneHeight;
            var mesh = new Mesh { name = "PlacementZoneIndicator" };
            mesh.vertices = new[]
            {
                new Vector3(min.x, y, min.z), new Vector3(min.x, y, max.z),
                new Vector3(max.x, y, max.z), new Vector3(max.x, y, min.z)
            };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            var indicator = new GameObject("PlacementZoneIndicator", typeof(MeshFilter), typeof(MeshRenderer));
            indicator.GetComponent<MeshFilter>().sharedMesh = mesh;
            indicator.GetComponent<MeshRenderer>().sharedMaterial = material;
            indicators.Add(indicator);
            meshes.Add(mesh);
        }

        private void ClearIndicators()
        {
            foreach (GameObject indicator in indicators) if (indicator != null) Destroy(indicator);
            foreach (Mesh mesh in meshes) if (mesh != null) Destroy(mesh);
            indicators.Clear();
            meshes.Clear();
        }

        private void OnDisable()
        {
            ClearIndicators();
            indicatedSlot = -1;
            indicatedCard = null;
        }

        private void OnDestroy()
        {
            if (playerMaterial != null) Destroy(playerMaterial);
            if (computerMaterial != null) Destroy(computerMaterial);
        }
    }
}
