using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ArcaneTowers.Editor
{
    public class ArenaSurfaceSetup : EditorWindow
    {
        private const string ArenaPath = "Assets/ArcaneTowers/Scenes/Arena.unity";
        private const string Output = "Assets/ArcaneTowers/";
        private const string Models = Output + "Art/Models/Environments/";
        private const string ArenaMaterials = Output + "Art/Materials/Arena/";
        private const string ArenaMeshes = Output + "Art/Meshes/";
        private const int TextureSize = 2;
        private const float QuarterTurn = 90f;

        [SerializeField, Min(0.01f)] private float placementCellSize = 1f;
        [SerializeField, Min(0.01f)] private float bankWidth = 0.3f;
        [SerializeField, Min(0.01f)] private float bridgeWidth = 1.5f;
        [SerializeField, Min(0.001f)] private float surfaceOffset = 0.02f;
        [SerializeField, Min(0.001f)] private float riverHeight = 0.04f;
        [SerializeField, Min(0.001f)] private float bridgeHeight = 0.12f;
        [SerializeField, Min(0f)] private float bridgeOverlap = 0.2f;
        [SerializeField] private Color lightGreen = new Color(0.32f, 0.60f, 0.25f);
        [SerializeField] private Color darkGreen = new Color(0.25f, 0.49f, 0.19f);
        [SerializeField] private bool rotateRiverAfterAlignment = false;
        [SerializeField] private bool rotateBridgeAfterAlignment = false;
        [SerializeField] private Color bankColor = new Color(0.55f, 0.43f, 0.24f);

        [MenuItem("Arcane Towers/Set Up Arena Surfaces")]
        public static void Open() => GetWindow<ArenaSurfaceSetup>("Arena Surfaces");

        private void OnGUI()
        {
            var settings = new SerializedObject(this);
            var property = settings.GetIterator();
            if (property.NextVisible(true))
            {
                do
                {
                    if (property.name != "m_Script") EditorGUILayout.PropertyField(property, true);
                } while (property.NextVisible(false));
            }
            settings.ApplyModifiedProperties();
            if (GUILayout.Button("Apply to Arena")) Apply();
        }

        private void Apply()
        {
            Scene scene = SceneManager.GetSceneByPath(ArenaPath);
            bool opened = !scene.isLoaded;
            if (!opened && scene.isDirty)
            {
                Debug.LogError("Save Arena before setting up surfaces.");
                return;
            }
            if (opened) scene = EditorSceneManager.OpenScene(ArenaPath, OpenSceneMode.Additive);
            try
            {
                GameObject field = Find(scene, "Field");
                var fieldRenderer = field != null ? field.GetComponent<Renderer>() : null;
                var fieldCollider = field != null ? field.GetComponent<Collider>() : null;
                LaneRoute left = Find(scene, "RouteLeft")?.GetComponent<LaneRoute>();
                LaneRoute right = Find(scene, "RouteRight")?.GetComponent<LaneRoute>();
                if (fieldRenderer == null || fieldCollider == null || left == null || right == null)
                    throw new InvalidOperationException("Field renderer, collider or lane routes are missing.");
                Bounds bounds = fieldCollider.bounds;
                if (bounds.size.x <= 0 || bounds.size.z <= 0)
                    throw new InvalidOperationException("Field bounds are empty.");

                ArenaBounds arenaBounds = field.GetComponent<ArenaBounds>();
                if (arenaBounds == null) arenaBounds = Undo.AddComponent<ArenaBounds>(field);
                arenaBounds.Configure(fieldCollider);
                float width = arenaBounds.PlayableWidth;
                if (width <= 0)
                    throw new InvalidOperationException("Field is too narrow to trim.");
                Vector3 center = bounds.center;
                center.x = 0;
                Vector3 size = bounds.size;
                size.x = width;
                var surfaceBounds = new Bounds(center, size);
                ValidateContents(scene, left, right, surfaceBounds);

                // Check existing objects before changing any scene transforms.
                foreach (string name in new[] { "River", "Bridge_L", "Bridge_R", "Arena Surface", "Bank_N", "Bank_S" })
                {
                    GameObject existing = Find(scene, name);
                    if (existing == null) continue;
                    foreach (Collider collider in existing.GetComponentsInChildren<Collider>(true))
                    {
                        if (name == "Arena Surface" && collider.gameObject == existing && collider is MeshCollider)
                            continue;
                        throw new InvalidOperationException("Visual object has a collider: " + name);
                    }
                }

                Mesh river = PrepareMesh("tile-river-straight", false);
                Mesh bridge = PrepareMesh("tile-river-bridge", true);
                Material checker = GetChecker(surfaceBounds);
                Material bank = GetColorMaterial("ArenaBank", bankColor);
                float top = bounds.max.y + surfaceOffset;
                float riverWidth = RiverCrossing.HalfWidth * 2f;

                GameObject surface = GetVisual(scene, "Arena Surface", null, checker);
                surface.transform.SetPositionAndRotation(
                    new Vector3(0, top, bounds.center.z), Quaternion.Euler(QuarterTurn, 0, 0));
                surface.transform.localScale = new Vector3(width, bounds.size.z, 1);
                fieldRenderer.enabled = false;

                Fit(scene, "River", river, new Vector3(0, top + surfaceOffset, 0),
                    new Vector3(width, riverHeight, riverWidth), false);
                float bridgeLength = riverWidth + bridgeOverlap * 2f;
                float bridgeBottom = top + surfaceOffset + riverHeight;
                Fit(scene, "Bridge_L", bridge, new Vector3(left.GetBridgeX(), bridgeBottom, 0),
                    new Vector3(bridgeWidth, bridgeHeight, bridgeLength), true);
                Fit(scene, "Bridge_R", bridge, new Vector3(right.GetBridgeX(), bridgeBottom, 0),
                    new Vector3(bridgeWidth, bridgeHeight, bridgeLength), true);
                SetBank(scene, "Bank_N", bank, 0, RiverCrossing.HalfWidth + bankWidth / 2f,
                    top + surfaceOffset, width, bankWidth);
                SetBank(scene, "Bank_S", bank, 0, -RiverCrossing.HalfWidth - bankWidth / 2f,
                    top + surfaceOffset, width, bankWidth);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("Arena surfaces updated. River and bridges use the existing lane routes.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameObject Find(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    if (child.name == name) return child.gameObject;
            return null;
        }

        private void ValidateContents(Scene scene, LaneRoute left, LaneRoute right, Bounds bounds)
        {
            foreach (LaneRoute route in new[] { left, right })
            {
                foreach (Transform waypoint in route.GetWaypoints(ArenaSide.A))
                    if (waypoint != null && !WithinWidth(waypoint.position.x, waypoint.position.x, bounds))
                        throw new InvalidOperationException("Waypoint outside the new field: " + waypoint.name);

                float bridgeX = route.GetBridgeX();
                if (!WithinWidth(bridgeX - bridgeWidth / 2f, bridgeX + bridgeWidth / 2f, bounds))
                    throw new InvalidOperationException("Bridge outside the new field: " + route.name);
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Health structure in root.GetComponentsInChildren<Health>(true))
            {
                if (!WithinWidth(structure.transform.position.x, structure.transform.position.x, bounds))
                    throw new InvalidOperationException("Structure outside the new field: " + structure.name);
                foreach (Collider collider in structure.GetComponentsInChildren<Collider>(true))
                    if (collider.enabled && collider.gameObject.activeInHierarchy &&
                        !WithinWidth(collider.bounds.min.x, collider.bounds.max.x, bounds))
                        throw new InvalidOperationException("Structure collider outside the new field: " + structure.name);
                foreach (Renderer renderer in structure.GetComponentsInChildren<Renderer>(true))
                    if (renderer.enabled && renderer.gameObject.activeInHierarchy &&
                        !WithinWidth(renderer.bounds.min.x, renderer.bounds.max.x, bounds))
                        throw new InvalidOperationException("Structure visual outside the new field: " + structure.name);
            }
        }

        private static bool WithinWidth(float min, float max, Bounds bounds) =>
            min >= bounds.min.x && max <= bounds.max.x;

        private static GameObject GetVisual(Scene scene, string name, Mesh mesh, Material material)
        {
            GameObject go = Find(scene, name);
            if (go == null)
            {
                go = new GameObject(name);
                SceneManager.MoveGameObjectToScene(go, scene);
            }
            // Unity objects can compare equal to null even when the managed reference exists.
            var filter = go.GetComponent<MeshFilter>();
            if (filter == null) filter = go.AddComponent<MeshFilter>();
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null) renderer = go.AddComponent<MeshRenderer>();
            if (name == "Arena Surface")
            {
                var collider = go.GetComponent<MeshCollider>();
                if (collider != null) Object.DestroyImmediate(collider);
            }
            if (mesh == null)
            {
                GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                mesh = quad.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(quad);
            }
            filter.sharedMesh = mesh;
            renderer.sharedMaterial = material;
            renderer.enabled = true;
            return go;
        }

        private Material GetChecker(Bounds bounds)
        {
            string path = ArenaMaterials + "ArenaChecker.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
                texture.name = "ArenaChecker";
                AssetDatabase.CreateAsset(texture, path);
            }
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.SetPixels(new[] { lightGreen, darkGreen, darkGreen, lightGreen });
            texture.Apply();
            EditorUtility.SetDirty(texture);
            Material material = GetColorMaterial("ArenaChecker", Color.white);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", new Vector2(
                bounds.size.x / (TextureSize * placementCellSize),
                bounds.size.z / (TextureSize * placementCellSize)));
            // Anchor the checker to world X = 0 so trimming preserves the grid phase.
            material.SetTextureOffset("_BaseMap", new Vector2(
                bounds.min.x / (TextureSize * placementCellSize), 0));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material GetColorMaterial(string name, Color color)
        {
            string path = (name == "ArenaChecker" ? ArenaMaterials : Output) + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) throw new InvalidOperationException("URP Lit is missing.");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        private Mesh PrepareMesh(string name, bool alongZ)
        {
            string path = Models + name + ".fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) throw new InvalidOperationException("Missing model: " + path);
            var parts = new List<CombineInstance>();
            var materials = new List<Material>();
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (filter.sharedMesh == null || renderer == null) continue;
                for (int i = 0; i < filter.sharedMesh.subMeshCount; i++)
                {
                    parts.Add(new CombineInstance {
                        mesh = filter.sharedMesh, subMeshIndex = i,
                        transform = model.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix
                    });
                    var slots = renderer.sharedMaterials;
                    materials.Add(i < slots.Length && slots[i] != null ? slots[i] :
                        GetColorMaterial(alongZ ? "ArenaBridge" : "ArenaWater", alongZ ? new Color(0.46f, 0.28f, 0.13f) : new Color(0.08f, 0.55f, 0.68f)));
                }
            }
            if (parts.Count == 0) throw new InvalidOperationException("No meshes: " + path);
            var combined = new Mesh { name = name + "_Arena", indexFormat = IndexFormat.UInt32 };
            combined.CombineMeshes(parts.ToArray(), false, true);
            combined.RecalculateBounds();
            Bounds b = combined.bounds;
            if (b.size.x <= 0 || b.size.y <= 0 || b.size.z <= 0)
                throw new InvalidOperationException("Model has empty bounds: " + path);
            bool longZ = b.size.z > b.size.x;
            bool rotate = (longZ != alongZ) ^ (alongZ ? rotateBridgeAfterAlignment : rotateRiverAfterAlignment);
            Debug.Log(name + " source bounds " + b + ", rotate 90°: " + rotate);
            if (rotate)
            {
                combined.RecalculateBounds();
                var vertices = combined.vertices;
                Quaternion rotation = Quaternion.Euler(0, QuarterTurn, 0);
                for (int i = 0; i < vertices.Length; i++) vertices[i] = rotation * vertices[i];
                combined.vertices = vertices;
                var normals = combined.normals;
                for (int i = 0; i < normals.Length; i++) normals[i] = rotation * normals[i];
                combined.normals = normals;
                var tangents = combined.tangents;
                for (int i = 0; i < tangents.Length; i++)
                {
                    Vector3 v = rotation * new Vector3(tangents[i].x, tangents[i].y, tangents[i].z);
                    tangents[i] = new Vector4(v.x, v.y, v.z, tangents[i].w);
                }
                if (tangents.Length > 0) combined.tangents = tangents;
                combined.RecalculateBounds();
            }
            string meshPath = ArenaMeshes + name + "_Arena.asset";
            Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (saved == null)
            {
                saved = combined;
                AssetDatabase.CreateAsset(saved, meshPath);
            }
            else
            {
                EditorUtility.CopySerialized(combined, saved);
                Object.DestroyImmediate(combined);
                EditorUtility.SetDirty(saved);
            }
            // Preserve source material slots on the single scene renderer.
            SourceMaterials[name] = materials.ToArray();
            return saved;
        }

        private static readonly Dictionary<string, Material[]> SourceMaterials = new Dictionary<string, Material[]>();

        private static void Fit(Scene scene, string name, Mesh mesh, Vector3 bottom, Vector3 size, bool alongZ)
        {
            GameObject go = GetVisual(scene, name, mesh, null);
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null)
                throw new InvalidOperationException("MeshRenderer is missing on " + name);
            string source = alongZ ? "tile-river-bridge" : "tile-river-straight";
            renderer.sharedMaterials = SourceMaterials[source];
            Bounds b = mesh.bounds;
            Vector3 scale = new Vector3(size.x / b.size.x, size.y / b.size.y, size.z / b.size.z);
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = scale;
            go.transform.position = bottom - Vector3.Scale(scale, new Vector3(b.center.x, b.min.y, b.center.z));
        }

        private static void SetBank(Scene scene, string name, Material material, float x, float z, float y, float width, float stripWidth)
        {
            var go = GetVisual(scene, name, null, material);
            // Width is the field span along X. The strip thickness is along Z.
            go.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(QuarterTurn, 0, 0));
            go.transform.localScale = new Vector3(width, stripWidth, 1);
        }
    }
}




