using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers.Editor
{
    public static class RiverAndBridgesSetup
    {
        private const string ArenaPath = "Assets/ArcaneTowers/Scenes/Arena.unity";
        private const float SurfaceOffset = 0.04f;
        private const float SurfaceThickness = 0.02f;
        private const float BridgeWidth = 1.5f;
        private const float BridgeBankOverlap = 0.2f;

        [MenuItem("Arcane Towers/Set Up River and Bridges")]
        public static void Apply()
        {
            Scene scene = SceneManager.GetSceneByPath(ArenaPath);
            bool opened = !scene.isLoaded;
            if (!opened && scene.isDirty)
                throw new InvalidOperationException("Save Arena before setting up the river.");
            if (opened) scene = EditorSceneManager.OpenScene(ArenaPath, OpenSceneMode.Additive);
            try
            {
                Transform arena = Find(scene, "Arena")?.transform;
                GameObject field = arena != null && arena.Find("Field") != null
                    ? arena.Find("Field").gameObject : Find(scene, "Field");
                Renderer fieldRenderer = field != null ? field.GetComponentInChildren<Renderer>(true) : null;
                LaneRoute left = FindRoute(scene, "RouteLeft");
                LaneRoute right = FindRoute(scene, "RouteRight");
                if (fieldRenderer == null)
                    throw new InvalidOperationException("Arena/Field renderer is missing.");
                if (left == null || right == null)
                    throw new InvalidOperationException("LaneRoute components on RouteLeft or RouteRight are missing.");

                Bounds bounds = fieldRenderer.bounds;
                Material water = GetMaterial("RiverWater", new Color(0.08f, 0.55f, 0.68f));
                Material wood = GetMaterial("BridgeWood", new Color(0.46f, 0.28f, 0.13f));
                float surface = bounds.max.y + SurfaceOffset;
                SetSurface(scene, "River",
                    new Vector3(bounds.center.x, surface - SurfaceThickness / 2f, 0),
                    new Vector3(bounds.size.x, SurfaceThickness, RiverCrossing.HalfWidth * 2f), water);
                float bridgeTop = surface + SurfaceThickness;
                Vector3 bridgeSize = new Vector3(BridgeWidth, SurfaceThickness,
                    (RiverCrossing.HalfWidth + BridgeBankOverlap) * 2f);
                SetSurface(scene, "Bridge_L", new Vector3(left.GetBridgeX(), bridgeTop - SurfaceThickness / 2f, 0),
                    bridgeSize, wood);
                SetSurface(scene, "Bridge_R", new Vector3(right.GetBridgeX(), bridgeTop - SurfaceThickness / 2f, 0),
                    bridgeSize, wood);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameObject Find(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root;
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    if (child.name == name) return child.gameObject;
            }
            return null;
        }

        private static LaneRoute FindRoute(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (LaneRoute route in root.GetComponentsInChildren<LaneRoute>(true))
                    if (route.name == name) return route;
            }
            return null;
        }

        private static Material GetMaterial(string name, Color color)
        {
            string path = "Assets/ArcaneTowers/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader is missing.");
            material = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void SetSurface(Scene scene, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject surface = Find(scene, name);
            if (surface == null)
            {
                surface = GameObject.CreatePrimitive(PrimitiveType.Cube);
                surface.name = name;
                SceneManager.MoveGameObjectToScene(surface, scene);
                UnityEngine.Object.DestroyImmediate(surface.GetComponent<Collider>());
            }
            surface.transform.SetPositionAndRotation(position, Quaternion.identity);
            surface.transform.localScale = size;
            surface.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
