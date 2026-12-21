using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers.Editor
{
    public static class MatchAudioSetup
    {
        private const string ArenaPath = "Assets/ArcaneTowers/Scenes/Arena.unity";

        [MenuItem("Arcane Towers/Assign MatchAudio Slots")]
        public static void Assign()
        {
            Scene scene = SceneManager.GetSceneByPath(ArenaPath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ArenaPath, OpenSceneMode.Additive);
            try
            {
                MatchHud hud = Find<MatchHud>(scene);
                if (hud == null) throw new System.InvalidOperationException("MatchHud was not found in Arena.");
                MatchAudio audio = hud.GetComponent<MatchAudio>();
                if (audio == null) audio = Undo.AddComponent<MatchAudio>(hud.gameObject);
                var serialized = new SerializedObject(audio);

                Set(serialized, "selectClip", Load("Assets/ArcaneTowers/Audio/SFX/Interface/click_003.ogg"));
                Set(serialized, "cancelClip", Load("Assets/ArcaneTowers/Audio/SFX/Interface/drop_004.ogg"));
                Set(serialized, "cardPlayClip", Load("Assets/ArcaneTowers/Audio/SFX/Interface/drop_004.ogg"));
                Set(serialized, "errorClip", Load("Assets/ArcaneTowers/Audio/SFX/Interface/error_008.ogg"));
                Set(serialized, "queueCardClip", Load("Assets/ArcaneTowers/Audio/SFX/Interface/maximize_006.ogg"));

                SetArray(serialized, "knightAttacks", Load("Assets/ArcaneTowers/Audio/SFX/Attacks/impactPunch_heavy_004.ogg"),
                    Load("Assets/ArcaneTowers/Audio/SFX/Attacks/impactPlate_medium_001.ogg"),
                    Load("Assets/ArcaneTowers/Audio/SFX/Attacks/impactMining_004.ogg"));
                SetArray(serialized, "wizardAttacks", Generated("WizardAttack_01"), Generated("WizardAttack_02"),
                    Load("Assets/ArcaneTowers/Audio/SFX/Attacks/impactMining_004.ogg"));
                SetArray(serialized, "golemAttacks", Generated("GolemAttack_01"), Generated("GolemAttack_02"), Generated("GolemAttack_03"));
                SetArray(serialized, "dragonAttacks", Generated("DragonAttack_01"), Generated("DragonAttack_02"),
                    Load("Assets/ArcaneTowers/Audio/SFX/Attacks/impactWood_medium_004.ogg"));
                SetArray(serialized, "batAttacks", Generated("BatAttack_01"), Generated("BatAttack_02"),
                    Load("Assets/ArcaneTowers/Audio/SFX/Attacks/impactPlate_medium_001.ogg"));

                SetArray(serialized, "ballistaShots", Generated("BallistaShot"));
                SetArray(serialized, "arrowHits", Load("Assets/ArcaneTowers/Audio/SFX/Attacks/impactWood_medium_004.ogg"), Generated("ArrowHit"));
                SetArray(serialized, "cannonShots", Generated("CannonShot"));
                SetArray(serialized, "cannonExplosions", Generated("CannonExplosion"));
                Set(serialized, "healClip", Generated("HealArpeggio"));
                Set(serialized, "unitDeathClip", Generated("UnitDeath"));
                Set(serialized, "smallTowerDeathClip", Generated("SmallTowerDeath"));
                Set(serialized, "fortressDeathClip", Generated("FortressDeath"));
                Set(serialized, "victoryClip", Load("Assets/ArcaneTowers/Audio/Music/jingles_PIZZI07.ogg"));
                Set(serialized, "defeatClip", Load("Assets/ArcaneTowers/Audio/Music/jingles_PIZZI02.ogg"));
                Set(serialized, "drawClip", Load("Assets/ArcaneTowers/Resources/Audio/Result.wav"));
                Set(serialized, "battleMusic", Load("Assets/ArcaneTowers/Resources/Audio/ArenaMusic.wav"));
                Set(serialized, "overtimeMusic", Generated("", "Music/OvertimeMusic.wav"));
                Set(serialized, "overtimeStinger", Generated("OvertimeStinger"));
                serialized.ApplyModifiedProperties();
                EditorUtility.SetDirty(audio);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("MatchAudio slots assigned in Arena.");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static AudioClip Generated(string name, string path = null) =>
            Load("Assets/ArcaneTowers/Audio/Generated/" + (path ?? "SFX/" + name + ".wav"));

        private static AudioClip Load(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        private static void Set(SerializedObject serialized, string propertyName, AudioClip clip)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null) property.objectReferenceValue = clip;
        }

        private static void SetArray(SerializedObject serialized, string propertyName, params AudioClip[] clips)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null) return;
            var existing = new List<AudioClip>();
            foreach (AudioClip clip in clips) if (clip != null) existing.Add(clip);
            property.arraySize = existing.Count;
            for (int i = 0; i < existing.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = existing[i];
        }

        private static T Find<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T component = root.GetComponentInChildren<T>(true);
                if (component != null) return component;
            }
            return null;
        }
    }
}
