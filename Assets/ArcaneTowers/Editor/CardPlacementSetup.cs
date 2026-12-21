using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers.Editor
{
    public static class CardPlacementSetup
    {
        private const string ArenaPath = "Assets/ArcaneTowers/Scenes/Arena.unity";

        [MenuItem("Arcane Towers/Set Up Card Placement")]
        public static void Apply()
        {
            Scene scene = SceneManager.GetSceneByPath(ArenaPath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ArenaPath, OpenSceneMode.Additive);
            try
            {
                CardPlacement placement = Find<CardPlacement>(scene);
                AIController computer = Find<AIController>(scene);
                GameManager match = Find<GameManager>(scene);
                MatchHud hud = Find<MatchHud>(scene);
                if (placement == null || computer == null || match == null || hud == null ||
                    hud.Cards == null || placement.LeftRoute == null || placement.RightRoute == null)
                    throw new System.InvalidOperationException("Arena references are incomplete.");

                GameObject field = FindObject(scene, "Field");
                Collider fieldCollider = field != null ? field.GetComponentInChildren<Collider>(true) : null;
                if (fieldCollider == null)
                    throw new System.InvalidOperationException(field == null
                        ? "Field object was not found in the Arena scene."
                        : "Field and its children have no Collider component.");
                ArenaBounds arenaBounds = field.GetComponent<ArenaBounds>();
                if (arenaBounds == null) arenaBounds = Undo.AddComponent<ArenaBounds>(field);
                arenaBounds.Configure(fieldCollider);

                var computerObject = new SerializedObject(computer);
                var computerCards = computerObject.FindProperty("cards").objectReferenceValue as CardSystem;
                if (computerCards == null)
                    throw new System.InvalidOperationException("Computer cards are missing.");

                CardPlayService service = Find<CardPlayService>(scene);
                if (service == null)
                {
                    var go = new GameObject("CardPlayService");
                    SceneManager.MoveGameObjectToScene(go, scene);
                    service = go.AddComponent<CardPlayService>();
                }

                PlacementZone left = GetZone(scene, "PlacementZoneLeft", placement.LeftRoute, true);
                PlacementZone right = GetZone(scene, "PlacementZoneRight", placement.RightRoute, false);
                var serviceObject = new SerializedObject(service);
                serviceObject.FindProperty("match").objectReferenceValue = match;
                serviceObject.FindProperty("playerCards").objectReferenceValue = hud.Cards;
                serviceObject.FindProperty("computerCards").objectReferenceValue = computerCards;
                SerializedProperty zones = serviceObject.FindProperty("zones");
                zones.arraySize = 2;
                zones.GetArrayElementAtIndex(0).objectReferenceValue = left;
                zones.GetArrayElementAtIndex(1).objectReferenceValue = right;
                serviceObject.ApplyModifiedProperties();

                var placementObject = new SerializedObject(placement);
                placementObject.FindProperty("service").objectReferenceValue = service;
                placementObject.FindProperty("arenaBounds").objectReferenceValue = arenaBounds;
                placementObject.ApplyModifiedProperties();
                foreach (PlacementZone zone in new[] { left, right })
                    zone.ConfigureArenaBounds(arenaBounds);
                computerObject.FindProperty("service").objectReferenceValue = service;
                var golem = computerObject.FindProperty("golem");
                if (golem.objectReferenceValue == null)
                    golem.objectReferenceValue = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/ArcaneTowers/Data/Units/Golem.asset");
                computerObject.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static PlacementZone GetZone(Scene scene, string name, LaneRoute route, bool left)
        {
            PlacementZone zone = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name) zone = root.GetComponent<PlacementZone>();
                if (zone != null) break;
            }
            if (zone == null)
            {
                var go = new GameObject(name);
                SceneManager.MoveGameObjectToScene(go, scene);
                zone = go.AddComponent<PlacementZone>();
                var initial = new SerializedObject(zone);
                float sign = left ? -1f : 1f;
                initial.FindProperty("playerBounds").boundsValue =
                    new Bounds(new Vector3(sign * 5.5f, 1, -8.5f), new Vector3(11, 2, 13));
                initial.FindProperty("computerBounds").boundsValue =
                    new Bounds(new Vector3(sign * 5.5f, 1, 8.5f), new Vector3(11, 2, 13));
                initial.FindProperty("fieldBounds").boundsValue =
                    new Bounds(new Vector3(sign * 6, 0, 0), new Vector3(12, 2, 34));
                initial.ApplyModifiedProperties();
            }
            var serialized = new SerializedObject(zone);
            serialized.FindProperty("route").objectReferenceValue = route;
            serialized.ApplyModifiedProperties();
            return zone;
        }

        private static T Find<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }

        private static GameObject FindObject(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == name) return child.gameObject;
                }
            }
            return null;
        }
    }
}
