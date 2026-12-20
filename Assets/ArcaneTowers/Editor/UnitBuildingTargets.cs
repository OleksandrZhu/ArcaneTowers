using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class UnitBuildingTargets
    {
        [InitializeOnLoadMethod]
        private static void ScheduleMigration()
        {
            EditorApplication.delayCall += Apply;
        }

        [MenuItem("Arcane Towers/Set Unit Building Targets")]
        public static void Apply()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:UnitData", new[] { "Assets/ArcaneTowers/Data/Units" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                UnitData data = AssetDatabase.LoadAssetAtPath<UnitData>(path);
                if (data == null || (data.targets & TargetMask.Buildings) != TargetMask.None) continue;
                Undo.RecordObject(data, "Set unit building targets");
                data.targets |= TargetMask.Buildings;
                EditorUtility.SetDirty(data);
                Debug.Log($"Added Buildings to {path}");
            }
            AssetDatabase.SaveAssets();
        }
    }
}
