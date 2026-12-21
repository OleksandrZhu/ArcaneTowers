using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ArcaneTowers.Editor
{
    public class UnitVisualSetup : EditorWindow
    {
        private const string Root = "Assets/ArcaneTowers";
        private const string MaterialsOutput = Root + "/Art/Materials/Units";
        private const string AnimationOutput = Root + "/Art/Animation";

        [Serializable]
        private class ModelSettings
        {
            public string prefab;
            public string model;
            [Min(.1f)] public float size = 1.6f;
            [Min(.1f)] public float markerScale = 1f;
            public float yaw;
            [Range(0, 1)] public float brighten;
            public bool flying;
            public Texture2D bodyTexture;
            public Texture2D equipmentTexture;
            public string equipmentName;
        }

        [SerializeField] private ModelSettings[] units =
        {
            new ModelSettings { prefab = "Knight", model = "Warrior", equipmentName = "Sword" },
            new ModelSettings { prefab = "Wizard", model = "Wizard", equipmentName = "Staff" },
            new ModelSettings { prefab = "Bat", model = "Bat", size = 1.5f, brighten = .4f, flying = true },
            new ModelSettings { prefab = "Dragon", model = "Dragon", size = 1.8f, brighten = .4f, flying = true },
            new ModelSettings { prefab = "Golem", model = "Slime", size = 1.95f, markerScale = 1.5f }
        };
        [SerializeField, Range(.25f, .35f)] private float strength = .3f;
        [SerializeField, Min(.1f)] private float ringRadius = .65f;
        [SerializeField, Range(.1f, .95f)] private float ringInnerRatio = .78f;
        [SerializeField, Range(8, 128)] private int ringSegments = 48;
        [SerializeField] private float ringHeight = .035f;
        [SerializeField, Min(0)] private float flightHeight = 1.5f;

        [MenuItem("Arcane Towers/Set Up Unit Visuals")]
        public static void Open() => GetWindow<UnitVisualSetup>("Unit Visuals");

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
            if (GUILayout.Button("Apply to Unit Prefabs")) Apply();
        }

        public static void ApplyDefaults()
        {
            var window = CreateInstance<UnitVisualSetup>();
            try { window.Apply(); }
            finally { DestroyImmediate(window); }
        }

        private void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode first.");
            if (Shader.Find("Universal Render Pipeline/Lit") == null ||
                Shader.Find("Universal Render Pipeline/Unlit") == null)
                throw new InvalidOperationException("URP shaders are missing.");

            // Validate all inputs before changing any prefab.
            var models = new Dictionary<string, GameObject>();
            foreach (var unit in units)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Art/Models/Characters/" + unit.model + ".fbx");
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(unit));
                if (model == null || prefab == null || prefab.transform.Find("Body") == null)
                    throw new InvalidOperationException("Missing model or Body: " + unit.prefab);
                models[unit.prefab] = model;
            }

            foreach (var unit in units)
                ConfigureLoopingClips(Root + "/Art/Models/Characters/" + unit.model + ".fbx");
            foreach (var unit in units)
                models[unit.prefab] = AssetDatabase.LoadAssetAtPath<GameObject>(
                    Root + "/Art/Models/Characters/" + unit.model + ".fbx");

            if (!AssetDatabase.IsValidFolder(MaterialsOutput)) AssetDatabase.CreateFolder(Root + "/Art/Materials", "Units");
            if (!AssetDatabase.IsValidFolder(AnimationOutput)) AssetDatabase.CreateFolder(Root + "/Art", "Animation");
            Material markerMaterial = GetMarkerMaterial();
            Mesh markerMesh = GetMarkerMesh();
            foreach (var unit in units)
            {
                string path = PrefabPath(unit);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Transform body = root.transform.Find("Body");
                    var filter = body.GetComponent<MeshFilter>();
                    var renderer = body.GetComponent<MeshRenderer>();
                    if (filter != null) DestroyImmediate(filter);
                    if (renderer != null) DestroyImmediate(renderer);
                    ClearChild(body, "UnitModel");
                    body.localScale = Vector3.one;
                    body.localRotation = Quaternion.identity;

                    var holder = new GameObject("UnitModel").transform;
                    holder.SetParent(body, false);
                    holder.localRotation = Quaternion.Euler(0, unit.yaw, 0);
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(models[unit.prefab], root.scene);
                    instance.transform.SetParent(holder, false);
                    foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
                        DestroyImmediate(collider);
                    Normalize(holder, body, instance, unit);
                    ApplyMaterials(instance, unit);

                    AnimatorController controller = GetController(models[unit.prefab], unit.model);
                    if (controller != null)
                    {
                        var animator = instance.GetComponent<Animator>();
                        if (animator == null) animator = instance.AddComponent<Animator>();
                        animator.runtimeAnimatorController = controller;
                        animator.applyRootMotion = false;
                    }

                    ClearChild(root.transform, "TeamMarker");
                    var marker = new GameObject("TeamMarker", typeof(MeshFilter), typeof(MeshRenderer));
                    marker.transform.SetParent(root.transform, false);
                    marker.transform.localPosition = Vector3.up * (ringHeight - (unit.flying ? flightHeight : 0));
                    marker.transform.localScale = new Vector3(unit.markerScale, 1, unit.markerScale);
                    marker.GetComponent<MeshFilter>().sharedMesh = markerMesh;
                    var markerRenderer = marker.GetComponent<MeshRenderer>();
                    markerRenderer.sharedMaterial = markerMaterial;
                    markerRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    markerRenderer.receiveShadows = false;

                    var tint = body.GetComponent<TeamTint>();
                    if (tint == null) tint = body.gameObject.AddComponent<TeamTint>();
                    var serializedTint = new SerializedObject(tint);
                    serializedTint.FindProperty("strength").floatValue = strength;
                    serializedTint.FindProperty("teamMarker").objectReferenceValue = markerRenderer;
                    serializedTint.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Unit visuals configured for " + units.Length + " prefabs.");
        }

        private static string PrefabPath(ModelSettings unit) => Root + "/Prefabs/Units/" + unit.prefab + ".prefab";

        private static void ClearChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) DestroyImmediate(child.gameObject);
        }

        private static void Normalize(Transform holder, Transform body, GameObject model, ModelSettings unit)
        {
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidOperationException("No renderers: " + unit.model);
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            float extent = unit.flying ? Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) : bounds.size.y;
            if (extent <= Mathf.Epsilon) throw new InvalidOperationException("Empty model bounds: " + unit.model);
            holder.localScale = Vector3.one * (unit.size / extent);
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            Vector3 anchor = bounds.center;
            if (!unit.flying) anchor.y = bounds.min.y;
            holder.position += body.position - anchor;
        }

        private static void ApplyMaterials(GameObject instance, ModelSettings unit)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            for (int r = 0; r < renderers.Length; r++)
            {
                Material[] materials = renderers[r].sharedMaterials;
                for (int m = 0; m < materials.Length; m++)
                {
                    Material source = materials[m];
                    string path = MaterialsOutput + "/" + MaterialName(unit.model, r, m) + ".mat";
                    Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null)
                    {
                        material = new Material(shader);
                        AssetDatabase.CreateAsset(material, path);
                    }
                    Color color = Color.white;
                    Texture texture = null;
                    if (source != null)
                    {
                        if (source.HasProperty("_BaseColor")) color = source.GetColor("_BaseColor");
                        else if (source.HasProperty("_Color")) color = source.GetColor("_Color");
                        if (source.HasProperty("_BaseMap")) texture = source.GetTexture("_BaseMap");
                        if (texture == null && source.HasProperty("_MainTex")) texture = source.GetTexture("_MainTex");
                    }
                    string surfaceName = renderers[r].name + " " + (source != null ? source.name : "");
                    bool equipment = !string.IsNullOrEmpty(unit.equipmentName) &&
                        surfaceName.IndexOf(unit.equipmentName, StringComparison.OrdinalIgnoreCase) >= 0;
                    Texture2D assigned = equipment ? unit.equipmentTexture : unit.bodyTexture;
                    if (assigned == null && !string.IsNullOrEmpty(unit.model) && unit.bodyTexture == null)
                    {
                        assigned = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Textures/" + unit.model + "_Texture.png");
                        if (assigned != null && !string.IsNullOrEmpty(unit.equipmentName) && equipment)
                            assigned = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Textures/" + unit.model + "_" +
                                unit.equipmentName + "_Texture.png");
                    }
                    if (assigned != null) texture = assigned;
                    material.SetColor("_BaseColor", Color.Lerp(color, Color.white, unit.brighten));
                    if (texture != null) material.SetTexture("_BaseMap", texture);
                    EditorUtility.SetDirty(material);
                    materials[m] = material;
                }
                renderers[r].sharedMaterials = materials;
            }
        }

        private static AnimatorController GetController(GameObject model, string name)
        {
            string path = AssetDatabase.GetAssetPath(model);
            var clips = new List<AnimationClip>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__") && !clip.legacy)
                    clips.Add(clip);
            if (clips.Count == 0) return null;
            AnimationClip idle = FindClip(clips, "idle");
            AnimationClip walk = FindClip(clips, "walk", "run", "fly", "flight", "move");
            AnimationClip attack = FindClip(clips, "attack", "cast", "hit");
            AnimationClip die = FindClip(clips, "death", "die", "dead");
            if (idle == null) idle = walk != null ? walk : clips[0];

            string controllerPath = AnimationOutput + "/" + name + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;
            foreach (var transition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(transition);
            foreach (var state in machine.states) machine.RemoveState(state.state);
            controller.parameters = new AnimatorControllerParameter[0];
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);
            var idleState = machine.AddState("Idle");
            idleState.motion = idle;
            machine.defaultState = idleState;
            if (walk != null)
            {
                var walkState = machine.AddState("Walk");
                walkState.motion = walk;
                var start = idleState.AddTransition(walkState);
                start.hasExitTime = false;
                start.AddCondition(AnimatorConditionMode.Greater, .1f, "Speed");
                var stop = walkState.AddTransition(idleState);
                stop.hasExitTime = false;
                stop.AddCondition(AnimatorConditionMode.Less, .1f, "Speed");
            }
            if (attack != null)
            {
                var attackState = machine.AddState("Attack");
                attackState.motion = attack;
                var trigger = machine.AddAnyStateTransition(attackState);
                trigger.hasExitTime = false;
                trigger.canTransitionToSelf = false;
                trigger.AddCondition(AnimatorConditionMode.If, 0, "Attack");
                var back = attackState.AddTransition(idleState);
                back.hasExitTime = true;
                back.exitTime = 1;
            }
            if (die != null)
            {
                var dieState = machine.AddState("Die");
                dieState.motion = die;
                var trigger = machine.AddAnyStateTransition(dieState);
                trigger.hasExitTime = false;
                trigger.canTransitionToSelf = false;
                trigger.AddCondition(AnimatorConditionMode.If, 0, "Die");
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static string MaterialName(string model, int renderer, int slot)
        {
            string key = model + "_" + renderer + "_" + slot;
            switch (key)
            {
                case "Bat_0_0": return "Bat_Body";
                case "Bat_0_1": return "Bat_BodyDetail";
                case "Bat_0_2": return "Bat_Wing";
                case "Bat_0_3": return "Bat_WingDetail";
                case "Bat_1_0": return "Bat_Accent";
                case "Bat_1_1": return "Bat_AccentDetail";
                case "Dragon_0_0": return "Dragon_Body";
                case "Dragon_0_1": return "Dragon_BodyDetail";
                case "Dragon_0_2": return "Dragon_Wing";
                case "Dragon_0_3": return "Dragon_WingDetail";
                case "Dragon_1_0": return "Dragon_Scale";
                case "Dragon_1_1": return "Dragon_Horn";
                case "Slime_0_0": return "Golem_Body";
                case "Slime_0_1": return "Golem_BodyDetail";
                case "Warrior_0_0": return "Knight_Body";
                case "Warrior_1_0": return "Knight_Armor";
                case "Warrior_2_0": return "Knight_Sword";
                case "Warrior_3_0": return "Knight_Shield";
                case "Wizard_0_0": return "Wizard_Robe";
                case "Wizard_1_0": return "Wizard_RobeDetail";
                case "Wizard_2_0": return "Wizard_Staff";
                case "Wizard_3_0": return "Wizard_Hat";
                case "Wizard_4_0": return "Wizard_Skin";
                case "Wizard_5_0": return "Wizard_Trim";
                default: return key;
            }
        }

        private static AnimationClip FindClip(List<AnimationClip> clips, params string[] names)
        {
            foreach (string name in names)
            foreach (var clip in clips)
                if (clip.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0) return clip;
            return null;
        }

        private static void ConfigureLoopingClips(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null || !importer.importAnimation) return;
            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips.Length == 0) clips = importer.defaultClipAnimations;
            bool changed = false;
            bool foundLoopClip = false;
            foreach (var clip in clips)
            {
                string clipName = clip.name;
                bool shouldLoop = ContainsAny(clipName, "idle", "walk", "run", "fly", "flight", "move");
                foundLoopClip |= shouldLoop;
                if (shouldLoop && !clip.loopTime)
                {
                    clip.loopTime = true;
                    changed = true;
                }
            }
            if (!foundLoopClip && clips.Length > 0 && !clips[0].loopTime)
            {
                clips[0].loopTime = true;
                changed = true;
            }
            if (!changed) return;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static bool ContainsAny(string value, params string[] terms)
        {
            foreach (string term in terms)
                if (value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private static Material GetMarkerMaterial()
        {
            string path = AnimationOutput + "/TeamMarker.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private Mesh GetMarkerMesh()
        {
            string path = AnimationOutput + "/TeamMarker.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "TeamMarker" };
                AssetDatabase.CreateAsset(mesh, path);
            }
            var vertices = new Vector3[ringSegments * 2];
            var triangles = new int[ringSegments * 6];
            for (int i = 0; i < ringSegments; i++)
            {
                float angle = i * Mathf.PI * 2 / ringSegments;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                vertices[i * 2] = direction * ringRadius;
                vertices[i * 2 + 1] = direction * ringRadius * ringInnerRatio;
                int next = ((i + 1) % ringSegments) * 2;
                int t = i * 6;
                triangles[t] = i * 2;
                triangles[t + 1] = i * 2 + 1;
                triangles[t + 2] = next;
                triangles[t + 3] = next;
                triangles[t + 4] = i * 2 + 1;
                triangles[t + 5] = next + 1;
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
