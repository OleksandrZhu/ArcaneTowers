using System.Collections;
using UnityEngine;

namespace ArcaneTowers
{
    public class MatchAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip selectClip, playClip, errorClip, destructionClip;
        [SerializeField] private AudioClip[] impactClips;
        [SerializeField] private AudioClip victoryClip, defeatClip, battleMusic, overtimeMusic;
        [SerializeField, Min(0)] private float overtimeRemaining = 60f;
        [SerializeField, Min(.01f)] private float fadeDuration = 2f;
        [SerializeField, Range(0, 1)] private float musicVolume = .22f;
        [SerializeField, Range(0, 1)] private float effectsVolume = .55f;
        private AudioSource source, music, alternate;
        private GameManager match;
        private CardSystem cards;
        private bool transitioned;

        public void Initialize(GameManager manager, CardSystem cardSystem)
        {
            match = manager;
            cards = cardSystem;
            source = CreateSource(false);
            music = CreateSource(true);
            alternate = CreateSource(true);
            music.volume = musicVolume;
            music.clip = battleMusic;
            if (battleMusic != null) music.Play();
            if (cards != null) cards.Changed += CardPlayed;
            if (match != null) match.Finished += MatchFinished;
            Combat.OnAttack += OnAttack;
            Health.AnyDied += OnDied;
        }

        private AudioSource CreateSource(bool loop)
        {
            var result = gameObject.AddComponent<AudioSource>();
            result.playOnAwake = false;
            result.spatialBlend = 0;
            result.loop = loop;
            return result;
        }

        private void Update()
        {
            if (transitioned || match == null || match.State != MatchState.Playing ||
                match.TimeRemaining > overtimeRemaining) return;
            transitioned = true;
            if (overtimeMusic != null) StartCoroutine(Crossfade());
        }

        private IEnumerator Crossfade()
        {
            alternate.clip = overtimeMusic;
            alternate.volume = 0;
            alternate.Play();
            float elapsed = 0;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / fadeDuration);
                music.volume = musicVolume * (1 - t);
                alternate.volume = musicVolume * t;
                yield return null;
            }
            music.Stop();
        }

        public void Select() => Play(selectClip);
        public void Error() => Play(errorClip);
        private void CardPlayed() => Play(playClip);
        private void OnAttack(Health attacker, Health target)
        {
            if (impactClips == null || impactClips.Length == 0) return;
            Play(impactClips[Random.Range(0, impactClips.Length)]);
        }
        private void OnDied(Health value) { if (value.IsStructure) Play(destructionClip); }

        private void MatchFinished(MatchResult result)
        {
            StopAllCoroutines();
            if (music != null) music.Stop();
            if (alternate != null) alternate.Stop();
            Play(result == MatchResult.Victory ? victoryClip : defeatClip);
        }

        private void Play(AudioClip clip)
        {
            if (source != null && clip != null) source.PlayOneShot(clip, effectsVolume);
        }

        private void OnDestroy()
        {
            if (cards != null) cards.Changed -= CardPlayed;
            if (match != null) match.Finished -= MatchFinished;
            Combat.OnAttack -= OnAttack;
            Health.AnyDied -= OnDied;
        }
    }
}
