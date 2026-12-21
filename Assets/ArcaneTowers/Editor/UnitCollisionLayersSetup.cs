using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class UnitCollisionLayersSetup
    {
        [MenuItem("Arcane Towers/Set Up Unit Collision Layers")]
        public static void Apply()
        {
            var prefabs = new Dictionary<string, bool>();
            foreach (string guid in AssetDatabase.FindAssets("t:UnitData"))
            {
                var data = AssetDatabase.LoadAssetAtPath<UnitData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null || data.prefab == null) continue;
                string path = AssetDatabase.GetAssetPath(data.prefab);
                if (PrefabUtility.GetPrefabAssetType(data.prefab) == PrefabAssetType.NotAPrefab)
                    throw new InvalidOperationException($"Unit prefab is invalid: {path}");
                if (prefabs.TryGetValue(path, out bool flying) && flying != data.isFlying)
                    throw new InvalidOperationException($"Conflicting flight settings for {path}");
                prefabs[path] = data.isFlying;
            }

            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = settings.FindProperty("layers");
            int ground = EnsureLayer(layers, UnitCollisionLayers.Ground);
            int air = EnsureLayer(layers, UnitCollisionLayers.Air);
            settings.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();

            if (!UnitCollisionLayers.ConfigureMatrix())
                throw new InvalidOperationException("Unit layers could not be configured.");
            var physicsSettings = UnityEditor.Unsupported.GetSerializedAssetInterfaceSingleton("PhysicsManager");
            if (physicsSettings != null) EditorUtility.SetDirty(physicsSettings);

            foreach (var entry in prefabs)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(entry.Key);
                try
                {
                    EnsureBody(root);
                    EnsureCollider(root);
                    UnitCollisionLayers.Assign(root, entry.Value ? air : ground);
                    PrefabUtility.SaveAsPrefabAsset(root, entry.Key);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Unit collision layers configured for {prefabs.Count} prefabs.");
        }

        private static int EnsureLayer(SerializedProperty layers, string name)
        {
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == name) return i;
            for (int i = 8; i < layers.arraySize; i++)
            {
                var slot = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(slot.stringValue)) continue;
                slot.stringValue = name;
                return i;
            }
            throw new InvalidOperationException($"No free user layer for {name}.");
        }

        private static void EnsureBody(GameObject root)
        {
            var body = root.GetComponent<Rigidbody>();
            if (body == null)
            {
                body = root.AddComponent<Rigidbody>();
                body.useGravity = false;
            }
            body.useGravity = false;
            body.isKinematic = true;
            body.constraints |= RigidbodyConstraints.FreezeRotation;
            var movement = root.GetComponent<UnitMovement>();
            if (movement != null)
            {
                var settings = new SerializedObject(movement);
                var velocity = settings.FindProperty("maxDepenetrationVelocity");
                if (velocity != null) body.maxDepenetrationVelocity = velocity.floatValue;
            }
        }

        private static void EnsureCollider(GameObject root)
        {
            bool solid = false;
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                if (collider.isTrigger) continue;
                collider.enabled = true;
                solid = true;
            }
            if (solid) return;

            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException($"No mesh bounds for {root.name}.");
            Bounds world = renderers[0].bounds;
            foreach (var renderer in renderers) world.Encapsulate(renderer.bounds);
            Vector3 center = root.transform.InverseTransformPoint(world.center);
            Vector3 size = root.transform.InverseTransformVector(world.size);
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = center;
            capsule.radius = Mathf.Min(size.x, size.z) / 2f;
            capsule.height = Mathf.Max(size.y, capsule.radius * 2f);
        }
    }
}
