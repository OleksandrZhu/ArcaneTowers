using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ArcaneTowers.Editor
{
    public class TowerVisualSetup : EditorWindow
    {
        private const string Root = "Assets/ArcaneTowers";
        private const string Arena = Root + "/Scenes/Arena.unity";
        private const string Models = Root + "/Art/Models";
        private const string Output = Root + "/Prefabs/Projectiles";
        private const string MaterialPath = Root + "/Art/Materials/TowerVisual.mat";
        private const string VisualName = "TowerVisual";
        private static readonly string[] Names =
        {
            "PlayerTower_L", "PlayerTower_R", "EnemyTower_L", "EnemyTower_R",
            "PlayerFortress", "EnemyFortress"
        };

        [SerializeField, Range(.1f, .95f)] private float baseHeight = .78f;
        [SerializeField, Range(.1f, 1.5f)] private float turretWidth = .75f;
        [SerializeField, Range(.05f, .7f)] private float turretHeight = .25f;
        [SerializeField, Range(0, 1)] private float muzzleHeight = .6f;
        [SerializeField, Min(.01f)] private float arrowLength = .65f;
        [SerializeField, Min(.01f)] private float cannonballSize = .4f;

        [MenuItem("Arcane Towers/Set Up Tower Visuals and Projectiles")]
        public static void Open() => GetWindow<TowerVisualSetup>("Tower Visuals");

        private void OnGUI()
        {
            var settings = new SerializedObject(this);
            var property = settings.GetIterator();
            if (property.NextVisible(true))
            {
                do
                {
                    if (property.name != "m_Script") EditorGUILayout.PropertyField(property);
                } while (property.NextVisible(false));
            }
            settings.ApplyModifiedProperties();
            if (GUILayout.Button("Apply to Arena")) Apply();
        }

        private void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode first.");
            Scene scene = SceneManager.GetSceneByPath(Arena);
            bool opened = !scene.isLoaded;
            if (!opened && scene.isDirty)
                throw new InvalidOperationException("Save Arena before applying tower visuals.");
            var round = Model("/Towers/tower-round-build-b.fbx");
            var square = Model("/Towers/tower-square-build-a.fbx");
            var ballista = Model("/Weapons/weapon-ballista.fbx");
            var cannon = Model("/Weapons/weapon-cannon.fbx");
            var arrow = Model("/Weapons/weapon-ammo-arrow.fbx");
            var ball = Model("/Weapons/weapon-ammo-cannonball.fbx");
            if (opened) scene = EditorSceneManager.OpenScene(Arena, OpenSceneMode.Additive);
            try
            {
                var towers = new GameObject[Names.Length];
                for (int i = 0; i < Names.Length; i++)
                {
                    towers[i] = Find(scene, Names[i]);
                    if (towers[i] == null || towers[i].GetComponent<Tower>() == null ||
                        towers[i].GetComponent<Renderer>() == null)
                        throw new InvalidOperationException("Tower is missing: " + Names[i]);
                }

                Material material = GetMaterial();
                EnsureFolder(Root + "/Prefabs", "Projectiles");
                // The same FBX axis conversion applies to the arrow and ballista exports.
                Quaternion arrowCorrection = ForwardCorrection(ballista, scene);
                Quaternion cannonCorrection = ForwardCorrection(cannon, scene);
                VisualProjectile arrowPrefab = Projectile(arrow, arrowCorrection, arrowLength,
                    Output + "/Arrow.prefab", material, scene);
                VisualProjectile ballPrefab = Projectile(ball, Quaternion.identity, cannonballSize,
                    Output + "/Cannonball.prefab", material, scene);

                for (int i = 0; i < towers.Length; i++)
                {
                    GameObject tower = towers[i];
                    bool main = Names[i].Contains("Fortress");
                    Bounds bounds = tower.GetComponent<Renderer>().bounds;
                    RemoveChild(tower.transform, VisualName);
                    RemoveChild(tower.transform, "ArenaArtVisual");
                    var visual = new GameObject(VisualName);
                    visual.transform.SetParent(tower.transform, false);
                    visual.transform.localScale = InverseScale(tower.transform.lossyScale);
                    visual.transform.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                    visual.transform.rotation = Quaternion.identity;

                    float height = bounds.size.y * baseHeight;
                    var baseSize = new Vector3(bounds.size.x, height, bounds.size.z);
                    GameObject baseModel = Instance(main ? square : round, visual.transform, material, Quaternion.identity);
                    FitAtBottom(baseModel, visual.transform.position, baseSize);

                    var turret = new GameObject("Turret").transform;
                    turret.SetParent(visual.transform, false);
                    turret.position = visual.transform.position + Vector3.up * height;
                    turret.rotation = Quaternion.identity;
                    GameObject weapon = Instance(main ? cannon : ballista, turret, material,
                        main ? cannonCorrection : arrowCorrection);
                    FitAtBottom(weapon, turret.position, new Vector3(bounds.size.x * turretWidth,
                        bounds.size.y * turretHeight, bounds.size.z * turretWidth));
                    Bounds weaponBounds = RenderBounds(weapon);
                    var muzzle = new GameObject("Muzzle").transform;
                    muzzle.SetParent(turret, true);
                    muzzle.position = new Vector3(weaponBounds.center.x,
                        Mathf.Lerp(weaponBounds.min.y, weaponBounds.max.y, muzzleHeight), weaponBounds.max.z);
                    if (tower.GetComponent<Health>().Side == ArenaSide.B)
                        turret.rotation = Quaternion.Euler(0, 180, 0);

                    tower.GetComponent<Renderer>().enabled = false;
                    if (tower.GetComponent<TeamTint>() == null) tower.AddComponent<TeamTint>();
                    var serializedTower = new SerializedObject(tower.GetComponent<Tower>());
                    serializedTower.FindProperty("turret").objectReferenceValue = turret;
                    serializedTower.FindProperty("muzzle").objectReferenceValue = muzzle;
                    serializedTower.FindProperty("projectilePrefab").objectReferenceValue = main ? ballPrefab : arrowPrefab;
                    serializedTower.ApplyModifiedProperties();
                    EditorUtility.SetDirty(tower);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log("Tower visuals and projectiles applied to Arena.");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameObject Model(string path)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(Models + path)
                ?? throw new InvalidOperationException("Model missing: " + path);
        }

        private static GameObject Find(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child.gameObject;
            return null;
        }

        private static void RemoveChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }

        private static Vector3 InverseScale(Vector3 scale)
        {
            return new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        private static Material GetMaterial()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null) return material;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader missing.");
            material = new Material(shader);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Textures/colormap.png"));
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }

        private static Quaternion ForwardCorrection(GameObject model, Scene scene)
        {
            var holder = new GameObject("Orientation Check");
            SceneManager.MoveGameObjectToScene(holder, scene);
            try
            {
                GameObject instance = Instance(model, holder.transform, null, Quaternion.identity);
                Vector3 forward = Vector3.zero;
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    Vector3 offset = renderer.bounds.center - holder.transform.position;
                    offset.y = 0;
                    if (offset.sqrMagnitude > forward.sqrMagnitude) forward = offset;
                }
                if (forward.sqrMagnitude <= 0)
                    throw new InvalidOperationException("Cannot determine forward direction: " + model.name);
                float yaw = -Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
                Debug.Log(model.name + " forward correction: " + yaw + " degrees");
                return Quaternion.Euler(0, yaw, 0);
            }
            finally { Object.DestroyImmediate(holder); }
        }

        private static GameObject Instance(GameObject model, Transform parent, Material material, Quaternion rotation)
        {
            var wrapper = new GameObject(model.name);
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.localRotation = rotation;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent.gameObject.scene);
            instance.transform.SetParent(wrapper.transform, false);
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            if (material != null)
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++) materials[i] = material;
                renderer.sharedMaterials = materials;
            }
            return wrapper;
        }

        private static Bounds RenderBounds(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidOperationException("No renderers: " + go.name);
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static void FitAtBottom(GameObject model, Vector3 bottom, Vector3 size)
        {
            Bounds bounds = RenderBounds(model);
            float scale = Mathf.Min(size.x / bounds.size.x, Mathf.Min(size.y / bounds.size.y, size.z / bounds.size.z));
            model.transform.localScale *= scale;
            bounds = RenderBounds(model);
            model.transform.position += bottom - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }

        private static VisualProjectile Projectile(GameObject model, Quaternion correction, float size,
            string path, Material material, Scene scene)
        {
            var root = new GameObject(model.name + " Projectile");
            SceneManager.MoveGameObjectToScene(root, scene);
            try
            {
                root.AddComponent<VisualProjectile>();
                GameObject instance = Instance(model, root.transform, material, correction);
                Bounds bounds = RenderBounds(instance);
                float extent = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                instance.transform.localScale *= size / extent;
                instance.transform.position -= RenderBounds(instance).center - root.transform.position;
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                return prefab.GetComponent<VisualProjectile>();
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
