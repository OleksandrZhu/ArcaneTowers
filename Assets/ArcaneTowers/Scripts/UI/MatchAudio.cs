using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    public class MatchAudio : MonoBehaviour
    {
        [Header("Interface")]
        [SerializeField] private AudioClip selectClip;
        [SerializeField] private AudioClip cancelClip;
        [SerializeField] private AudioClip cardPlayClip;
        [SerializeField] private AudioClip errorClip;
        [SerializeField] private AudioClip queueCardClip;
        [Header("Unit attacks")]
        [SerializeField] private AudioClip[] knightAttacks;
        [SerializeField] private AudioClip[] wizardAttacks;
        [SerializeField] private AudioClip[] golemAttacks;
        [SerializeField] private AudioClip[] dragonAttacks;
        [SerializeField] private AudioClip[] batAttacks;
        [Header("Tower attacks")]
        [SerializeField] private AudioClip[] ballistaShots;
        [SerializeField] private AudioClip[] arrowHits;
        [SerializeField] private AudioClip[] cannonShots;
        [SerializeField] private AudioClip[] cannonExplosions;
        [Header("Spells and destruction")]
        [SerializeField] private AudioClip healClip;
        [SerializeField] private AudioClip unitDeathClip;
        [SerializeField] private AudioClip smallTowerDeathClip;
        [SerializeField] private AudioClip fortressDeathClip;
        [Header("Match results")]
        [SerializeField] private AudioClip victoryClip;
        [SerializeField] private AudioClip defeatClip;
        [SerializeField] private AudioClip drawClip;
        [Header("Music")]
        [SerializeField] private AudioClip battleMusic;
        [SerializeField] private AudioClip overtimeMusic;
        [SerializeField] private AudioClip overtimeStinger;
        [SerializeField, Min(0)] private float overtimeRemaining = 60f;
        [SerializeField, Min(.01f)] private float fadeDuration = 2f;
        [Header("Mix")]
        [SerializeField, Range(0, 1)] private float masterVolume = 1f;
        [SerializeField, Range(0, 1)] private float musicVolume = .22f;
        [SerializeField, Range(0, 1)] private float sfxVolume = .55f;
        [SerializeField, Min(1)] private int maxVoices = 8;
        [SerializeField, Min(0)] private float clipCooldown = .08f;
        [SerializeField, Min(0)] private float unitAttackCooldown = .2f;
        [SerializeField, Range(0, .5f)] private float pitchVariation = .08f;
        [SerializeField, Min(.1f)] private float sfxMaxDistance = 28f;
        [SerializeField, Min(1)] private int unitVoiceGroupCount = 1;
        [SerializeField, Min(1)] private float fortressDestructionVolume = 1.4f;

        private readonly Dictionary<AudioClip, float> clipLastPlayed = new Dictionary<AudioClip, float>();
        private readonly List<AudioSource> voices = new List<AudioSource>();
        private AudioSource music, alternate;
        private GameManager match;
        private CardSystem cards;
        private CardPlayService playService;
        private bool transitioned, initialized;
        private float nextUnitAttack;
        private int unitVoiceCursor;

        public void Initialize(GameManager manager, CardSystem cardSystem)
        {
            if (initialized) return;
            initialized = true;
            match = manager;
            cards = cardSystem;
            playService = FindAnyObjectByType<CardPlayService>();
            music = CreateSource(true, false);
            alternate = CreateSource(true, false);
            for (int i = 0; i < maxVoices; i++) voices.Add(CreateSource(false, false));
            StartMusic();
            if (cards != null) cards.Changed += QueueAdvanced;
            if (playService != null) playService.CardPlayed += CardPlayed;
            if (match != null) match.Finished += MatchFinished;
            Combat.OnAttack += OnAttack;
            Health.AnyDied += OnDied;
            Health.AnyHealed += OnHealed;
        }

        private AudioSource CreateSource(bool loop, bool spatial)
        {
            var sourceObject = new GameObject(loop ? "Match Music Source" : "Match SFX Voice");
            sourceObject.transform.SetParent(transform, false);
            AudioSource result = sourceObject.AddComponent<AudioSource>();
            result.playOnAwake = false;
            result.loop = loop;
            result.spatialBlend = spatial ? .5f : 0f;
            result.maxDistance = sfxMaxDistance;
            result.rolloffMode = AudioRolloffMode.Logarithmic;
            return result;
        }

        private void StartMusic()
        {
            if (music == null || battleMusic == null || music.isPlaying) return;
            music.clip = battleMusic;
            music.volume = masterVolume * musicVolume;
            music.Play();
        }

        private void Update()
        {
            if (transitioned || match == null || match.State != MatchState.Playing ||
                match.TimeRemaining > overtimeRemaining) return;
            transitioned = true;
            if (overtimeStinger != null) PlayUi(overtimeStinger);
            if (overtimeMusic != null) StartCoroutine(Crossfade());
        }

        private IEnumerator Crossfade()
        {
            alternate.clip = overtimeMusic;
            alternate.volume = 0;
            alternate.Play();
            float elapsed = 0;
            float startVolume = masterVolume * musicVolume;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeDuration);
                music.volume = startVolume * (1 - t);
                alternate.volume = startVolume * t;
                yield return null;
            }
            music.Stop();
            alternate.volume = startVolume;
        }

        public void Select() => PlayUi(selectClip);
        public void Cancel() => PlayUi(cancelClip);
        public void Error() => PlayUi(errorClip);

        private void CardPlayed(ArenaSide side, CardData card) => PlayUi(cardPlayClip);
        private void QueueAdvanced() => PlayUi(queueCardClip);

        private void OnAttack(Health attacker, Health target)
        {
            if (attacker == null || target == null) return;
            Tower tower = attacker.GetComponent<Tower>();
            if (tower != null)
            {
                AudioClip shot = IsBallista(tower) ? Pick(ballistaShots) : Pick(cannonShots);
                PlayWorld(shot, tower.EffectOrigin, clipCooldown);
                PlayWorld(IsBallista(tower) ? Pick(arrowHits) : Pick(cannonExplosions),
                    target.InteractionPoint(tower.EffectOrigin), clipCooldown);
                return;
            }

            Unit unit = attacker.GetComponent<Unit>();
            if (unit == null || unit.Data == null) return;
            AudioClip clip = unit.Data.displayName switch
            {
                "Knight" => Pick(knightAttacks),
                "Wizard" => Pick(wizardAttacks),
                "Golem" => Pick(golemAttacks),
                "Dragon" => Pick(dragonAttacks),
                "Bat" => Pick(batAttacks),
                _ => null
            };
            if (clip == null || Time.time < nextUnitAttack) return;
            nextUnitAttack = Time.time + unitAttackCooldown;
            Vector3 point = attacker.transform.position;
            if (unitVoiceGroupCount > 1)
            {
                unitVoiceCursor = (unitVoiceCursor + 1) % unitVoiceGroupCount;
                if (unitVoiceCursor != 0) return;
            }
            PlayWorld(clip, point, unitAttackCooldown);
        }

        private bool IsBallista(Tower tower)
        {
            foreach (Transform node in tower.GetComponentsInChildren<Transform>(true))
            {
                string objectName = node.name.ToLowerInvariant();
                if (objectName.Contains("ballista")) return true;
                if (objectName.Contains("cannon")) return false;
            }
            return true;
        }

        private void OnDied(Health health)
        {
            if (health == null) return;
            if (!health.IsStructure) PlayWorld(unitDeathClip, health.transform.position, clipCooldown);
            else PlayWorld(match != null && match.IsFortress(health) ? fortressDeathClip : smallTowerDeathClip,
                health.transform.position, clipCooldown,
                match != null && match.IsFortress(health) ? fortressDestructionVolume : 1f);
        }

        private void OnHealed(Health health)
        {
            if (health != null) PlayWorld(healClip, health.transform.position, clipCooldown);
        }

        private void MatchFinished(MatchResult result)
        {
            StopAllCoroutines();
            if (music != null) music.Stop();
            if (alternate != null) alternate.Stop();
            AudioClip clip = result switch
            {
                MatchResult.Victory => victoryClip,
                MatchResult.Defeat => defeatClip,
                MatchResult.Draw => drawClip,
                _ => null
            };
            PlayUi(clip, true);
        }

        private AudioClip Pick(AudioClip[] clips) => clips != null && clips.Length > 0
            ? clips[Random.Range(0, clips.Length)] : null;

        private void PlayUi(AudioClip clip, bool ignoreCooldown = false)
        {
            Play(clip, transform.position, false, ignoreCooldown, 1f);
        }

        private void PlayWorld(AudioClip clip, Vector3 position, float cooldown, float volumeScale = 1f)
        {
            Play(clip, position, true, false, volumeScale, cooldown);
        }

        private void Play(AudioClip clip, Vector3 position, bool spatial, bool ignoreCooldown,
            float volumeScale, float cooldown = -1f)
        {
            if (clip == null || voices.Count == 0) return;
            float now = Time.unscaledTime;
            float wait = cooldown < 0 ? clipCooldown : cooldown;
            if (!ignoreCooldown && clipLastPlayed.TryGetValue(clip, out float last) && now - last < wait) return;
            AudioSource voice = null;
            for (int i = 0; i < voices.Count; i++)
            {
                if (voices[i] == null || voices[i].isPlaying) continue;
                voice = voices[i];
                break;
            }
            if (voice == null) return;
            clipLastPlayed[clip] = now;
            voice.transform.position = position;
            voice.spatialBlend = spatial ? .5f : 0f;
            voice.maxDistance = sfxMaxDistance;
            voice.volume = masterVolume * sfxVolume * volumeScale;
            voice.pitch = Random.Range(1f - pitchVariation, 1f + pitchVariation);
            voice.PlayOneShot(clip);
        }

        private void OnDestroy()
        {
            if (cards != null) cards.Changed -= QueueAdvanced;
            if (playService != null) playService.CardPlayed -= CardPlayed;
            if (match != null) match.Finished -= MatchFinished;
            Combat.OnAttack -= OnAttack;
            Health.AnyDied -= OnDied;
            Health.AnyHealed -= OnHealed;
        }
    }
}
