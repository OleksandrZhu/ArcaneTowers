using System;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class RenameUnitAndCardAssets
    {
        private const string Units = "Assets/ArcaneTowers/Data/Units/";
        private const string Prefabs = "Assets/ArcaneTowers/Prefabs/Units/";
        private const string Cards = "Assets/ArcaneTowers/Data/Cards/";

        [MenuItem("Arcane Towers/Rename Units and Cards")]
        public static void Rename()
        {
            string[,] unitNames =
            {
                { "Sentinel", "Knight" },
                { "Prism", "Wizard" },
                { "Stonekin", "Golem" },
                { "Sprite", "Dragon" },
                { "Wisp", "Bat" }
            };

            string[,] cardNames =
            {
                { "Ember", "Bat" },
                { "Frost", "Knight" },
                { "Gale", "Dragon" },
                { "Mist", "Wizard" },
                { "Stone", "Golem" },
                { "Light", "Heal" }
            };

            ValidateRenames(Units, unitNames, ".asset");
            ValidateRenames(Prefabs, unitNames, ".prefab");
            ValidateRenames(Cards, cardNames, ".asset");

            RenameAssets(Units, unitNames, ".asset");
            RenameAssets(Prefabs, unitNames, ".prefab");
            RenameAssets(Cards, cardNames, ".asset");

            for (int i = 0; i < unitNames.GetLength(0); i++)
            {
                string path = Units + unitNames[i, 1] + ".asset";
                UnitData data = AssetDatabase.LoadAssetAtPath<UnitData>(path);
                if (data == null) throw new InvalidOperationException("UnitData not found: " + path);
                data.name = unitNames[i, 1];
                data.displayName = unitNames[i, 1];
                EditorUtility.SetDirty(data);

                string prefabPath = Prefabs + unitNames[i, 1] + ".prefab";
                GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    root.name = unitNames[i, 1];
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            for (int i = 0; i < cardNames.GetLength(0); i++)
            {
                string path = Cards + cardNames[i, 1] + ".asset";
                CardData data = AssetDatabase.LoadAssetAtPath<CardData>(path);
                if (data == null) throw new InvalidOperationException("CardData not found: " + path);
                data.name = cardNames[i, 1];
                data.displayName = cardNames[i, 1];
                EditorUtility.SetDirty(data);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Renamed five unit assets and prefabs, and all six card assets.");
        }

        private static void ValidateRenames(string folder, string[,] names, string extension)
        {
            for (int i = 0; i < names.GetLength(0); i++)
            {
                string oldPath = folder + names[i, 0] + extension;
                string newPath = folder + names[i, 1] + extension;
                if (AssetDatabase.LoadMainAssetAtPath(oldPath) != null &&
                    AssetDatabase.LoadMainAssetAtPath(newPath) != null)
                    throw new InvalidOperationException("Rename destination already exists: " + newPath);
            }
        }

        private static void RenameAssets(string folder, string[,] names, string extension)
        {
            for (int i = 0; i < names.GetLength(0); i++)
            {
                string oldPath = folder + names[i, 0] + extension;
                if (AssetDatabase.LoadMainAssetAtPath(oldPath) == null) continue;

                string error = AssetDatabase.RenameAsset(oldPath, names[i, 1]);
                if (!string.IsNullOrEmpty(error))
                    throw new InvalidOperationException("Could not rename " + oldPath + ": " + error);
            }
        }
    }
}
