using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers.Editor
{
    public static class ArenaArtSetup
    {
        private const string Root = "Assets/ArcaneTowers";
        private const string Arena = Root + "/Scenes/Arena.unity";
        private const string Art = Root + "/Art";
        private const string Materials = Art + "/Materials";
        private const string Models = Art + "/Models";
        private const string Generated = Materials + "/Generated";
        private const string Visual = "ArenaArtVisual";
        private static readonly string[] Units = { "Sentinel", "Prism", "Wisp", "Sprite", "Stonekin" };
        private static readonly string[] Characters = { "Warrior", "Wizard", "Bat", "Dragon", "Slime" };

        [MenuItem("Arcane Towers/Set Up Arena Art")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode first.");
            Scene scene = SceneManager.GetSceneByPath(Arena);
            bool opened = !scene.isLoaded;
            if (!opened && scene.isDirty) throw new InvalidOperationException("Save Arena first.");
            if (opened) scene = EditorSceneManager.OpenScene(Arena, OpenSceneMode.Additive);
            try
            {
                if (!AssetDatabase.IsValidFolder(Generated)) AssetDatabase.CreateFolder(Materials, "Generated");
                Material field = Surface("Field", new Color(.68f, .88f, .58f));
                Material alternate = Surface("FieldAlt", new Color(.56f, .77f, .49f));
                BuildUnits();
                GameObject ground = Find(scene, "Field");
                if (ground == null) throw new InvalidOperationException("Field missing.");
                Renderer groundRenderer = ground.GetComponent<Renderer>();
                if (groundRenderer == null) throw new InvalidOperationException("Field renderer missing.");
                Bounds bounds = groundRenderer.bounds;
                RemoveVisual(ground.transform);
                var grid = new GameObject(Visual);
                SceneManager.MoveGameObjectToScene(grid, scene);
                grid.transform.SetParent(ground.transform, true);
                GameObject tile = Model(Models + "/Environments/tile.fbx");
                int columns = Mathf.Max(1, Mathf.RoundToInt(bounds.size.x));
                int rows = Mathf.Max(1, Mathf.RoundToInt(bounds.size.z));
                float width = bounds.size.x / columns, depth = bounds.size.z / rows;
                for (int x = 0; x < columns; x++)
                for (int z = 0; z < rows; z++)
                {
                    var cell = new Bounds(new Vector3(bounds.min.x + (x + .5f) * width,
                        bounds.max.y, bounds.min.z + (z + .5f) * depth), new Vector3(width, .04f, depth));
                    Place(tile, grid.transform, cell, (x + z) % 2 == 0 ? field : alternate, true);
                }
                GameObject dirt = Model(Models + "/Environments/tile-dirt.fbx");
                float bank = RiverCrossing.HalfWidth;
                for (int x = 0; x < columns; x++)
                for (int side = -1; side <= 1; side += 2)
                {
                    var shore = new Bounds(new Vector3(bounds.min.x + (x + .5f) * width,
                        bounds.max.y + .03f, side * (bank + depth * .25f)),
                        new Vector3(width, .04f, depth * .5f));
                    Place(dirt, grid.transform, shore, null, true);
                }
                groundRenderer.enabled = false;
                foreach (string name in new[] { "River", "Bridge_L", "Bridge_R" })
                {
                    GameObject surface = Find(scene, name);
                    if (surface == null) continue;
                    Renderer r = surface.GetComponent<Renderer>();
                    if (r == null) continue;
                    Bounds b = r.bounds;
                    RemoveVisual(surface.transform);
                    string model = name == "River" ? "tile-river-straight" : "tile-river-bridge";
                    GameObject surfaceModel = Model(Models + "/Environments/" + model + ".fbx");
                    if (name == "River")
                    {
                        for (int x = 0; x < columns; x++)
                        {
                            Bounds segment = new Bounds(new Vector3(b.min.x + (x + .5f) * b.size.x / columns,
                                b.center.y, b.center.z), new Vector3(b.size.x / columns, b.size.y, b.size.z));
                            Place(surfaceModel, surface.transform, segment, null, true);
                        }
                    }
                    else Place(surfaceModel, surface.transform, b, null, true);
                    r.enabled = false;
                }
                foreach (string name in new[] { "PlayerTower_L", "PlayerTower_R", "EnemyTower_L",
                    "EnemyTower_R", "PlayerFortress", "EnemyFortress" })
                {
                    GameObject tower = Find(scene, name);
                    if (tower == null) continue;
                    Renderer r = tower.GetComponent<Renderer>();
                    if (r == null) continue;
                    Bounds b = r.bounds;
                    RemoveVisual(tower.transform);
                    bool main = name.Contains("Fortress");
                    string model = main ? "tower-square-build-a" : "tower-round-build-b";
                    Bounds towerBounds = b;
                    towerBounds.size = new Vector3(b.size.x, b.size.y * .78f, b.size.z);
                    towerBounds.center = new Vector3(b.center.x, b.min.y + towerBounds.size.y / 2, b.center.z);
                    Place(Model(Models + "/Towers/" + model + ".fbx"), tower.transform, towerBounds, null, false);
                    Bounds top = new Bounds(new Vector3(b.center.x, b.min.y + b.size.y * .88f, b.center.z),
                        new Vector3(b.size.x * .65f, b.size.y * .25f, b.size.z * .65f));
                    Place(Model(Models + "/Weapons/" + (main ? "weapon-cannon" : "weapon-ballista") + ".fbx"),
                        tower.transform, top, null, false);
                    r.enabled = false;
                    if (tower.GetComponent<TeamTint>() == null) tower.AddComponent<TeamTint>();
                    EditorUtility.SetDirty(tower);
                }
                GameObject hud = Find(scene, "MatchHud");
                if (hud != null)
                {
                    MatchAudio audio = hud.GetComponent<MatchAudio>();
                    if (audio == null) audio = hud.AddComponent<MatchAudio>();
                    var so = new SerializedObject(audio);
                    SetClip(so, "selectClip", "SFX/Interface/click_003");
                    SetClip(so, "playClip", "SFX/Interface/drop_004");
                    SetClip(so, "errorClip", "SFX/Interface/error_008");
                    SerializedProperty impacts = so.FindProperty("impactClips");
                    string[] impactNames = { "impactPlate_medium_001", "impactPunch_heavy_004",
                        "impactWood_medium_004" };
                    impacts.arraySize = impactNames.Length;
                    for (int i = 0; i < impactNames.Length; i++)
                        impacts.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(
                            Root + "/Audio/SFX/Attacks/" + impactNames[i] + ".ogg");
                    so.FindProperty("battleMusic").objectReferenceValue =
                        AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Resources/Audio/ArenaMusic.wav");
                    SetClip(so, "destructionClip", "SFX/Attacks/impactMining_004");
                    SetClip(so, "victoryClip", "Music/jingles_PIZZI07");
                    SetClip(so, "defeatClip", "Music/jingles_PIZZI02");
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log("Arena art setup complete.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        private static void SetClip(SerializedObject so, string field, string path)
        {
            so.FindProperty(field).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/" + path + ".ogg");
        }

        private static void BuildUnits()
        {
            for (int i = 0; i < Units.Length; i++)
            {
                string path = Root + "/Prefabs/Units/" + Units[i] + ".prefab";
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Transform body = root.transform.Find("Body");
                    if (body == null) throw new InvalidOperationException("Body missing: " + path);
                    Renderer original = body.GetComponent<Renderer>();
                    RemoveVisual(body);
                    if (original != null) original.enabled = true;
                    Bounds b = original != null ? original.bounds : new Bounds(body.position, Vector3.one);
                    Place(Model(Models + "/Characters/" + Characters[i] + ".fbx"), body, b, null, false);
                    if (original != null) original.enabled = false;
                    if (root.GetComponent<TeamTint>() == null) root.AddComponent<TeamTint>();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }

        private static Material Surface(string name, Color color)
        {
            string path = Materials + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader missing.");
            if (mat == null) { mat = new Material(shader) { name = name }; AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Textures/colormap.png"));
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject Model(string path)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) throw new InvalidOperationException("Model missing: " + path);
            return model;
        }

        private static void RemoveVisual(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.name == Visual) UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }

        private static void Place(GameObject model, Transform parent, Bounds target, Material material, bool stretch)
        {
            var wrapper = new GameObject(Visual);
            SceneManager.MoveGameObjectToScene(wrapper, parent.gameObject.scene);
            wrapper.transform.position = target.center;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent.gameObject.scene);
            instance.transform.SetParent(wrapper.transform, false);
            foreach (Collider c in instance.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) { UnityEngine.Object.DestroyImmediate(wrapper); return; }
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers)
            {
                b.Encapsulate(r.bounds);
                if (material != null) r.sharedMaterial = material;
                else ConvertMaterials(r, model.name);
            }
            Vector3 size = b.size;
            Vector3 ratio = new Vector3(target.size.x / Mathf.Max(size.x, .001f),
                target.size.y / Mathf.Max(size.y, .001f), target.size.z / Mathf.Max(size.z, .001f));
            if (!stretch) ratio = Vector3.one * Mathf.Min(ratio.x, Mathf.Min(ratio.y, ratio.z));
            wrapper.transform.localScale = ratio;
            Vector3 bottom = new Vector3(b.center.x, b.min.y, b.center.z);
            Vector3 wanted = new Vector3(target.center.x, target.min.y, target.center.z);
            wrapper.transform.position += wanted - (wrapper.transform.position +
                Vector3.Scale(bottom - wrapper.transform.position, ratio));
            wrapper.transform.SetParent(parent, true);
        }

        private static void ConvertMaterials(Renderer renderer, string modelName)
        {
            Material[] list = renderer.sharedMaterials;
            for (int i = 0; i < list.Length; i++)
            {
                Material old = list[i];
                string label = old != null ? old.name : "Default";
                string path = Generated + "/" + (modelName + "_" + label).Replace("/", "_").Replace("\\", "_") + ".mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                    mat = new Material(shader) { name = modelName + "_" + label };
                    Texture texture = old != null ? old.mainTexture : null;
                    string textureName = modelName == "Warrior" || modelName == "Wizard"
                        ? modelName + (label.ToLowerInvariant().Contains("sword") ? "_Sword_Texture" :
                            label.ToLowerInvariant().Contains("staff") ? "_Staff_Texture" : "_Texture")
                        : "colormap";
                    bool creature = modelName == "Bat" || modelName == "Dragon" || modelName == "Slime";
                    if (texture == null && !creature) texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Textures/" + textureName + ".png");
                    if (texture != null) mat.SetTexture("_BaseMap", texture);
                    if (old != null && texture == null && old.HasProperty("_Color")) mat.SetColor("_BaseColor", old.color);
                    AssetDatabase.CreateAsset(mat, path);
                }
                list[i] = mat;
            }
            renderer.sharedMaterials = list;
        }

        private static GameObject Find(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t.gameObject;
            return null;
        }
    }
}
